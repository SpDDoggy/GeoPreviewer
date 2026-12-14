import json
import sys

request = json.load(sys.stdin)
features = request["context"]["selection.features"]
print(json.dumps({"layers": len({feature["layer"] for feature in features})}))
