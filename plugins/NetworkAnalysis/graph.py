"""Directed road network. Node and edge indices are local to the resolved graph.

Every edge is a straight segment. Location points split segments before costing
so intermediate stops and one-way streets work without zero-cost connectors.
"""
from collections import defaultdict
from dataclasses import dataclass
from hashlib import blake2b
from heapq import heappush, heappop
import math

import numpy as np
import shapely as s
from pyproj.crs import ProjectedCRS
from pyproj.crs.coordinate_operation import TransverseMercatorConversion


@dataclass(frozen=True, slots=True)
class Edge:
    u: int
    v: int
    meters: float
    minutes: float
    source: int
    direction: int


@dataclass(frozen=True, slots=True)
class Arc:
    v: int
    eid: int
    meters: float
    minutes: float


def _arcs(adj, eid, e):
    if e.direction >= 0:
        adj[e.u].append(Arc(e.v, eid, e.meters, e.minutes))
    if e.direction <= 0:
        adj[e.v].append(Arc(e.u, eid, e.meters, e.minutes))


class Graph:
    def __init__(self, crs, xy, edges, blocked=frozenset(), adj=None):
        self.crs = crs
        self.xy = xy
        self.edges = edges
        self.blocked = blocked
        self._index = None
        if adj is None:
            adj = [[] for _ in xy]
            for eid, e in enumerate(edges):
                if eid not in blocked:
                    _arcs(adj, eid, e)
        self.adj = adj

    def components(self):
        """Weakly connected components. Isolated vertices retain their own labels."""
        parent = list(range(len(self.xy)))

        def find(i):
            while parent[i] != i:
                parent[i] = parent[parent[i]]
                i = parent[i]
            return i

        for i, edge in enumerate(self.edges):
            if i not in self.blocked:
                a, b = find(edge.u), find(edge.v)
                parent[max(a, b)] = min(a, b)
        labels = {}
        return [labels.setdefault(find(i), len(labels)+1) for i in range(len(parent))]

    def _snap(self, points):
        points = np.asarray(points, dtype=object)
        if (np.any(s.get_type_id(points) != 0) or np.any(s.is_empty(points))
                or not np.isfinite(s.get_coordinates(points)).all()):
            raise ValueError("定位图层需要有效的单点要素")
        if self._index is None:
            # Keep the large-network index numeric and build GEOS trees one block
            # at a time. The index is retained only for ordinary road layers.
            coords = np.asarray(self.xy)
            n = len(self.edges)
            def index(start, stop):
                pairs = np.array([(e.u, e.v) for e in self.edges[start:stop]], dtype=np.int64)
                return s.STRtree(s.linestrings(coords[pairs]))
            if n > 500000:
                selected = [(-1, 0, math.inf)] * len(points)
                for start in range(0, n, 100000):
                    tree = index(start, start+100000)
                    for i, (edge, position, distance) in enumerate(self._nearest(tree, points)):
                        if distance < selected[i][2]:
                            selected[i] = (edge+start, position, distance)
                    del tree
                return selected
            self._index = index(0, n)
        return self._nearest(self._index, points)

    @staticmethod
    def _nearest(tree, points):
        # The tree's ordering for ties is unspecified. Prefer the first input edge.
        (idx, edge), distances = tree.query_nearest(points, return_distance=True)
        order = np.lexsort((edge, distances, idx))
        chosen = order[np.r_[True, np.diff(idx[order]) != 0]]
        idx, edge, distances = idx[chosen], edge[chosen], distances[chosen]
        if len(edge) != len(points):
            raise ValueError("有点无法定位到路网")
        positions = s.line_locate_point(tree.geometries[edge], points, normalized=True)
        return list(zip(edge.tolist(), positions.tolist(), distances.tolist()))

    def locate(self, points, barriers=(), tolerance=100):
        """Snap projected points. Each barrier disables one entire nearest edge."""
        tolerance = float(tolerance)
        if not math.isfinite(tolerance) or tolerance < 0:
            raise ValueError("吸附容差必须为非负有限数（米）")
        points = list(points)
        locations = points + list(barriers)
        if not locations:
            return self, [], []
        matched = self._snap(locations)
        ids = [None] * len(points)
        distances = []
        splits = defaultdict(list)
        blocked = set(self.blocked)
        for i, (eid, fraction, distance) in enumerate(matched):
            if distance > tolerance + 1e-8:
                who = f"定位点 {i+1}" if i < len(points) else f"障碍点 {i-len(points)+1}"
                raise ValueError(f"{who} 距路网 {distance:.3f} 米，超过吸附容差 {tolerance:g} 米")
            if i >= len(points):
                blocked.add(eid)
                continue
            e = self.edges[eid]
            distances.append(distance)
            if fraction*e.meters <= 1e-8:
                ids[i] = e.u
            elif (1-fraction)*e.meters <= 1e-8:
                ids[i] = e.v
            else:
                splits[eid].append((fraction, i))
        if not splits and blocked == self.blocked:
            return self, ids, distances

        # Copy only the affected adjacency lists. Never change the cached network.
        xy, edges, adj = self.xy.copy(), self.edges.copy(), self.adj.copy()
        affected = blocked.union(splits)
        for u in {u for eid in affected for u in (edges[eid].u, edges[eid].v)}:
            adj[u] = [a for a in adj[u] if a.eid not in affected]
        for eid, cuts in sorted(splits.items()):
            e = self.edges[eid]
            ax, ay = xy[e.u]
            bx, by = xy[e.v]
            last, start = 0.0, e.u
            for f, index in sorted(cuts) + [(1.0, None)]:
                if (f-last) * e.meters <= 1e-8 and index is not None:
                    ids[index] = start
                    continue
                if index is None:
                    end = e.v
                else:
                    ids[index] = end = len(xy)
                    xy.append((ax+(bx-ax)*f, ay+(by-ay)*f))
                    adj.append([])
                part = Edge(start, end, e.meters*(f-last), e.minutes*(f-last), e.source, e.direction)
                if start == e.u:
                    part_id = eid
                    edges[eid] = part
                else:
                    part_id = len(edges)
                    edges.append(part)
                if eid in blocked:
                    blocked.add(part_id)
                else:
                    _arcs(adj, part_id, part)
                last, start = f, end
        return Graph(self.crs, xy, edges, frozenset(blocked), adj), ids, distances


