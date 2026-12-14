<p align="center">
  <a href="docs/"><img src="assets/banner/hero.en.svg" width="100%" alt="GeoPreviewer 5.0 · Explore data, analyze places, publish maps"></a>
</p>

<p align="center">
  <a href="https://github.com/SpDDoggy/GeoPreviewer/releases/tag/v4.3.0-stable.20261109002000"><img src="assets/banner/windows.svg" alt="Windows x64 · 4.3.0"></a>
  <a href="CHANGELOG.md"><img src="assets/banner/preview.svg" alt="5.0 Preview"></a>
  <a href="plugins/"><img src="assets/banner/plugins.svg" alt="Plugins · 86 + 18"></a>
  <a href="NOTICE.md"><img src="assets/banner/license.svg" alt="SDK + MCP · MIT"></a>
</p>

<p align="center">
  <a href="https://github.com/SpDDoggy/GeoPreviewer/releases/tag/v4.3.0-stable.20261109002000"><strong>Download</strong></a> · <a href="docs/">Guides</a> · <a href="examples/">Examples</a> · <a href="sdk/">SDK</a> · <a href="mcp/">MCP</a> · <a href="docs/sponsor.md">Sponsor</a> · <a href="README.md">简体中文</a>
</p>

**GeoPreviewer** is a desktop GIS for Windows. Open a File Geodatabase from Explorer, find a feature class, and follow an attribute row to its location on the map. Send a colleague just the selected boundaries or lay out a complete map for print.

