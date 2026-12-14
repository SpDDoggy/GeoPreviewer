"""Run with python test_graph.py, plus --gdb PATH for the local road benchmark."""
import argparse
import math
from pathlib import Path
from time import perf_counter
import unittest

import numpy as np
from pyproj import CRS
from shapely import Point, LineString, MultiLineString

from graph import build, dijkstra, route
from vector_io import Layer, read


def layer(lines, rows=None, epsg=3857):
    shapes = [LineString(line) if isinstance(line, list) else line for line in lines]
    return Layer(np.asarray(shapes), rows or [{} for _ in shapes], CRS.from_epsg(epsg))


def solve(g, source, dest, **kwargs):
    costs, prev = dijkstra(g, source, targets=[dest], **kwargs)
    nodes, edges, meters, minutes = route(g, source, dest, prev)
    if nodes:
        assert nodes[0] == source and nodes[-1] == dest and len(nodes) == len(edges)+1
    assert math.isclose(costs[dest], minutes if kwargs.get("metric")=="minutes" else meters)
    return meters, minutes


class NetworkTests(unittest.TestCase):
    def test_same_edge_duplicate_points_opposite_and_barrier(self):
        base = build(layer([[(0,0),(1000,0)]], [{"oneway":"FT"}]), direction_field="oneway", speed=60)
        points = [Point(900,-4),Point(200,0),Point(200,10),Point(0,0),Point(1000,0)]
        g, ids, distances = base.locate(points, tolerance=10)
        self.assertEqual(distances, [4,0,10,0,0])
        a,b,c,start,end = ids
        self.assertEqual(b,c)
        self.assertAlmostEqual(solve(g,b,a)[0],700)
        self.assertAlmostEqual(solve(g,b,a)[1],.7)
        self.assertEqual(solve(g,a,b)[0],math.inf)
        self.assertEqual(solve(g,b,c),(0,0))
        self.assertEqual(solve(g,start,end)[0],1000)
        self.assertEqual(solve(g,b,a,limit=699)[0],math.inf)
        closed, ids2, _ = base.locate(points,[Point(500,1)])
        self.assertEqual(ids2,ids)
        self.assertEqual(closed.edges,g.edges)
        self.assertEqual(len(closed.blocked),3)
        self.assertEqual(solve(closed,start,end)[0],math.inf)
        self.assertEqual(solve(base,0,1)[0],1000)
        with self.assertRaisesRegex(ValueError,"超过"):
            base.locate(points, tolerance=9)
        with self.assertRaisesRegex(ValueError,"障碍点"):
            base.locate(points,[Point(0,11)], tolerance=10)

    def test_speed_direction_and_route_cost(self):
        lines = [[(0,0),(300,0)],[(300,0),(150,200),(0,0)]]
        roads = layer(lines, [dict(dir="F",v=0),dict(dir="T",v=100)])
        g = build(roads,20,"v","dir")
        self.assertEqual(solve(g,0,1),(300,.9))
        self.assertEqual(solve(g,0,1,metric="minutes"),(500,.3))
        self.assertEqual(solve(g,0,1,blocked={0}),(500,.3))
        self.assertEqual(solve(g,1,0)[0],math.inf)
        roads.rows[0]["dir"] = "B"
        roads.rows[0]["v"] = None
        g2 = build(roads,20,"v","dir")
        self.assertEqual(solve(g2,1,0),(300,.9))
        for key,val in (("dir","?"),("v",-2),("v",math.inf)):
            with self.subTest(key=key,val=val):
                with self.assertRaises(ValueError):
                    build(layer([lines[0]],[{"dir":0,"v":1,key:val}]),20,"v","dir")

    def test_intersections_crossings_overpasses_and_t_junctions(self):
        data = layer([[(-10,0),(10,0)],[(0,-10),(0,10)],[(5,5),(5,0)]],
                     [{"z":0},{"z":1},{"z":0}])
        basic = build(data)
        self.assertEqual(max(basic.components()),3)
        planar = build(data,intersections=True)
        self.assertEqual(len(planar.edges),6)
        self.assertEqual(max(planar.components()),1)
        self.assertEqual(solve(planar,planar.xy.index((-10,0)),planar.xy.index((5,5)))[0],20)
        graded = build(data,level_field="z",intersections=True)
        self.assertEqual(max(graded.components()),2)
        shared = layer([[(0,0),(1,0)],[(1,0),(2,0)]],[{"z":1},{"z":0}])
        self.assertEqual(max(build(shared,level_field="z").components()),2)
        self.assertEqual(max(build(shared).components()),1)

    def test_overlaps_and_multilines(self):
        data = layer([MultiLineString([[(0,0),(0,0),(9,0)],[(30,0),(40,0)]]),[(2,0),(13,0)]])
        g = build(data,intersections=True)
        self.assertEqual(max(g.components()),2)
        self.assertEqual(solve(g,g.xy.index((0,0)),g.xy.index((13,0)))[0],13)
        self.assertEqual(sum(e.meters for e in g.edges),30)
        self.assertEqual(sum(e.meters for e in g.edges if e.source==0),19)

    def test_cache_by_geometry_crs_and_parameters(self):
        roads = layer([[(0,0),(2,0)]],[{"v":40}])
        g = build(roads)
        self.assertIs(g,build(roads))
        self.assertIs(g,build(roads,speed_field="v"))
        roads.rows[0]["v"] = 30
        self.assertIsNot(g,build(roads,speed_field="v"))
        g = build(roads)
        roads.geoms[0] = LineString([(0,0),(3,0)])
        self.assertIsNot(g,build(roads))
        g = build(roads)
        roads.crs = CRS.from_epsg(32650)
        self.assertIsNot(g,build(roads))

    def test_geographic_and_invalid_roads(self):
        for code in (4326,4490):
            g = build(layer([[(116,40),(116.001,40)]],epsg=code))
            self.assertTrue(g.crs.is_projected)
            self.assertEqual(g.crs.geodetic_crs.to_epsg(),code)
            self.assertAlmostEqual(g.edges[0].meters,85.394,places=2)
        for lines in ([[(0,0),(0,0)]],[Point(1,1)]):
            with self.assertRaises(ValueError):
                build(layer(lines))
        with self.assertRaises(ValueError):
            build(layer([[(-175,0),(175,0)]],epsg=4326))

    def test_parallel_and_randomized_directed_network_against_floyd_warshall(self):
        rng = np.random.default_rng(67)
        xy = rng.integers(0,2000,size=(25,2)).tolist()
        lines, attrs = [], []
        for _ in range(85):
            i,j = rng.choice(len(xy),2,replace=False)
            lines.append([xy[i],xy[j]])
            attrs.append({"d":int(rng.integers(-1,2)),"s":int(rng.integers(15,100))})
        base = build(layer(lines,attrs),speed_field="s",direction_field="d")
        g, _, _ = base.locate([Point(*pt) for pt in xy[:4]],[Point(*xy[1])])
        for cost in ("meters","minutes"):
            n = len(g.xy)
            ref = np.full((n,n),math.inf)
            np.fill_diagonal(ref,0)
            for index,e in enumerate(g.edges):
                if index in g.blocked:
                    continue
                value = getattr(e,cost)
                if e.direction >= 0:
                    ref[e.u,e.v] = min(ref[e.u,e.v],value)
                if e.direction <= 0:
                    ref[e.v,e.u] = min(ref[e.v,e.u],value)
            for k in range(n):
                ref = np.minimum(ref,ref[:,k,None]+ref[None,k,:])
            for u in range(n):
                dist,prev = dijkstra(g,u,metric=cost)
                np.testing.assert_allclose(dist,ref[u])
                for v in range(n):
                    length,minutes = solve(g,u,v,metric=cost)
                    self.assertTrue(math.isclose(length if cost=="meters" else minutes,ref[u,v]))


