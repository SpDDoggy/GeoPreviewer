from geopreviewer import Plugin, ToolError
from algorithms.area import convert_area

plugin = Plugin()


@plugin.tool("hectares")
def hectares(job):
    job.progress(0.25)
    result = convert_area(job.values["square_meters"])
    job.progress(1.0)
    return result


@plugin.tool("count")
def count(job):
    job.progress(0.25)
    snapshot = job.read_result(job.values["data"])
    features = snapshot.get("features")
    if not isinstance(features, list):
        raise ToolError("invalid_snapshot", "需要源几何快照", recoverable=True)
    job.progress(1.0)
    return {"count": len(features)}


if __name__ == "__main__":
    plugin.serve()