def dijkstra(g, start, metric="meters", limit=math.inf, targets=None, blocked=()):
    """Return shortest labels and predecessor (node, edge) tuples on a directed multigraph."""
    if metric not in ("meters", "minutes"):
        raise ValueError("阻抗应为 meters 或 minutes")
    if not 0 <= start < len(g.xy):
        raise ValueError("起点不在网络中")
    if math.isnan(limit) or limit < 0:
        raise ValueError("成本上限必须为非负数")
    pending = set(targets) if targets is not None else None
    forbidden = frozenset(blocked)
    time_cost = metric == "minutes"
    dist = [math.inf] * len(g.xy)
    prev = [None] * len(g.xy)
    dist[start] = 0.0
    heap = [(0.0, start)]
    while heap:
        cost, u = heappop(heap)
        if cost != dist[u]:
            continue
        if pending is not None:
            pending.discard(u)
            if not pending:
                # Discard unsettled labels rather than expose provisional costs.
                for tentative, node in heap:
                    if dist[node] == tentative:
                        dist[node], prev[node] = math.inf, None
                break
        for arc in g.adj[u]:
            if arc.eid in forbidden:
                continue
            value = cost + (arc.minutes if time_cost else arc.meters)
            if value <= limit and value < dist[arc.v]:
                dist[arc.v], prev[arc.v] = value, (u, arc.eid)
                heappush(heap, (value, arc.v))
    return dist, prev


def route(g, start, end, prev):
    """Reconstruct one route without losing the selected edge among parallel roads."""
    nodes, edges = [end], []
    while nodes[-1] != start:
        link = prev[nodes[-1]]
        if link is None:
            return [], [], math.inf, math.inf
        u, eid = link
        nodes.append(u)
        edges.append(eid)
    nodes.reverse()
    edges.reverse()
    return (nodes, edges, math.fsum(g.edges[i].meters for i in edges),
            math.fsum(g.edges[i].minutes for i in edges))


def _meters(roads):
    crs = roads.crs
    if crs is None or not (crs.is_geographic or crs.is_projected):
        raise ValueError("路网需要已定义的地理或投影坐标系")
    if crs.is_projected and all(a.unit_conversion_factor == 1 for a in crs.axis_info[:2]):
        return roads
    geo = crs.geodetic_crs
    if geo is None:
        raise ValueError("无法确定路网的地理基准")
    geographic = roads.project(geo)
    xmin, ymin, xmax, ymax = s.total_bounds(geographic.geoms)
    if xmax-xmin > 12 or ymin < -90 or ymax > 90 or not -180 <= xmin <= xmax <= 180:
        raise ValueError("路网范围不适用自动投影，请先转换至适合当地的米制投影")
    # Preserve the native datum, including CGCS2000, without a WGS84 approximation.
    longitude = (xmin+xmax)/2
    metric = ProjectedCRS(name=f"Local TM {longitude:.7f}", geodetic_crs=geo,
                          conversion=TransverseMercatorConversion(longitude_natural_origin=longitude))
    return roads.project(metric)


def _direction(value):
    code = str(value).strip().upper()
    if code in ("0", "0.0", "B", "BOTH", "双向", "NO", "N", "FALSE", "无"):
        return 0
    if code in ("1", "1.0", "FT", "正向", "顺向", "F", "YES", "Y", "TRUE"):
        return 1
    if code in ("-1", "-1.0", "TF", "T", "逆向", "反向"):
        return -1
    raise ValueError("通行方向应为双向 0、正向 1 或逆向 -1")


