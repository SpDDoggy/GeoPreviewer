"""Run with python test_analysis.py in the plugin environment."""
import math
import tempfile
from pathlib import Path
from pyproj import CRS
from shapely import Point, LineString
from vector_io import write,read
from main import execute,TOOLS
from geopreviewer import ToolError


class Job:
    def __init__(self,tmp):
        self.root=Path(tmp)
    def progress(self,p): assert 0<=p<=1
    def output_path(self,name): return self.root/name


def check(tmp):
    job=Job(tmp)
    def make(name,features,rows=None):
        if rows is None: rows=[dict(n=i+1) for i in range(len(features))]
        return write(job,dict(output_name=name),features,rows,CRS.from_epsg(32650))
    A,B,C,D,E,F = [(500000+x,4000000+y) for x,y in [(0,0),(100,0),(100,100),(0,100),(300,0),(400,0)]]
    roads=make("roads",[LineString(p) for p in [(A,B),(B,C),(C,D),(D,A),(E,F)]],
        [dict(speed=6 if i==0 else 60,oneway=1 if i==0 else 0) for i in range(5)])
    o=make("start",[Point(A)])
    d=make("end",[Point(B)])
    via=make("waypoint",[Point(C)])
    block=make("block",[Point(500050,4000000)])
    opts=dict(roads=roads,speed_field="speed",direction_field="oneway")
    def calc(key,**kw):
        job.values={**opts,**kw,"algorithm":key}
        result=execute(job)
        assert result["count"]>0
        return read(result)
    passed=set()
    for key,t in TOOLS.items():
        kw=dict(origins=o,destinations=d,via=via,barriers=block,population="n",supply="n")
        if key in {"reachable","service"}:
            kw.update(cost="距离（米）",breaks="50,150")
        if key=="od":
            kw.update(destinations=make("mixed",[Point(B),Point(E)]))
        if key=="tour":
            kw.update(destinations=make("tour_dest",[Point(B),Point(C),Point(D)]))
        for p in t["parameters"]:
            if p["key"]=="barriers" and not p["required"]: kw.pop("barriers")
        result=calc(key,**{k:v for k,v in kw.items() if k in [p["key"] for p in t["parameters"]]})
        rows=result.rows
        first=rows[0]
        assert result.crs.to_epsg()==32650
        if key=="shortest":assert first["meters"]==100 and first["minutes"]==1
        if key=="fastest":assert first["meters"]==300 and abs(first["minutes"]-.3)<1e-9
        if key=="alternative":assert [r["meters"] for r in rows]==[100,300]
        if key=="via":assert len(rows)==2 and sum(r["meters"] for r in rows)==300
        if key=="nearest":assert first["meters"]==300 and first["rank"]==1
        if key=="reachable":assert [sum(r["meters"] for r in rows if r["threshold"]==t) for t in (50,150)]==[100,300]
        if key=="service":assert len(rows)==2 and result.geoms[1].covers(result.geoms[0])
        if key=="od":assert rows[0]["reachable"]==1 and rows[1]["reachable"]==0 and rows[1]["meters"] is None
        if key=="build":assert len(rows)==5
        if key=="components":assert len(set(r["component"] for r in rows))==2
        if key=="nodes":assert len(rows)==6
        if key=="deadends":assert len(rows)==2
        if key=="cumulative":assert first["score"]==1
        if key=="gravity":assert math.isclose(first["score"],math.exp(-.03))
        if key=="two_step":assert first["score"]==1
        if key=="detour":assert first["delta_m"]==200
        if key=="median":assert math.isclose(first["total_cost"],.3)
        if key=="tour":assert sum(r["meters"] for r in rows)==400
        passed.add(key)
    assert len(passed)==18
    assert calc("shortest",origins=d,destinations=o,output_name="back").rows[0]["meters"]==300
    try: calc("shortest",origins=o,destinations=make("outside",[Point(E)]))
    except ToolError as e: assert "不可达" in str(e)
    else: raise AssertionError("unreachable")
    print("PASS",len(passed),sorted(passed))


def demo(tmp):
    job=Job(tmp)
    root=Path(__file__).resolve().parent/"demo"
    def source(name):
        return dict(path=str(root/(name+".geojson")))
    def calc(key,**kwargs):
        job.values=dict(algorithm=key,roads=source("街区路网"),speed_field="speed",direction_field="direction",**kwargs)
        return execute(job)
    outward=calc("shortest",origins_xy=[[116.3915,39.9036]],destinations_xy=[[116.4005,39.9036]])
    back=calc("shortest",origins=source("目的地"),destinations=source("出发地"),output_name="inbound")
    assert abs(outward["summary"]["meters"]-1036.09)<.1
    assert abs(back["summary"]["meters"]-769.62)<.1
    result=calc("two_step",origins=source("需求"),destinations=source("设施"),population="population",supply="supply")
    total=sum(row["population"] for row in read(source("需求")).rows)
    for row in read(result).rows:
        assert math.isclose(row["score"],490/total)
    print("PASS demo",outward["summary"]["meters"],back["summary"]["meters"])


if __name__=="__main__":
    with tempfile.TemporaryDirectory() as tmp:
        check(tmp)
    with tempfile.TemporaryDirectory() as tmp:
        demo(tmp)
