<p align="center">
  <img src="assets/readme/hero.en.svg" width="100%" alt="GeoPreviewer 5.0 · Explore data, analyze places, publish maps">
</p>

<p align="center">
  <strong>5.0 preview</strong> · <a href="https://github.com/SpDDoggy/GeoPreviewer/releases/tag/v4.3.0-stable.20261109002000"><strong>Download 4.3.0</strong></a> · <a href="README.md">简体中文</a>
</p>

**GeoPreviewer** is a desktop GIS for inspecting local data, checking features against their attributes, and preparing maps for print. This page previews **5.0 on Windows x64**. Version 5.0 has not been released. The available installer is **4.3.0**.

[![GeoPreviewer 5 selecting six park parcels in the Qingyu example and inspecting their attributes](assets/readme/workbench.gif)](assets/readme/wide.png)

[Map](assets/readme/wide.png) · [Selection](assets/readme/close.png) · [Details](assets/readme/one.png) · [GeoJSON](examples/Qingyu.geojson)

## Find six park parcels

Open [Qingyu.geojson](examples/Qingyu.geojson), a fictional land-use dataset. Show the layer named 青屿河湾, classify it by the 用地 (land use) field, and run this query. The field names and values are part of the data and stay in Chinese when you switch the interface language.

```sql
"片区" = '青屿' AND "用地" = '公园'
```

Zoom to the selection. The six parcels cover **16.51 hectares** in total, based on their recorded areas. Select `QY-0051` to inspect the largest parcel at 6.84 hectares. You can dock the attribute table below the map or move it to a second screen.

## Export data or maps

Export selected features to GeoPackage for further analysis or KMZ for viewing on a globe. For a printed map, clear the selection and switch to the layout workspace. The example uses an A4 landscape page, a 1:40,000 map, a legend and a north arrow.

<p align="center">
  <a href="assets/readme/layout.png"><img src="assets/readme/layout.png" width="49%" alt="Layout editor"></a>
  <a href="assets/readme/qingyu-map.png"><img src="assets/readme/qingyu-map.png" width="49%" alt="Qingyu A4 land-use map exported by GeoPreviewer"></a>
</p>

[Print map](assets/readme/qingyu-map.png) · [Color scheme](examples/land-use.json) · [Step-by-step tutorial in Chinese](docs/quickstart.md)

<details>
<summary>Formats and file handling</summary>

- Open a FileGDB as a complete folder. MDB and GeoPackage files open directly.
- Keep Shapefile components together. GeoJSON, KML, KMZ, DXF, GeoTIFF, imagery and offline tiles are also supported. DWG support is experimental and limited to 2D preview.
- Import coordinates from CSV or TXT by specifying X, Y and the source coordinate system.
- Export data to CSV, Shapefile, FileGDB, vector GeoPackage, KML or KMZ. Export maps to PNG, TIFF, JPEG or BMP.

[Detailed format notes in Chinese](docs/formats.md)

</details>

## Two ways to measure distance

![Merged park buffers and a street network with one-way restrictions](assets/readme/analysis.en.svg)

**[Spatial Analysis](https://github.com/SpDDoggy/GPPlugins-official-SpatialAnalysis) · 86 tools**

Buffer the six parks by 300 m and dissolve overlaps. The resulting footprint covers about **2.25 km²**, including the parks and parts of the river. A distance buffer can cross water, so it cannot tell you how far someone can walk.

**[Network Analysis](https://github.com/SpDDoggy/GPPlugins-official-NetworkAnalysis) · 18 tools**

In the separate [street network example](https://github.com/SpDDoggy/GPPlugins-official-NetworkAnalysis/tree/main/demo), two westbound streets force a detour. The shortest route from A to B is **1,036.09 m**. Returning from B to A takes **769.62 m**.

Both toolboxes are optional plugins. The main application handles browsing, attribute queries and map layouts on its own.

## MCP and custom panels

Open PowerShell in the 5.0 installation directory to inspect the local MCP service and print its client configuration.

```powershell
$gp = '.\app\GeoPreviewer.Mcp.exe'
& $gp --describe
& $gp --print-config generic
```

MCP uses an isolated workspace by default. To try it, ask a connected client to inspect the fields in Qingyu.geojson, select the six parks, and return their parcel IDs and area values without modifying the file.

[![Areas of all six selected parks in hectares, plotted with their actual footprints](assets/readme/selection.en.svg)](docs/quickstart.md)

The [read-only sample panel](examples/qingyu.lookup) uses two JSON files to combine a layer picker, a SQL filter and a results grid. [See the panel](assets/readme/plugin.png) or [follow the developer guide in Chinese](docs/developers.md).

This repository contains documentation, sample data and a panel example. The desktop core is private.

## Downloads and support

For [Windows x64 version 4.3.0](https://github.com/SpDDoggy/GeoPreviewer/releases/tag/v4.3.0-stable.20261109002000), choose `self-contained` to include the .NET runtime. Choose `framework-dependent` if the compatible .NET Desktop Runtime is already installed.

[Report an issue](https://github.com/SpDDoggy/GeoPreviewer/issues/new) with your version, file format and steps to reproduce. Please remove sensitive details from screenshots. To support development, visit the author page in Settings.

[Product site](https://spddoggy.github.io/products/gdb-previewer/) · [Release history](https://github.com/SpDDoggy/GeoPreviewer/releases) · [简体中文](README.md)