This page previews **5.0**, which has not been released. The [current Windows x64 download](https://github.com/SpDDoggy/GeoPreviewer/releases/tag/v4.3.0-stable.20261109002000) is **4.3.0**. [See the changes](CHANGELOG.md). Most linked guides are in Chinese.

[![GeoPreviewer selects six parks in Qingyu, zooms in and inspects a single parcel](assets/showcase/workbench.gif)](assets/screenshots/wide.png)

<p align="center">
  <a href="assets/screenshots/wide.png">Full map</a> · <a href="assets/screenshots/close.png">Selection</a> · <a href="assets/screenshots/one.png">Attributes</a> · <a href="docs/quickstart.md">Walkthrough</a>
</p>

## Find a parcel in a geodatabase

Compare two surveys of the same riverbank. Search the catalog, toggle layers and keep the same extent when the source and coordinate system match. Sorting by name, geometry type or feature count leaves the drawing order intact.

<p align="center">
  <a href="assets/screenshots/database.png"><img src="assets/screenshots/database.png" width="49%" alt="Eight FileGDB feature classes displayed together"></a>
  <a href="assets/screenshots/terrain.png"><img src="assets/screenshots/terrain.png" width="49%" alt="A synthetic elevation GeoTIFF with continuous terrain coloring and shading"></a>
</p>

<p align="center">
  <a href="docs/workbench.md">FileGDB · Land use</a>　 / 　<a href="examples/atlas/">GeoTIFF · Shaded relief</a>
</p>

| Input | What you can do |
| --- | --- |
| FileGDB, MDB, GeoPackage, SQLite | Browse tables, inspect field aliases and check coordinate systems. Overlay rasters from FileGDB and GeoPackage |
| SHP, GeoJSON, KML / KMZ, DXF | Link records to geometry and export selected features |
| CSV, TXT, DBF | Browse tables or plot coordinate text with an explicit encoding, X/Y fields and CRS |
| GeoTIFF, IMG, VRT, GRID, HGT | Choose bands, stretches and color ramps |
| MBTiles, PMTiles, TPKX, web basemaps | Open local tiles or configure request parameters and headers |
| ZIP, 7z, RAR | Pick a supported source inside the archive |

[Formats and limitations](docs/formats.md) · [Generate both sample datasets](examples/atlas/) · [Open GDB folders from Explorer](docs/workbench.md)

### Check a selection against the map

Dock multiple tables below the map. Click a record to locate its geometry. The filter builder and SQL editor keep separate drafts. Open [Qingyu.geojson](examples/Qingyu.geojson), a fictional dataset of 825 polygons. The original field names below mean district and land use.

~~~sql
"片区" = '青屿' AND "用地" = '公园'
~~~

[![The six selected park outlines and their areas, totaling 16.51 hectares](assets/showcase/selection.en.svg)](docs/quickstart.md#找出六块公园)

The six parks add up to **16.51 hectares**. Export them to GeoPackage for more GIS work, or put several layers in one KMZ with a folder per layer and a chosen name field. KML and KMZ output uses WGS 84. [Check CRS and style conversion](docs/formats.md#输出给谁).

## How long does it take to redraw?

[![Five million uniformly distributed points, first frame preparation from 53.433 to 27.281 seconds and return to full extent from 24.062 to 0.484 seconds](assets/showcase/rendering.en.svg)](docs/performance.md)

The chart compares equivalent **5.0 development builds** before and after optimization. Five alternating trials used fixed viewports. First frame and return to full extent are medians. Timing ends when pixels are ready in the background, excluding startup, catalog reads and presentation. Pixel output and feature counts matched across 570 comparison frames.

In a separate FileGDB test with about **3.46 million points**, median time to first complete display fell from 6.95 to 5.57 seconds. Median peak working set fell from 1.73 GiB to 1.48 GiB. [Methods, clustered points and polygon tests](docs/performance.md).

## Distance on a map and distance along a road

[![Dissolved park buffers on the left and two routes through a one-way network on the right](assets/showcase/analysis.en.svg)](docs/quickstart.md#空间分析与网络分析)

**[Spatial Analysis](plugins/SpatialAnalysis/) · 86 tools in 17 groups**

Buffer the selected parks by 300 meters and dissolve the overlaps. The result covers about **2.25 km²**, including water. Intersect it with residential parcels to measure housing coverage. Other tools include nearest features, geometry repair, slope, density and zonal statistics.

**[Network Analysis](plugins/NetworkAnalysis/) · 18 tools**

In the [street network example](plugins/NetworkAnalysis/demo/), two road segments allow westbound traffic only. A to B takes **1,036.09 m** while B to A takes **769.62 m**. Explore service areas, nearest facilities and the impact of blocked roads.

Install either plugin from the extension store in Settings. Restart, open the toolbox next to the map and search or star a tool. Add results to the map or save them to disk. [Repeat the analysis](docs/quickstart.md#空间分析与网络分析) · [Inspect the algorithms](plugins/).

## Make a print map

Match colors to eight land uses or classify numeric fields with natural breaks, quantiles or equal intervals. Browse and import symbols from ArcGIS `.style` and `.stylx` libraries, then check fonts and patterns on your map.

<p align="center">
  <a href="assets/screenshots/layout.png"><img src="assets/showcase/layout.gif" width="49%" alt="GeoPreviewer switches from map to layout, applies a sidebar and positions elements"></a>
  <a href="assets/showcase/qingyu-map.png"><img src="assets/showcase/qingyu-map.png" width="49%" alt="An exported A4 landscape map at 1 to 40,000"></a>
</p>

<p align="center">
  <a href="assets/showcase/layout.gif">Layout demo</a> · <a href="assets/screenshots/layout.png">Still</a> · <a href="assets/showcase/qingyu-map.png">A4 export</a> · <a href="examples/land-use.json">Palette</a>
</p>

Start with A4 or A3, choose a bottom or sidebar legend, and adjust the map frame, title, north arrow, scale and sources independently. Export to PNG, TIFF, JPEG or BMP. [Recreate this map at 1∶40,000](docs/quickstart.md#输出-a4-地图).

## Automate a repeatable task with MCP

An ordinary standalone session in 5.0 exposes **70 built-in tools**. Connect an MCP client and start with a request you can check against the sample.

> Open Qingyu.geojson and inspect its fields. Apply land-use.json. Select the parks in Qingyu, list their IDs by area, and zoom to the selection. Show me the map first. Leave the input file unchanged.

Check the six results above, then preview a new style, render a batch or edit a layout. The default session has its own workspace. Connecting to an open map requires permission in that window. Plugin tools have separate authorization. Check what data and screenshots your AI client may send to an external service.

[Connect a client](docs/developers.md#连接-mcp) · [Batch maps](sdk/symbology.md) · [Layouts](sdk/layout.md) · [Workflows](sdk/workflow.md) · [MCP source](mcp/)

## Build a first extension

[![The read-only panel lists 825 records while six parks remain selected](assets/screenshots/plugin.png)](docs/developers.md#图层速查面板)

[plugin.json](examples/qingyu.lookup/plugin.json) declares permissions. [panel.json](examples/qingyu.lookup/panel.json) defines the controls. A query can return all 825 records while six remain selected. With the .NET 10 SDK, run this in PowerShell from the repository root to build the server and validate the panel. Live GIS operations require the 5.0 desktop host.

~~~powershell
$panel = 'examples/qingyu.lookup'
dotnet run --project mcp -- `
  --plugin validate $panel
~~~

| Open source | Start here |
| --- | --- |
| [SDK](sdk/) | [.NET contracts](sdk/contracts/) · [JSON schemas](sdk/schemas/) · [28 UI controls](sdk/ui-kit/) |
| [Examples](examples/) | [Selection](examples/selection/) · [Python worker](examples/python-worker/) · [Managed panel](examples/managed/) · [Data provider](examples/providers/) |
| [Plugins](plugins/) | [Spatial Analysis](plugins/SpatialAnalysis/) · [Network Analysis](plugins/NetworkAnalysis/) · [Toolbox extension](examples/spatial-extension/) |
| [MCP server](mcp/) | [Protocol](mcp/Protocol.cs) · [Automation contracts](sdk/contracts/GeoPreviewer.Automation.Contracts/) · [Tests](mcp/tests/) |

The original extension code is available under the [MIT License](LICENSE). The desktop core is closed source. See the [license scope](NOTICE.md) for branding, artwork, payment codes and third-party assets.

## Download, contribute and sponsor

- **[Download 4.3.0 for Windows x64](https://github.com/SpDDoggy/GeoPreviewer/releases/tag/v4.3.0-stable.20261109002000)**. Choose `self-contained` for a first installation or `framework-dependent` with a compatible .NET desktop runtime.
- **[Report a problem or request a feature](https://github.com/SpDDoggy/GeoPreviewer/issues/new/choose)**. Include the version, format and a small reproducible case. A parcel ID from Qingyu may be enough.
- **[Contribute](CONTRIBUTING.md)** with a format sample, plugin, test or guide. [Report security issues privately](SECURITY.md).

If GeoPreviewer has saved you time, you can support its author, Wangcai, with a one-time contribution toward maintenance, format support and testing.

<p align="center">
  <a href="assets/sponsors/wechat.png"><img src="assets/sponsors/wechat.png" width="164" alt="WeChat Pay"></a>　
  <a href="assets/sponsors/alipay.png"><img src="assets/sponsors/alipay.png" width="164" alt="Alipay"></a>
</p>
<p align="center">
  <a href="assets/sponsors/wechat.png">WeChat Pay</a>　 · 　<a href="assets/sponsors/alipay.png">Alipay</a>
</p>

<p align="center">
  <a href="docs/sponsor.md">Support Wangcai</a> · <a href="https://spddoggy.github.io/products/gdb-previewer/">Product site</a> · <a href="CHANGELOG.md">Changelog</a> · <a href="https://github.com/SpDDoggy/GeoPreviewer/releases">Releases</a> · <a href="README.md">简体中文</a>
</p>
<p align="center">
  <a href="https://spddoggy.github.io/products/dem-studio/">DEMStudio</a>　 / 　<a href="https://spddoggy.github.io/products/dvstudio/">DvStudio</a>
</p>