def _properties(row, speed, speed_field, direction_field, level_field):
    try:
        raw = row[speed_field] if speed_field else None
        kph = float(raw) if raw is not None and str(raw).strip() else 0
        if kph == 0:
            kph = float(speed)
    except (ValueError, TypeError):
        raise ValueError("行驶速度必须为正数（千米/时）") from None
    if not math.isfinite(kph) or kph <= 0:
        raise ValueError("行驶速度必须为正数（千米/时）")
    direction = _direction(row[direction_field]) if direction_field else 0
    level = row[level_field] if level_field else 0
    if level is None or not str(level).strip():
        raise ValueError("层级字段不能为空")
    return kph, direction, level


def _intersections(lines, levels):
    """Batch STRtree candidate search including T-junctions, self-cuts and overlaps."""
    tree = s.STRtree(lines)
    splits = defaultdict(set)
    for start in range(0, len(lines), 2048):
        i, j = tree.query(lines[start:start+2048], predicate="intersects")
        i += start
        keep = (i < j) & (levels[i] == levels[j])
        i, j = i[keep], j[keep]
        if not len(i):
            continue
        locations = s.intersection(lines[i], lines[j])
        coords, positions = s.get_coordinates(locations, return_index=True)
        for x, pair in zip(coords.tolist(), positions.tolist()):
            point = tuple(x)
            splits[i[pair]].add(point)
            splits[j[pair]].add(point)
    return splits


_cache = None


def build(roads, speed=40, speed_field="", direction_field="", level_field="", intersections=False):
    """Build or reuse the last network keyed by actual geometry, CRS and cost attributes."""
    global _cache
    if not len(roads.rows) or len(roads.rows) != len(roads.geoms):
        raise ValueError("路网为空或属性数量不匹配")
    if roads.crs is None:
        raise ValueError("路网缺少坐标系")
    fp = blake2b(digest_size=32)
    fp.update(roads.crs.to_wkt().encode())
    fp.update(bytes([bool(intersections)]))
    for item in s.to_wkb(roads.geoms, output_dimension=2):
        if item is None:
            raise ValueError("路网包含空要素")
        fp.update(item)
    properties = []
    for index, row in enumerate(roads.rows):
        try:
            props = _properties(row, speed, speed_field, direction_field, level_field)
        except KeyError as exc:
            raise ValueError(f"路网缺少字段 {exc.args[0]}") from None
        except ValueError as exc:
            raise ValueError(f"道路 {index+1}：{exc}") from None
        properties.append(props)
        fp.update(repr(props).encode())
    key = fp.digest()
    if _cache is not None and _cache[0] == key:
        return _cache[1]

    if not np.isin(s.get_type_id(roads.geoms), (1, 5)).all() or s.is_empty(roads.geoms).any():
        raise ValueError("道路图层需要非空线要素")
    layer = _meters(roads)
    parts, rows = s.get_parts(layer.geoms, return_index=True)
    coords, indices = s.get_coordinates(parts, return_index=True)
    if not np.isfinite(coords).all():
        raise ValueError("路网存在无效坐标")
    valid = (indices[:-1] == indices[1:]) & (coords[:-1] != coords[1:]).any(axis=1)
    sources = rows[indices[:-1][valid]]
    if len(np.unique(sources)) != len(roads.rows):
        raise ValueError("路网含零长度道路，请先检查几何")
    segments = np.stack([coords[:-1][valid], coords[1:][valid]], axis=1)
    if intersections:
        levels = np.array([p[2] for p in properties], dtype=object)[sources]
        cuts = _intersections(s.linestrings(segments), levels)
    else:
        cuts = {}

    xy, edges, nodes = [], [], {}

    def node(pt, level):
        # A nanometre-scale key merges repeat computations at the same junction.
        k = (round(pt[0], 8), round(pt[1], 8), level)
        if k not in nodes:
            nodes[k] = len(xy)
            xy.append(pt)
        return nodes[k]

    for i, (pair, source) in enumerate(zip(segments, sources.tolist())):
        kph, direction, level = properties[source]
        a, b = map(tuple, pair.tolist())
        path = [a, b]
        if i in cuts:
            dx, dy = b[0]-a[0], b[1]-a[1]
            path = sorted(cuts[i].union(path), key=lambda p: (p[0]-a[0])*dx+(p[1]-a[1])*dy)
        u = node(a, level)
        for p in path[1:]:
            v = node(p, level)
            if u != v:
                meters = math.dist(xy[u], xy[v])
                edges.append(Edge(u, v, meters, meters*0.06/kph, source, direction))
            u = v
    if not edges:
        raise ValueError("没有可通行的路段")
    del nodes, cuts, coords, indices, valid, segments, sources, parts, rows, properties
    graph = Graph(layer.crs, xy, edges)
    _cache = key, graph
    return graph
