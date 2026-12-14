"""Directed network analysis. Distances in metres, travel times in minutes."""
from collections import Counter
from functools import lru_cache
from itertools import combinations
import math
import numpy as np
import shapely as s
from pyproj import CRS
from pyproj.exceptions import ProjError
from graph import build, dijkstra, route
from vector_io import read, write, Layer


def fid(row):
    return row.get("__network_fid",row.get("sa_src"))


def quantity(rows, key):
    if not key:
        return np.ones(len(rows))
    try:
        a = np.array([float(r[key]) for r in rows])
    except (KeyError, TypeError, ValueError):
        raise ValueError(f"需要有效数值字段 {key}") from None
    if not np.isfinite(a).all() or a.min() < 0:
        raise ValueError(f"{key} 必须为非负有限数值")
    return a


def load_points(spec, target, approx, stats):
    if "xy" in spec:
        xy = np.asarray(spec["xy"],dtype=float)
        crs = CRS.from_user_input(spec["crs"]).to_2d()
        if xy.ndim!=2 or xy.shape[1]!=2 or not len(xy) or not np.isfinite(xy).all():
            raise ValueError("需要非空的二维坐标对")
        if crs.is_geographic and (np.abs(xy)>[180,90]).any():
            raise ValueError("经纬度超出范围")
        layer = Layer(s.points(xy),[dict(sa_src=i+1) for i in range(len(xy))],crs)
    else:
        layer = read(spec)
    try:
        return layer.project(target)
    except ProjError as ex:
        # No implicit datum substitution. Opt in only for these two geographic frames.
        src, dst = layer.crs.geodetic_crs, target.geodetic_crs
        if not src or not dst or {src.to_epsg(),dst.to_epsg()} != {4326,4490}:
            raise
        if not approx:
            raise ValueError("缺少 WGS84 与 CGCS2000 转换。请使用同基准数据，或在高级参数明确选择近似对齐。") from ex
        stats["datum_approximation"]="WGS84 / CGCS2000"
        geographic = layer.project(src)
        return Layer(geographic.geoms,geographic.rows,dst).project(target)


def network_features(g, key, roads, level_field):
    comp = g.components()
    if key in ("nodes","deadends"):
        degree = Counter(n for edge in g.edges for n in (edge.u,edge.v))
        incoming = Counter(a.v for arcs in g.adj for a in arcs)
        for n, xy in enumerate(g.xy):
            if key == "nodes" or degree[n] == 1:
                yield s.Point(xy),dict(node_id=n,degree=degree[n],in_degree=incoming[n],
                    out_degree=len(g.adj[n]),component=comp[n])
        return
    lengths, sizes = Counter(),Counter()
    for e in g.edges:
        lengths[comp[e.u]] += e.meters
        sizes[comp[e.u]] += 1
    for idx,e in enumerate(g.edges):
        c = comp[e.u]
        row = dict(edge_id=idx,source_id=fid(roads.rows[e.source]),u=e.u,v=e.v,meters=e.meters,
                   minutes=e.minutes,speed=e.meters*.06/e.minutes,direction=e.direction,component=c)
        row["road_level"]=str(roads.rows[e.source][level_field]) if level_field else "0"
        if key == "components":
            row.update(edge_count=sizes[c],total_m=lengths[c])
        yield s.LineString([g.xy[e.u],g.xy[e.v]]),row


def paths(g, start, goals, metric, blocked=()):
    _,prev = dijkstra(g,start,metric,targets=goals,blocked=blocked)
    return [route(g,start,end,prev) for end in goals]


def route_geometry(g, path):
    nodes = path[0]
    if not nodes: raise ValueError("路网不连通或方向受限")
    if len(nodes)==1: return s.Point(g.xy[nodes[0]])
    return s.LineString([g.xy[i] for i in nodes])


def tour_order(g, nodes, metric):
    n = len(nodes)
    if n>13: raise ValueError("最优往返最多支持 12 个站点")
    matrix = []
    for start in nodes:
        dist,_ = dijkstra(g,start,metric,targets=nodes)
        matrix.append([dist[i] for i in nodes])

    @lru_cache(None)
    def solve(i, mask):
        if not mask: return matrix[i][0],(0,)
        choices = []
        for j in range(1,n):
            if mask & (1<<j):
                price,seq = solve(j,mask^(1<<j))
                choices.append((matrix[i][j]+price,(j,)+seq))
        return min(choices)
    cost,order = solve(0,(1<<n)-2)
    if not math.isfinite(cost): raise ValueError("不存在可遍历所有站点的往返路线")
    return (0,)+order


