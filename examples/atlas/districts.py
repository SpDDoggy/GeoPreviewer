"""Generate a fictional hexagonal survey grid for the symbology examples."""
import json
from math import cos, exp, pi, sin, sqrt
from pathlib import Path


def feature(x, y, index):
    def peak(cx, cy, width):
        return exp(-((x-cx)**2 + (y-cy)**2) / width**2)

    homes = 0.85*peak(3, 3, 11) + 0.65*peak(-13, -4, 6) + 0.45*peak(14, -7, 5)
    parks = 0.8*peak(11, 7, 8) + 0.88*peak(-7, -6, 7) + 0.33*peak(-5, 9, 4)
    ring = [[round(121 + (x + cos(a*pi/3))*0.004, 7),
             round(31 + (y + sin(a*pi/3))*0.00343, 7)] for a in range(6)]
    return {"type": "Feature", "geometry": {"type": "Polygon", "coordinates": [ring + [ring[0]]]},
            "properties": {"网格": index, "住户": round(800*homes), "绿地率": round(100*parks, 1)}}


def build():
    features = []
    for col in range(-16, 17):
        for row in range(-9, 10):
            x, y = 1.5*col, sqrt(3)*(row + (col % 2)*0.5)
            if (x/24)**2 + (y/15)**2 > 1 + 0.14*sin(x/3 + y/2):
                continue
            if abs(y - 3*sin(x/5) - x*0.27) < 1.05:
                continue
            features.append(feature(x, y, len(features)+1))
    return {"type": "FeatureCollection", "name": "河谷街区", "features": features}


if __name__ == "__main__":
    with Path("河谷街区.geojson").open("x", encoding="utf-8") as output:
        json.dump(build(), output, ensure_ascii=False)
