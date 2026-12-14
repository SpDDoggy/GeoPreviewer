import json
import math
import sys

request = json.load(sys.stdin)
if request["source"] != "mcp" or request["command"] != "hectares":
    raise ValueError("Unknown command")
area = request["values"]["square_meters"]
if not math.isfinite(area) or area < 0:
    raise ValueError("Expected finite non-negative area")
digits = int(request["context"]["setting.digits"])
print(json.dumps({"hectares": round(area / 10000, digits), "unit": "ha"}))