def benchmark(path, name):
    roads = read({"path":str(path.resolve()),"layer":name})
    t = perf_counter()
    g = build(roads)
    elapsed = perf_counter()-t
    t = perf_counter()
    assert build(roads) is g
    hit = perf_counter()-t
    labels = g.components()
    largest = np.bincount(labels).argmax()
    start = labels.index(largest)
    dist, prev = dijkstra(g,start)
    end = max((i for i,v in enumerate(dist) if math.isfinite(v)),key=dist.__getitem__)
    path, edges, meters, minutes = route(g,start,end,prev)
    geometry = LineString([g.xy[n] for n in path])
    assert math.isclose(geometry.length,meters) and math.isclose(minutes,meters*.06/40)
    assert math.isclose(dist[end],meters)
    print(dict(features=len(roads.rows),nodes=len(g.xy),edges=len(g.edges),components=max(labels),
               start=g.xy[start],end=g.xy[end],meters=meters,minutes=minutes,
               build_sec=elapsed,cache_sec=hit))


if __name__=="__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--gdb",type=Path)
    parser.add_argument("--layer",default="中心城区道路中心线")
    args = parser.parse_args()
    if args.gdb:
        benchmark(args.gdb,args.layer)
    unittest.main(argv=["test_graph"],verbosity=2)
