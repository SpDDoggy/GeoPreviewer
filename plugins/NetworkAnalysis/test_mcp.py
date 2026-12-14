"""Run against the locally built, reviewed network package in a disposable Windows installation."""
import json
import os
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile
import time

import queue
import threading


class Client:
    """Minimal line-delimited JSON-RPC client for a single local MCP session."""

    def __init__(self, command, env):
        self.messages = queue.Queue()
        self.sequence = 0
        self.process = subprocess.Popen(command, env=env, text=True, encoding="utf8",
                                        stdin=subprocess.PIPE, stdout=subprocess.PIPE)
        threading.Thread(target=self.read, daemon=True).start()

    def read(self):
        for line in self.process.stdout:
            self.messages.put(line)
        self.messages.put(None)

    def send(self, method, params=None, notify=False):
        request = dict(jsonrpc="2.0", method=method, params=params or {})
        if not notify:
            self.sequence += 1
            request["id"] = self.sequence
        self.process.stdin.write(json.dumps(request) + "\n")
        self.process.stdin.flush()
        return self.sequence

    def receive(self, ident, timeout):
        deadline = time.monotonic() + timeout
        while True:
            line = self.messages.get(timeout=max(0, deadline - time.monotonic()))
            if line is None:
                raise EOFError("MCP server closed stdout")
            message = json.loads(line)
            if message.get("id") == ident:
                return message

    def close(self):
        self.process.stdin.close()
        try:
            self.process.wait(timeout=10)
        except subprocess.TimeoutExpired:
            self.process.kill()
            self.process.wait()
        self.process.stdout.close()


def run_integration(root,app,package,gdb,digest):
    dest=root/"product"/"app"
    shutil.copytree(app,dest)
    exe=str(dest/"GeoPreviewer.Mcp.exe")
    env=dict(os.environ,GEOPREVIEWER_LOCAL_STATE_ROOT=str(root/"local"),
             GEOPREVIEWER_CONFIGURATION_ROOT=str(root/"config"),GEOPREVIEWER_PYTHON="")
    def cli(*args):
        p=subprocess.run([exe,"--plugin",*args],env=env,text=True,encoding="utf-8",capture_output=True,timeout=120)
        assert p.returncode==0,p.stderr
        return json.loads(p.stdout)
    info=cli("install",package)
    if info["digest"]!=digest or info["manifest"]["id"]!="geo.network":
        raise RuntimeError("Unexpected fixture")
    cli("enable","geo.network",digest,"--trust-python","--trust-worker")
    cli("mcp-enable","geo.network",digest)
    c=Client([exe,"--state-root",str(root/"state")],env)
    def call(name,**kwargs):
        reply=c.receive(c.send("tools/call",dict(name=name,arguments=kwargs)),timeout=60)
        assert "error" not in reply and not reply["result"]["isError"],reply
        return reply["result"]["structuredContent"]
    def run(tool,**kwargs):
        item=call(tool if tool.startswith("gp_") else "gp_geo_network_"+tool,**kwargs)
        deadline=time.monotonic()+120
        while item["status"] in ("queued","running"):
            assert time.monotonic()<deadline,item
            time.sleep(.25)
            item=call("geopreviewer_plugin_job",action="result",job_id=item["job_id"])
        assert item["status"]=="succeeded",item
        return item["result_id"],item["result"]
    try:
        hello=c.receive(c.send("initialize",dict(protocolVersion="2025-06-18",capabilities={},
            clientInfo=dict(name="network-analysis-tests",version="1.0.1"))),timeout=60)
        assert hello["result"]["protocolVersion"]=="2025-06-18",hello
        c.send("notifications/initialized",notify=True)
        names=[t["name"] for t in c.receive(c.send("tools/list"),timeout=60)["result"]["tools"]]
        assert {"gp_geo_network_execute","gp_geo_network_catalog"} <= set(names)
        _,catalog=run("catalog")
        assert catalog["count"]==18
        def point(name,x,y):
            path=root/(name+".geojson")
            path.write_text(json.dumps(dict(type="FeatureCollection",crs=dict(type="name",properties=dict(name="EPSG:4522")),
                features=[dict(type="Feature",properties={},geometry=dict(type="Point",coordinates=[x,y]))])),encoding="utf8")
            return dict(path=str(path))
        start=point("start",34586882.906,2610833.031300001)
        end=point("end",34578182.4235,2616325.008300001)
        roads=dict(path=gdb,layer="中心城区道路中心线")
        print("catalog",catalog["count"],flush=True)
        handle,network=run("execute",algorithm="build",roads=roads)
        assert network["nodes"]==14311 and network["edges"]==14355,network
        print("build",network["nodes"],network["edges"],flush=True)
        for algorithm in ("shortest","fastest","od","nearest"):
            source=dict(roads=roads) if algorithm!="fastest" else dict(roads_result=handle)
            points=dict(origins=start,destinations=end)
            if algorithm=="fastest":
                points=dict(origins_xy=[[34586882.906,2610833.031300001]],
                            destinations_xy=[[34578182.4235,2616325.008300001]],point_crs="EPSG:4522")
            _,result=run("execute",algorithm=algorithm,**source,**points)
            assert abs(result["summary"]["meters"]-14509.0252545)<.001,result
            assert abs(result["summary"]["minutes"]-21.76353788)<1e-6,result
            assert result["crs"]=="EPSG:4522" and Path(result["path"]).is_file()
            print(algorithm,result["summary"],flush=True)
        _,result=run("execute",algorithm="service",roads=roads,origins=start,breaks="1,2",width=10)
        assert result["count"]==2,result
        assert call("geopreviewer_inspect_source",path=result["path"])["layers"][0]["row_count"]==2
        print("service",result["count"],flush=True)
    finally:
        c.close()


if __name__=="__main__":
    with tempfile.TemporaryDirectory(prefix="gp-network-") as tmp:
        run_integration(Path(tmp), Path(sys.argv[1]).resolve(), Path(sys.argv[2]).resolve(),
                        str(Path(sys.argv[3]).resolve()),sys.argv[4])