def coverage(g,start,metric,thresholds,half_width,src):
    # For each physical edge combine the intervals traversable from its two ends.
    dist,_=dijkstra(g,start,metric,limit=max(thresholds))
    for threshold in thresholds:
        parts=[]
        length=0.
        for i,e in enumerate(g.edges):
            if i in g.blocked: continue
            cost = getattr(e,metric)
            a = min(1.,max(0.,(threshold-dist[e.u])/cost)) if e.direction>=0 else 0.
            b = min(1.,max(0.,(threshold-dist[e.v])/cost)) if e.direction<=0 else 0.
            if a+b <= 0: continue
            x,y = g.xy[e.u]
            u,v = g.xy[e.v]
            def at(t): return x+(u-x)*t,y+(v-y)*t
            for left,right in ([(0.,1.)] if a+b>=1 else [(0.,a),(1.-b,1.)]):
                if right-left<1e-12: continue
                geom=s.LineString([at(left),at(right)])
                length += geom.length
                if half_width:
                    parts.append(geom)
                else:
                    yield geom,dict(origin_id=src,threshold=threshold,unit=metric,edge_id=i,meters=geom.length)
        if parts:
            area=s.union_all(s.buffer(parts,half_width,quad_segs=12))
            yield area,dict(origin_id=src,threshold=threshold,unit=metric,meters=length,area_m2=area.area)


def allocation(matrix, v, start, end):
    key = v["algorithm"]
    demand = quantity(start.rows,v.get("population"))
    if key=="median":
        k = v["k"]
        m = len(end.rows)
        if k>m or k>100 or math.comb(m,k)*len(demand)*k > 20_000_000:
            raise ValueError("选址数量无效或组合规模过大，请缩小候选集")
        best = math.inf
        for subset in combinations(range(m),k):
            nearest=matrix[:,subset].min(axis=1)
            if np.isfinite(nearest).all():
                cost = float(demand @ nearest)
                if cost<best:
                    best,chosen=cost,subset
        if not math.isfinite(best): raise ValueError("没有可以覆盖全部需求点的选址组合")
        assignment = np.argmin(matrix[:,chosen],axis=1)
        for j,i in enumerate(chosen):
            yield end.geoms[i],dict(site_id=fid(end.rows[i]),assigned=int((assignment==j).sum()),
                demand=float(demand[assignment==j].sum()),total_cost=best)
        return
    supply = quantity(end.rows,v.get("supply"))
    reachable = np.isfinite(matrix)
    if key=="two_step":
        served = demand @ reachable
        ratios = np.divide(supply,served,out=np.zeros_like(supply),where=served>0)
        score = reachable @ ratios
    elif key=="gravity":
        score = np.exp(-matrix/v["scale"]) @ supply
    else:
        score = reachable @ supply
    for i,pt in enumerate(start.geoms):
        yield pt,dict(origin_id=fid(start.rows[i]),facilities=int(reachable[i].sum()),score=float(score[i]))


