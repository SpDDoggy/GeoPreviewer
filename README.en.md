<p align="center">
  <img src="assets/banner/hero.en.svg" width="100%" alt="GeoPreviewer 5.0 · Spatial data at your fingertips">
</p>

<p align="center"><strong>Spatial data at your fingertips</strong></p>

<p align="center">
  <a href="https://github.com/SpDDoggy/GeoPreviewer/releases/tag/v4.3.0-stable.20261109002000"><img src="assets/banner/windows.svg" alt="Windows x64 · 4.3.0"></a>
  <a href="CHANGELOG.md"><img src="assets/banner/preview.svg" alt="5.0 Preview"></a>
  <a href="plugins/"><img src="assets/banner/plugins.svg" alt="Plugins · 86 + 18"></a>
  <a href="NOTICE.md"><img src="assets/banner/license.svg" alt="SDK + MCP · MIT"></a>
</p>

<p align="center">
  <a href="https://github.com/SpDDoggy/GeoPreviewer/releases/tag/v4.3.0-stable.20261109002000">Get 4.3.0</a> · <a href="docs/">Guides</a> · <a href="CHANGELOG.md">Changes</a> · <a href="sdk/">SDK</a> · <a href="docs/sponsor.md">Sponsor</a> · <a href="README.md">简体中文</a>
</p>

**GeoPreviewer** is a desktop GIS for Windows. Browse a geodatabase, check features against their attributes, prepare a subset for a colleague or turn the current map into a print layout.

**What if opening a GIS dataset were as simple as opening a photo?**

A new survey arrives. First you want to know which layers it contains. One parcel looks unusually large, so you follow its row to the map. A colleague needs the boundaries of just a few parcels. You already have them selected.

These everyday tasks have guided GeoPreviewer since its beginnings as GDB Previewer. The catalog, map, tables and layout now share one workspace, so a selection can carry through to analysis and cartography.

