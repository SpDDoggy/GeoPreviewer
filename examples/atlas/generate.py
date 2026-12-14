"""Create an eight-class FileGDB and an independent synthetic elevation grid."""
import json
from pathlib import Path

import geopandas as gpd
import numpy as np
import pyogrio
import rasterio
from rasterio.transform import from_origin
from scipy.ndimage import zoom


def make_gdb(path):
    examples = Path(__file__).resolve().parents[1]
    data = gpd.read_file(examples / "Qingyu.geojson").to_crs(32651)
    colors = json.loads((examples / "land-use.json").read_text(encoding="utf-8"))
    for kind in colors["values"]:
        parcels = data.loc[data["用地"] == kind]
        pyogrio.write_dataframe(parcels, path, driver="OpenFileGDB", layer=kind,
                                promote_to_multi=True)


def make_terrain(path):
    size = 1536
    rng = np.random.default_rng(80)
    y, x = np.mgrid[-1:1:complex(size), -1:1:complex(size)]
    height = 0.42 - 0.19*x - 0.18*y
    height += 0.17*np.cos(4*x - 2.5*y) + 0.11*np.cos(7*x + 4*y)
    for n in (4, 8, 16, 32, 64, 128, 256, 512):
        noise = zoom(rng.normal(size=(n, n)), size/n)
        height += (0.53 - np.abs(noise)) / n**0.93
    z = (height - height.min()) * (3200 / np.ptp(height))
    with rasterio.open(path, "w", driver="GTiff", height=size, width=size, count=1,
                       crs="EPSG:32651", transform=from_origin(420000, 3740000, 30, 30),
                       dtype="int16", compress="deflate") as ds:
        ds.write(z.round().astype("int16"), 1)
        ds.set_band_description(1, "Elevation (m)")


if __name__ == "__main__":
    db, dem = Path("青屿河湾.gdb"), Path("云岭高程.tif")
    if db.exists() or dem.exists():
        raise SystemExit("Run in a new directory. One or both outputs already exist.")
    make_gdb(db)
    make_terrain(dem)
    print(db.resolve(), dem.resolve(), sep="\n")