def run(job,v):
    key = v["algorithm"]
    roads = read(v["roads"])
    base = build(roads,**{k:v[k] for k in ("speed","speed_field","direction_field","level_field","intersections") if k in v})
    job.progress(.16)
    metric = "minutes" if key=="fastest" or v.get("cost")=="时间（分钟）" else "meters"
    stats = dict(algorithm=key,nodes=len(base.xy),edges=len(base.edges),metric=metric)
    if key in {"nodes","deadends","components","build"}:
        features = list(network_features(base,key,roads,v.get("level_field")))
    else:
        layers = {}
        for k in ("origins","destinations","via","barriers"):
            if k not in v: continue
            layer = load_points(v[k],base.crs,v.get("cgcs_approx"),stats)
            if not all(s.get_type_id(layer.geoms)==0):
                raise ValueError(f"{k} 需要单点图层")
            layers[k]=layer
        start = layers["origins"]
        empty = Layer([],[],base.crs)
        end = layers.get("destinations",empty)
        stops = layers.get("via",empty)
        points = [*start.geoms,*end.geoms,*stops.geoms]
        g,ids,offsets = base.locate(points,layers.get("barriers",empty).geoms,v["tolerance"])
        n,m = len(start.rows),len(end.rows)
        a,b = ids[:n],ids[n:n+m]
        stats.update(max_snap_m=max(offsets),blocked_edges=len(g.blocked))
        job.progress(.23)
        features=[]
        def pair(i,j):
            return dict(origin_id=fid(start.rows[i]),dest_id=fid(end.rows[j]),
                        from_snap=offsets[i],to_snap=offsets[n+j])
        def append(path,row):
            features.append((route_geometry(g,path),dict(row,meters=path[2],minutes=path[3])))
        if key in ("service","reachable"):
            levels=sorted(set(float(t) for t in v["breaks"].replace("，",",").split(",")))
            if not levels or len(levels)>30 or any(not math.isfinite(t) or t<=0 for t in levels):
                raise ValueError("需要 1 至 30 个正数阈值")
            for i,node in enumerate(a):
                features.extend(coverage(g,node,metric,levels,v.get("width"),fid(start.rows[i])))
                job.progress(.23+.60*(i+1)/n)
        elif key in ("via","tour"):
            if n!=1 or key=="via" and m!=1: raise ValueError("需要单一起点，途经点路径还需单一终点")
            order = (0,*range(2,len(ids)),1) if key=="via" else tour_order(g,ids,metric)
            stats["order"] = list(order)
            for leg,(i,j) in enumerate(zip(order,order[1:]),1):
                path = paths(g,ids[i],[ids[j]],metric)[0]
                append(path,dict(leg=leg,from_index=i,to_index=j))
            stats.update(meters=sum(r["meters"] for _,r in features),minutes=sum(r["minutes"] for _,r in features))
        elif key in ("shortest","fastest","alternative","detour"):
            if n!=m and min(n,m)!=1: raise ValueError("起终点数量不匹配，请使用 OD 成本矩阵")
            if key=="alternative" and n+m!=2: raise ValueError("备选路径需要单一起点和终点")
            if key=="detour":
                original,original_ids,_=base.locate(points,tolerance=v["tolerance"])
                if original_ids!=ids: raise RuntimeError("路网定位不一致")
            for k in range(max(n,m)):
                i,j=k%n,k%m
                path=paths(g,a[i],[b[j]],metric)[0]
                row=pair(i,j)
                if key=="detour":
                    prior=paths(original,a[i],[b[j]],metric)[0]
                    if not prior[0]:
                        stats["original_unreachable"]=stats.get("original_unreachable",0)+1
                        continue
                    row.update(before_m=prior[2],before_min=prior[3],status="connected" if path[0] else "disconnected",
                        delta_m=path[2]-prior[2] if path[0] else None,delta_min=path[3]-prior[3] if path[0] else None)
                    if not path[0]:
                        features.append((route_geometry(original,prior),dict(row,meters=None,minutes=None)))
                        continue
                if not path[0]: raise ValueError(f"第 {k+1} 对起终点不可达，请检查单行方向、障碍和路网连通性")
                append(path,dict(row,rank=1))
                if key=="alternative":
                    if len(path[1])>500: raise ValueError("备选路径最多支持首选路线 500 段")
                    best=None
                    for h,eid in enumerate(path[1]):
                        other=paths(g,a[i],[b[j]],metric,blocked=[eid])[0]
                        idx=2 if metric=="meters" else 3
                        if other[0] and (best is None or other[idx]<best[idx]): best=other
                        job.progress(.24+.55*(h+1)/len(path[1]))
                    if best: append(best,dict(row,rank=2))
                else: job.progress(.23+.60*(k+1)/max(n,m))
        else:
            if n*m>1_000_000: raise ValueError("起终点组合超过 100 万，请分批计算")
            if key=="od" and n*m>100000: raise ValueError("OD 输出最多 10 万条，请分批计算")
            matrix=np.full((n,m),np.inf)
            # Use point rows when a self-pair would make an invalid zero-length line.
            as_points=key=="od" and bool(set(map(tuple,s.get_coordinates(start.geoms))) & set(map(tuple,s.get_coordinates(end.geoms))))
            dest_coords = end.project(roads.crs).geoms if key=="od" else None
            for i,node in enumerate(a):
                dist,prev=dijkstra(g,node,metric,limit=v.get("limit",math.inf),targets=b)
                matrix[i] = [dist[t] for t in b]
                if key=="nearest":
                    for rank,j in enumerate(np.argsort(matrix[i],kind="stable")[:v["k"]],1):
                        if not math.isfinite(matrix[i,j]): break
                        append(route(g,node,b[j],prev),dict(pair(i,j),rank=rank))
                if key=="od":
                    for j,target in enumerate(b):
                        valid=math.isfinite(dist[target])
                        _,_,meters,minutes=route(g,node,target,prev)
                        origin,dest=start.geoms[i],end.geoms[j]
                        geom=origin if as_points else s.LineString([origin,dest])
                        features.append((geom,dict(pair(i,j),reachable=int(valid),dest_x=dest_coords[j].x,dest_y=dest_coords[j].y,
                            meters=meters if valid else None,minutes=minutes if valid else None)))
                job.progress(.23+.55*(i+1)/n)
            if key in ("od","nearest"): stats["unreachable_pairs"]=int(np.isinf(matrix).sum())
            else: features.extend(allocation(matrix,v,start,end))
    if not features and key!="deadends": raise ValueError("没有可达结果，请检查输入与通行条件")
    job.progress(.88)
    geoms=[f[0] for f in features]
    rows=[f[1] for f in features]
    if len(rows)==1: stats["summary"]=rows[0]
    output=Layer(np.asarray(geoms,dtype=object),rows,base.crs).project(roads.crs)
    return write(job,v,output.geoms,rows,roads.crs) | stats