This page previews **5.0**, which has not been released. [4.3.0 is the current public download](https://github.com/SpDDoggy/GeoPreviewer/releases/tag/v4.3.0-stable.20261109002000).

[![Live desktop tour from all parcels to six parks and one feature](assets/showcase/workbench.gif)](assets/showcase/workbench.gif)

<p align="center">
  <a href="assets/screenshots/wide.png">Full map</a> · <a href="assets/screenshots/close.png">Selection</a> · <a href="assets/screenshots/one.png">One parcel</a> · <a href="docs/quickstart.md">Walkthrough</a>
</p>

<p align="center">
  <a href="#open-your-data">Open</a> · <a href="#inside-a-geodatabase">Catalog</a> · <a href="#the-attribute-table">Tables</a> · <a href="#explore-the-map">Map</a> · <a href="#imagery-and-terrain">Raster</a> · <a href="#design-a-map">Styles</a> · <a href="#print-layouts">Layouts</a>
</p>
<p align="center">
  <a href="#spatial-analysis">Analysis</a> · <a href="#network-analysis">Networks</a> · <a href="#make-it-yours">Settings</a> · <a href="#gis-with-ai">AI</a> · <a href="#extensions-and-development">Plugins</a> · <a href="#performance">Performance</a>
</p>

## Open your data

Open the entire `.gdb` directory in Explorer to see datasets, feature classes and tables. Set GeoPreviewer as the default for GDB folders in Settings → File associations to open them with a double-click.

Open a file or database from Home, then drag in another source to compare surveys. Pin frequent projects, filter the recent list to pinned items or jump back to their folders.

<p align="center">
  <a href="assets/screenshots/associations.png"><img src="assets/screenshots/associations.png" width="49%" alt="Windows file association controls"></a>
  <a href="assets/screenshots/csv.png"><img src="assets/screenshots/csv.png" width="49%" alt="Import six observations from longitude and latitude"></a>
</p>

**Starting with coordinates?** Open the [six-station CSV](examples/atlas/stations.csv), check the encoding, separator and header, choose 经度 (longitude) for X and 纬度 (latitude) for Y, and select WGS 1984 for this sample.

### From databases to offline tiles

| Family | Supported inputs |
| --- | --- |
| Databases | File Geodatabase (.gdb), Personal Geodatabase (.mdb), GeoPackage, SQLite |
| Vector and tables | Shapefile, DBF, GeoJSON, GeoJSONSeq, TopoJSON, KML / KMZ, FlatGeobuf, MapInfo TAB / MIF, OSM PBF |
| CAD | DXF, experimental 2D DWG preview, DGN v7 |
| Interchange | ArcInfo E00, S-57 (.000) |
| Imagery | GeoTIFF, TIFF, IMG, JPEG, PNG, BMP, local VRT, FileGDB and GeoPackage rasters |
| Elevation and grids | ASCII Grid, ArcGIS GRID, SRTM HGT, ENVI DAT, BIL / BIP / BSQ, Surfer GRD, SAGA SDAT, XYZ |
| Tiles | MBTiles, vector PMTiles, MVT, raster TPKX |
| Coordinates and archives | CSV, TXT, ZIP, 7z, RAR |

Pick a supported source inside an archive. Keep companion files together for formats such as Shapefile. [Reading, editing and export limits](docs/formats.md) vary by format.

## Inside a geodatabase

Search a survey database, narrow the results to polygons and sort by feature count. Matching groups expand during a search and return to their previous state when the query is cleared. **Catalog sorting leaves map drawing order intact.**

[![Eight FileGDB feature classes displayed together](assets/screenshots/database.png)](assets/screenshots/database.png)

The [Qingyu sample database](examples/atlas/) splits 825 polygons into eight feature classes, including 412 residential parcels and 57 parks. Toggle water, forest and parks to check how their edges meet along the river.

<p align="center">
  <a href="assets/screenshots/fields.png"><img src="assets/screenshots/fields.png" width="49%" alt="Field definitions"></a>
  <a href="assets/screenshots/crs.png"><img src="assets/screenshots/crs.png" width="49%" alt="Source CRS and extent"></a>
</p>

- **Browse** points, lines, polygons, annotations, rasters and tables. Select several layers to zoom, copy paths or export together.
- **Inspect** geometry, record counts, field names, aliases, types, lengths, precision, nullability and defaults. Copy the extent and original coordinate reference definition.
- **Organize** writable FileGDB feature classes by name and alias. Gather several sources into a new GDB after reviewing name collisions and skipped objects. Raster datasets are excluded from this operation.

## The attribute table

**Go from a row to a parcel and back.** Dock the table below the map and click a record to highlight its geometry and read the attributes on the right. Select several parcels to compare shared values. Float the table on a second monitor for its own geometry preview.

[![Dock the table, zoom in and show only six selected parks](assets/showcase/attributes.gif)](assets/showcase/attributes.gif)

<p align="center">
  <a href="assets/screenshots/table.png">Docked table</a> · <a href="assets/screenshots/focused.png">Selected records</a> · <a href="assets/screenshots/sql.png">SQL editor</a>
</p>

Keep several tables open in tabs, switch between field names and aliases, hide columns and copy rows, columns or cells. Sort by up to three fields. Choose automatic paging, always page or load in one pass where possible. Search and sorting operate on the loaded page.

### Find six parks among 825 polygons

Open [Qingyu.geojson](examples/Qingyu.geojson). Build conditions visually or enter the SQL below. Each mode keeps a draft. Search fields by name or alias, check syntax and preview the match count. The two fields mean district and land use.

~~~sql
"片区" = '青屿' AND "用地" = '公园'
~~~

[![Six parks total 16.51 ha, the largest is 6.84 ha](assets/showcase/selection.en.svg)](assets/showcase/selection.en.svg)

The area fields add up to **16.51 ha**. Replace the selection, add or remove features, or refine the current set. Use `"编号" = 'QY-0051'` to inspect the largest parcel at 6.84 ha.

### Check quality and distribution

<p align="center">
  <a href="assets/screenshots/classes.png"><img src="assets/screenshots/classes.png" width="49%" alt="Land use frequencies"></a>
  <a href="assets/screenshots/stats.png"><img src="assets/screenshots/stats.png" width="49%" alt="Area distribution and totals"></a>
</p>

Open field statistics from a column header. Selected rows take priority. With no selection, the scope is the displayed rows. Across all 825 records above, residential land accounts for 49.9% of records in eight categories. Switch to area for the range, mean and sum.

Check codes for nulls, duplicates and uniqueness, text for length and dates for time spans.

### Correct a value

Writable FileGDB, Shapefile and MDB sources support cell edits on eligible fields. Paste multiple values, save changes or discard pending edits. When recoverable edits are found, choose whether to restore them. The Qingyu GeoJSON sample opens read-only.

## Explore the map

Do two surveys trace the same riverbank? Zoom in and toggle layers from the same source and CRS without losing the view. Fade the top layer to compare the boundaries underneath.

<p align="center">
  <a href="assets/screenshots/close.png"><img src="assets/screenshots/close.png" width="49%" alt="Shared attributes of six parks"></a>
  <a href="assets/screenshots/one.png"><img src="assets/screenshots/one.png" width="49%" alt="One park and its fields"></a>
</p>

- **Navigate** with the wheel, Alt + wheel for fine zoom or Ctrl + wheel for opacity. F fits the layer and Esc clears the selection.
- **Select** one feature or drag a box across layers. Add to the selection, inspect fields and copy coordinates or values.
- **Emphasize** matches with original colors, outlines, custom selection symbols or translucency. Fade, desaturate or hide the rest.
- **Control scale** by entering a denominator, locking the scale, setting a reference scale or returning to it.

### Coordinates and basemaps

<p align="center">
  <a href="assets/screenshots/basemaps.png"><img src="assets/screenshots/basemaps.png" width="49%" alt="Basemap connection settings"></a>
  <a href="assets/screenshots/set-spatialpreview.png"><img src="assets/screenshots/set-spatialpreview.png" width="49%" alt="Map navigation preferences"></a>
</p>

Find a CRS by name, EPSG code or zone. Qingyu uses geographic WGS 84 coordinates. Switch the map to EPSG:32651 to work in meters while the file keeps its original coordinates.

Add imagery, terrain, vector basemaps or offline tiles. Test custom XYZ and WMTS connections, configure layers, tile matrices and zoom levels, and inspect URL parameters, headers and key settings.

## Imagery and terrain

Assign red, green and blue bands for imagery, or use grayscale and pseudocolor for a single band. Adjust the range, clip percentiles or equalize the histogram to bring out detail.

[![One elevation grid in grayscale, classes, continuous color and shaded relief](assets/showcase/relief.gif)](assets/showcase/relief.gif)

<p align="center">
  <a href="assets/showcase/gray.png">Gray</a> · <a href="assets/showcase/steps.png">8 classes</a> · <a href="assets/showcase/land.png">Continuous</a> · <a href="assets/showcase/shade.png">Relief</a>
</p>

On this synthetic 30 m grid, classes separate elevation bands while continuous color and adjustable shading reveal ridges and valleys. [Generate the sample GeoTIFF](examples/atlas/).

## Design a map

**Same neighborhood, different questions.** Each of these 393 synthetic cells has a household count and a green space percentage. Warm colors show household concentration. Teal shows green cover. The last view uses natural breaks on household counts.

[![Single symbol, household counts, green cover and natural breaks](assets/showcase/themes.gif)](assets/showcase/themes.gif)

<p align="center">
  <a href="assets/showcase/homes.png">Households</a> · <a href="assets/showcase/parks.png">Green cover</a> · <a href="assets/showcase/viridis.png">Natural breaks</a> · <a href="examples/atlas/README.md#河谷街区的-393-个网格">Generate the grid</a>
</p>

### Eight vector renderers

| Renderer | What it shows | Example |
| --- | --- | --- |
| Single symbol | Location and outline | Study boundary |
| Unique values | Categories | Land use |
| Graduated colors | Numeric intervals | Population density |
| Bivariate colors | Two indicators together | More households and less green space |
| Unclassed colors | Continuous variation | Vegetation cover |
| Graduated symbols | Size classes | Stations by ridership band |
| Proportional symbols | Relative quantities | People served per facility |
| Rules | Conditional classes | Parcels flagged for review |

Classify numbers by natural breaks, equal intervals, quantiles, standard deviations or custom intervals. Edit point shape and size, stroke widths, dash patterns, offsets and caps, or solid, hatched and gradient fills. Duplicate and reorder symbol layers and edit class labels and colors in batches.

### Reuse ArcGIS style libraries

<p align="center">
  <a href="assets/screenshots/symbols.png"><img src="assets/screenshots/symbols.png" width="32%" alt="Land use symbol editor"></a>
  <a href="assets/screenshots/styles.png"><img src="assets/screenshots/styles.png" width="65%" alt="Symbol library and palettes"></a>
</p>

When a new survey follows an existing classification system, its codes can connect features to familiar map symbols.

1. **Browse** ArcGIS `.style` and ArcGIS Pro `.stylx` resources by name, class or code. Check for missing fonts, approximate previews and unsupported items.
2. **Match** a classification field. Inspect exact and approximate matches, choose among candidates and assign unmatched codes by hand.
3. **Review** the before and after previews, then apply the scheme. Save, favorite and organize symbols, palettes and classification schemes for other projects.

## Share just what a colleague needs

The same six parks can become a spreadsheet for review, boundaries for analysis or a layer for a globe viewer. Export from the catalog, table or map selection.

| Deliverable | Format | Options and scope |
| --- | --- | --- |
| Records | Excel (.xlsx), CSV | All records or a selection |
| GIS data | FileGDB, GeoPackage, Shapefile | Layers or selected features, depending on the entry point |
| CAD geometry | DXF, DWG | One feature class, with optional selection |
| Globe viewer | KML, KMZ | Folders per layer, name field, WGS 84 conversion |
| Map sheet | PNG, TIFF, JPEG, BMP | Page, pixel dimensions and resolution |

Check CAD points, lines, polygons and annotations separately. Confirm unknown reference systems with the provider and supply a PRJ or WKT definition when prompted. KML and KMZ retain convertible basic styles.

## Print layouts

[![Qingyu land use exported from GeoPreviewer on landscape A4](assets/showcase/qingyu-map.png)](assets/showcase/qingyu-map.png)

**Start from the current map.** The example uses landscape A4, a 237 × 157 mm map frame and a scale of 1∶40,000. Eight legend classes, a north arrow and a numeric scale sit in the sidebar. Printed at actual size, the frame covers about 9.48 × 6.28 km.

<p align="center">
  <a href="assets/showcase/layout.gif"><img src="assets/showcase/layout.gif" width="49%" alt="Applying a template and arranging elements"></a>
  <a href="assets/showcase/district-map.png"><img src="assets/showcase/district-map.png" width="49%" alt="A second map sheet showing households"></a>
</p>

<p align="center">
  <a href="assets/showcase/layout.gif">Layout demo</a> · <a href="assets/screenshots/layout.png">Still</a> · <a href="assets/showcase/district-map.png">Household map</a> · <a href="docs/quickstart.md#输出-a4-地图">Tutorial</a>
</p>

- **Page and frame** — Choose A4 or A3, orientation and a bottom or sidebar legend. Activate the frame to change its extent, synchronize the current view, rotate, clip or lock it.
- **Map furniture** — Adjust legend columns, patches, titles and spacing. Link bar and numeric scales to the frame and calibrate the north arrow.
- **Composition** — Place text, pictures, markers, borders, lines, arrows, polygons, source notes, CRS and date. Position in millimeters, align, distribute, match sizes, group, lock, reorder and flip.
- **Output** — Undo, redo, save, duplicate and reopen layouts. Set DPI, background, JPEG quality or TIFF compression.

## Spatial analysis

**86 tools in 17 groups.** Install Spatial Analysis from the extension store. Open the map toolbox, search by name, star a tool, check its parameters and add results back to the map or save them.

How much area is within 300 meters of the six parks? Buffer the selection and dissolve overlaps to get about **2.25 km²**, including the parks and some water. Intersect that result with residential parcels to measure residential coverage.

<p align="center">
  <a href="assets/showcase/hillshade.png"><img src="assets/showcase/hillshade.png" width="32%" alt="Hillshade"></a>
  <a href="assets/showcase/slope.png"><img src="assets/showcase/slope.png" width="32%" alt="Slope"></a>
  <a href="assets/showcase/aspect.png"><img src="assets/showcase/aspect.png" width="32%" alt="Aspect"></a>
</p>

Left to right, the plugin computed **hillshade, slope and aspect** from one synthetic elevation grid. [Inspect contours at 160 m intervals](assets/showcase/contours.png).

| Group | Operations |
| --- | --- |
| **Proximity** (5) | Buffer, multiple rings, nearest, near table, distance matrix |
| **Overlay** (7) | Clip, intersect, union, erase, identity, update, symmetric difference |
| **Spatial joins** (3) | Spatial join, nearest join, spatial summary |
| **Extraction** (4) | Attribute, location, extent, split |
| **Geometry** (6) | Dissolve, simplify, smooth, densify, snap, multipart to singlepart |
| **Conversion** (5) | Points to lines, lines to polygons, polygons to lines, feature to point, vertices |
| **Construction** (6) | Convex and concave hulls, minimum rectangle and circle, Voronoi, triangulation |
| **Measurement** (6) | Geometry, area, length, centroid, coordinates, bearing |
| **Sampling** (4) | Random points, points along lines, fishnet, hexagons |
| **Data** (5) | Merge, append, project, sort, calculate |
| **Topology** (6) | Find or remove duplicates, overlaps, gaps, invalid geometry, repair |
| **Statistics** (8) | Mean center, standard distance, standard ellipse, density clusters, global and local Moran’s I, hot spots, K-means |
| **Density** (3) | Kernel, point, line |
| **Interpolation** (3) | Inverse distance, natural neighbor, ordinary kriging |
| **Raster** (5) | Calculator, reclassify, mask, zonal statistics, resample |
| **Terrain** (5) | Slope, aspect, relief, hillshade, contours |
| **Hydrology** (5) | Fill, flow direction, accumulation, watersheds, streams |

## Network analysis

**18 tools in six groups.** A buffer can cross a river, while a route needs a bridge. Speed, one-way streets and barriers can change the route back.

[![Park buffers and a separate street network example](assets/showcase/analysis.en.svg)](assets/showcase/analysis.en.svg)

In the separate [street network example](plugins/NetworkAnalysis/demo/) on the right, two segments are westbound only. A to B takes **1,036.09 m** and B to A takes **769.62 m**.

| Group | Operations |
| --- | --- |
| **Network** (4) | Build network, nodes, dead ends, connected components |
| **Routes** (4) | Shortest, fastest, waypoints, alternatives |
| **Facilities** (4) | Nearest facility, reachable segments, service areas, OD cost matrix |
| **Accessibility** (3) | Cumulative opportunities, gravity, two-step floating catchment area |
| **Location and delivery** (2) | Minimum total cost location, optimal round trip |
| **Disruption** (1) | Road closure impacts |

<p align="center">
  <a href="plugins/SpatialAnalysis/">Spatial source</a> · <a href="plugins/NetworkAnalysis/">Network source</a> · <a href="plugins/NetworkAnalysis/docs/network-result.png">Route screenshot</a> · <a href="docs/quickstart.md#空间分析与网络分析">Reproduce both</a>
</p>

## Make it yours

<p align="center">
  <a href="assets/showcase/preferences.gif"><img src="assets/showcase/preferences.gif" width="49%" alt="Map, symbol, table and layout preferences"></a>
  <a href="assets/screenshots/set-symbology.png"><img src="assets/screenshots/set-symbology.png" width="49%" alt="Default and selected feature symbols"></a>
</p>

Choose wheel direction, pan gestures, selection behavior, default symbols, the order of names and aliases, digit grouping, table titles, paging thresholds and layout shortcuts.

**Local usage** shows lifetime and seven-day activity, active days, launches, source opens, foreground time, formats, workspaces, common actions and active hours. Clear these records locally.

**Storage and maintenance** includes export defaults, selective cache cleanup, configuration and log locations, diagnostic and performance logging, release notes and update checks.

**Languages** include the system preference, Simplified Chinese, English, French and Russian.

<p align="center">
  <a href="assets/screenshots/set-spatialpreview.png">Navigation</a> · <a href="assets/screenshots/set-attributetable.png">Paging</a> · <a href="assets/screenshots/set-layout.png">Shortcuts</a>
</p>

## GIS with AI

The local MCP server in 5.0 exposes **70 built-in tools** in an ordinary standalone session. Connect an MCP client and start with a task you can verify.

> Open Qingyu.geojson, inspect the fields and apply land-use.json. Select parks in Qingyu, list their IDs by area, zoom to them and show me the map. Leave the source unchanged.

Compare the result with the six parks above, then try these tasks.

| Task | Example request |
| --- | --- |
| Audit | List geometry, feature count and CRS for each layer. Check one field for nulls and duplicates. |
| Style | Keep roads and rivers unchanged. Preview a different fill and outline for housing. |
| Analyze | With the authorized plugin, buffer facilities, dissolve overlaps and intersect residential parcels. |
| Series | Apply a consistent palette and layout to several datasets. Preview the first sheet before export. |

Tools also cover workspace snapshots, bookmarks, field labels, spatial queries, measurement, coordinate transforms, edit transactions and workflows. A default session has its own workspace. Enable attachment in the target window to control an existing map. Authorize plugin tools separately and check what your client shares with external models.

<p align="center">
  <a href="docs/developers.md">Connect</a> · <a href="sdk/symbology.md">Batch maps</a> · <a href="sdk/workflow.md">Workflows</a> · <a href="mcp/">MCP source</a>
</p>

## Extensions and development

Browse, favorite and install extensions in Settings, or open a `.gpplugin` package or local plugin folder. Check the author, version and permissions, enable the extension and restart. Manage updates, disable, uninstall or package plugins from Settings.

**Need a field lookup panel for a team?** [plugin.json](examples/qingyu.lookup/plugin.json) declares access and entry points. [panel.json](examples/qingyu.lookup/panel.json) arranges the controls. The panel can list 825 rows while the map keeps six features selected.

[![A custom read-only lookup panel beside the map](assets/screenshots/plugin.png)](assets/screenshots/plugin.png)

| Project | Where to start |
| --- | --- |
| [SDK](sdk/) | [.NET contracts](sdk/contracts/) and [JSON schemas](sdk/schemas/) for commands, panels, menus, shortcuts and settings |
| [UI Kit](sdk/ui-kit/) | 28 controls and editable declarative templates |
| [Python](examples/python-worker/) | Scripts, isolated workers and [toolbox contributions](examples/spatial-extension/) |
| [.NET](examples/managed/) | Managed views, map tools, custom drawing and [data providers](examples/providers/) |
| [Official plugins](plugins/) | Algorithms, tool parameters and tests for both analysis toolboxes |
| [Automation](mcp/) | MCP tools, events, services and workflows |

Run this in PowerShell at the repository root with the .NET 10 SDK to build the server and validate the panel. Live GIS operations require the matching 5.0 desktop host.

~~~powershell
$panel = 'examples/qingyu.lookup'
dotnet run --project mcp -- `
  --plugin validate $panel
~~~

GeoPreviewer is partially open source. Original extension code is available under [MIT](LICENSE) for commercial use, modification and redistribution with notices preserved. The desktop core remains closed. See [license scope](NOTICE.md) for branding, screenshots, payment codes and third-party resources.

## Performance

[![Five million points, first preparation 27.281 s and return to full extent 0.484 s](assets/showcase/rendering.en.svg)](assets/showcase/rendering.en.svg)

How long does a first draw take compared with returning to full extent? The chart compares equivalent builds before and after optimization during 5.0 development. Five alternating trials used the same five million uniformly distributed SHP points, QIX index and fixed 1280 × 720 views. First and return times are medians up to background pixel readiness, excluding startup, catalog reads and presentation. Pixels and feature counts matched across 570 frames.

| FileGDB test | Before | After |
| --- | ---: | ---: |
| 3.46M points, median first full display | 6.95 s | 5.57 s |
| Median peak working set | 1.73 GiB | 1.48 GiB |
| 196k polygons, three scale changes | 674 / 318 / 291 ms | 121 / 112 / 132 ms |

[Methods and additional tests](docs/performance.md)

## Get GeoPreviewer

**[Download 4.3.0 for Windows x64](https://github.com/SpDDoggy/GeoPreviewer/releases/tag/v4.3.0-stable.20261109002000)**

Choose `self-contained` for a first installation or `framework-dependent` with a compatible .NET desktop runtime. **5.0 is not yet released.** The maps use fictional parcels, survey cells, terrain and streets to demonstrate 5.0.

<p align="center">
  <a href="examples/">Samples</a> · <a href="https://github.com/SpDDoggy/GeoPreviewer/issues/new/choose">Feedback</a> · <a href="CONTRIBUTING.md">Contribute</a> · <a href="SECURITY.md">Security</a>
</p>

## Support GeoPreviewer

I'm Wangcai, the developer of GeoPreviewer. I started with a simple wish to open a geodatabase as easily as a photo. Checking a row, organizing a delivery and preparing a map for a colleague shaped the application you see today.

If it saves you time, a one-time contribution via WeChat Pay or Alipay helps support format compatibility, large dataset testing and maintenance. A reproducible sample, a suggestion or a recommendation to a colleague helps too. Thank you!

<p align="center">
  <a href="assets/sponsors/wechat.png"><img src="assets/sponsors/wechat.png" width="164" alt="WeChat Pay"></a>　
  <a href="assets/sponsors/alipay.png"><img src="assets/sponsors/alipay.png" width="164" alt="Alipay"></a>
</p>
<p align="center">
  <a href="assets/sponsors/wechat.png">WeChat Pay</a>　 · 　<a href="assets/sponsors/alipay.png">Alipay</a>
</p>

<p align="center">
  <a href="docs/sponsor.md">Sponsor</a> · <a href="https://spddoggy.github.io/products/gdb-previewer/">Product site</a> · <a href="https://github.com/SpDDoggy/GeoPreviewer/releases">Releases</a> · <a href="README.md">简体中文</a>
</p>

### More projects

[DEMStudio](https://spddoggy.github.io/products/dem-studio/) · Terrain visualization and rendering　 / 　[DvStudio](https://spddoggy.github.io/products/dvstudio/) · ArcGIS Pro extensions
