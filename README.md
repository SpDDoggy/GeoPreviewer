<p align="right"><strong>English</strong> · <a href="README.zh-CN.md">简体中文</a></p>

<p align="center">
  <img src="assets/readme/logo.png" width="96" alt="GeoPreviewer"><br>
  <img src="assets/readme/wordmark.svg" width="384" alt="GeoPreviewer"><br>
  <strong>A fast, lightweight geospatial data viewer.</strong>
</p>

<p align="center">
  <a href="https://github.com/SpDDoggy/GeoPreviewer/releases/latest"><img src="https://img.shields.io/badge/dynamic/json?url=https%3A%2F%2Fraw.githubusercontent.com%2FSpDDoggy%2FGeoPreviewer%2Fmain%2Fupdate-manifest.json&amp;query=%24.version&amp;labelColor=455569&amp;color=527BA7&amp;label=Release" alt="Release"></a>
  <a href="https://github.com/SpDDoggy/GeoPreviewer/releases"><img src="https://img.shields.io/github/downloads/SpDDoggy/GeoPreviewer/total?style=flat&amp;labelColor=455569&amp;color=527BA7&amp;label=Downloads" alt="Downloads"></a>
  <a href="https://github.com/SpDDoggy/GeoPreviewer/releases/latest"><img src="https://img.shields.io/badge/Windows-x64-405978?style=flat&amp;labelColor=455569&amp;color=527BA7&amp;label=Windows" alt="Windows"></a>
  <a href="https://github.com/SpDDoggy/GeoPreviewer/stargazers"><img src="https://img.shields.io/github/stars/SpDDoggy/GeoPreviewer?style=flat&amp;labelColor=455569&amp;color=527BA7&amp;label=Stars" alt="Stars"></a>
</p>

<p align="center">
  <a href="https://github.com/SpDDoggy/GeoPreviewer/releases/latest"><strong>Download</strong></a> · <a href="docs/">Documentation</a> · <a href="CHANGELOG.md">Changelog</a> · <a href="sdk/">SDK</a>
</p>

<h2 align="center">Geospatial data, made simple.</h2>

**What if opening a geodatabase were as easy as opening a photo?**

That question inspired GeoPreviewer. Open a dataset, browse its layers, and select a record to see exactly where it belongs on the map.

When you need to go further, export selected features, run spatial analysis with plugins, or turn your map into a print-ready layout.

<table>
  <tr>
    <td width="50%" valign="top"><strong>Fast & lightweight</strong><br>Drag a file into the workspace to start exploring.</td>
    <td width="50%" valign="top"><strong>Broad format support</strong><br>Open geodatabases, vector files, imagery, and CAD drawings.</td>
  </tr>
  <tr>
    <td width="50%" valign="top"><strong>Linked map and table</strong><br>Select a feature or a row to highlight it in both views.</td>
    <td width="50%" valign="top"><strong>Extensible workspace</strong><br>Add tools with plugins or connect an AI assistant through MCP.</td>
  </tr>
</table>

## Core Features

### Geodatabase Explorer

**Browse a geodatabase like a folder.**

Open a File Geodatabase (.gdb) or Personal Geodatabase (.mdb) to browse feature datasets, feature classes, and standalone tables. Search by name, check layers to display them together, or sort by feature count.

[![CityAtlas.gdb — displaying layers, searching for Park and sorting by feature count](assets/readme/en-catalog.gif)](assets/readme/en-catalog.gif)

<table>
  <tr>
    <td width="33%" align="center"><a href="assets/readme/en-tree.png"><img src="assets/readme/en-tree.png" width="100%" alt="Catalog hierarchy"></a><br><strong>Catalog hierarchy</strong></td>
    <td width="33%" align="center"><a href="assets/readme/en-search.png"><img src="assets/readme/en-search.png" width="100%" alt="Quick search"></a><br><strong>Quick search</strong></td>
    <td width="33%" align="center"><a href="assets/readme/en-sort.png"><img src="assets/readme/en-sort.png" width="100%" alt="Sorting options"></a><br><strong>Sorting options</strong></td>
  </tr>
</table>

### Map Viewer

**From a citywide view to a single building.**

Zoom in on Port Hercule in Monaco and pan west to La Condamine. Toggle building footprints and adjust opacity to compare them with the street network. Select a block of buildings, then click the market hall to inspect its name, use, and footprint area.

[![Monaco • Port Hercule and the market hall in La Condamine](assets/readme/en-map.gif)](assets/readme/en-map.gif)

Monaco · [© OpenStreetMap contributors](https://www.openstreetmap.org/copyright) · [Geofabrik](https://download.geofabrik.de/europe/monaco.html)

<table>
  <tr>
    <td width="33%" align="center"><a href="assets/readme/en-navigation.png"><img src="assets/readme/en-navigation.png" width="100%" alt="Map navigation"></a><br><strong>Map navigation</strong></td>
    <td width="33%" align="center"><a href="assets/readme/en-layers.png"><img src="assets/readme/en-layers.png" width="100%" alt="Layer control"></a><br><strong>Layer control</strong></td>
    <td width="33%" align="center"><a href="assets/readme/en-identify.png"><img src="assets/readme/en-identify.png" width="100%" alt="Feature identification"></a><br><strong>Feature identification</strong></td>
  </tr>
</table>

### Attribute Table

**Find the building behind a row, or the record behind a building.**

Which buildings in Monaco have a footprint larger than 1,000 m²? Sort the table by area, run `"Area_m2" > 1000`, and show only the matching rows. Of the 1,382 buildings in this sample, **160 match**, with a combined footprint of **385,505.8 m²**.

[![Query building footprints, review field statistics and zoom to Espace Saint-Antoine](assets/readme/en-table.gif)](assets/readme/en-table.gif)

<table>
  <tr>
    <td width="33%" align="center"><a href="assets/readme/en-linked.png"><img src="assets/readme/en-linked.png" width="100%" alt="Linked views"></a><br><strong>Linked views</strong></td>
    <td width="33%" align="center"><a href="assets/readme/en-query.png"><img src="assets/readme/en-query.png" width="100%" alt="SQL query"></a><br><strong>SQL query</strong></td>
    <td width="33%" align="center"><a href="assets/readme/en-summary.png"><img src="assets/readme/en-summary.png" width="100%" alt="Field statistics"></a><br><strong>Field statistics</strong></td>
  </tr>
</table>

<details>
<summary><strong>Attribute Editing</strong></summary>

Edit supported fields directly in the table or paste values into multiple cells. Save the changes or undo them before saving. This example edits a building name on a copy of the dataset and reverts the change.

![Editing and reverting a building name](assets/readme/en-edit.gif)

</details>

Monaco · [© OpenStreetMap contributors](https://www.openstreetmap.org/copyright) · [Geofabrik](https://download.geofabrik.de/europe/monaco.html)

<table>
  <tr>
    <td width="50%" valign="top">
      <strong>Symbology & Styles</strong><br><br>
      <a href="assets/readme/en-style.gif"><img src="assets/readme/en-style.gif" width="100%" alt="Symbology & Styles"></a><br><br>
      Group building footprints into five area classes using natural breaks. Darker blues mark larger buildings. Save symbols and color ramps in the style library.
    </td>
    <td width="50%" valign="top">
      <strong>Data Management & Export</strong><br><br>
      <a href="assets/readme/en-export.png"><img src="assets/readme/en-export.png" width="100%" alt="Data Management & Export"></a><br><br>
      Pin frequently used sources, add layers by dragging files into the workspace, and export a selection to GeoPackage or Shapefile. For a list of records, use CSV or Excel.
    </td>
  </tr>
</table>

[Style library](assets/screenshots/styles.png) · [Rendering methods](TOUR.en.md#design-a-map) · [Export formats](docs/formats.md)

### Print Layout

Turn the current view into a printable map. Set the map frame to 1∶40,000 on landscape A4, arrange the legend, scale and north arrow, then export the page as PNG or TIFF.

[![Choosing a layout template and adjusting the legend](assets/showcase/layout.gif)](assets/showcase/layout.gif)

[Finished A4 map](assets/showcase/qingyu-map.png) · [District map](assets/showcase/district-map.png) · [Layout guide](TOUR.en.md#print-layouts)

<table>
  <tr>
    <td width="50%" valign="top">
      <strong>ArcGIS Compatibility</strong><br><br>
      <a href="assets/screenshots/styles.png"><img src="assets/screenshots/styles.png" width="100%" alt="ArcGIS Compatibility"></a><br><br>
      Open MXD, LYR and LYRX files with the built-in GeoBridge. Repair broken layer paths, import MXD layouts, and browse STYLE and STYLX libraries.
    </td>
    <td width="50%" valign="top">
      <strong>Personalization</strong><br><br>
      <a href="assets/showcase/preferences.gif"><img src="assets/showcase/preferences.gif" width="100%" alt="Personalization"></a><br><br>
      Choose how the wheel zooms, how clicks select features, and when tables use pages. Switch the interface between English, Chinese, French and Russian.
    </td>
  </tr>
</table>

## AI Integration

Connect an MCP client to GeoPreviewer and try this request with the [Qingyu sample](examples/Qingyu.geojson) and its [land use palette](examples/land-use.json).

> Open Qingyu.geojson and apply the colors from land-use.json. Select parcels where 片区 is 青屿 and 用地 is 公园. Zoom to the selection and report the total of the 公顷 field. Leave the source file unchanged.

The sample contains **6 matching parks covering 16.51 hectares**. [Connect a client](docs/developers.md) · [MCP tools](sdk/mcp-guide.md) · [Workflows](sdk/workflow.md)

## Performance

How long does it take to return to the full extent of a five-million-point Shapefile? The median fell from **24.062 s to 0.484 s** across five alternating runs of two 5.0 development builds.

[![Shapefile rendering times before and after optimization](assets/showcase/rendering.en.svg)](assets/showcase/rendering.en.svg)

The test used the same uniformly distributed points, QIX index and 1280 × 720 viewport. Timing ends when pixels are ready in the background and excludes startup and screen presentation. [Method and FileGDB results](TOUR.en.md#performance)

## Supported Formats

| Data | Formats |
| --- | --- |
| Geodatabases | FileGDB · Personal GDB · GeoPackage · SQLite |
| Vector & tables | SHP · DBF · GeoJSON · KML/KMZ · FlatGeobuf · MapInfo · OSM PBF · CSV · TXT |
| CAD & exchange | DXF · DGN v7 · E00 · S-57 · DWG (experimental 2D preview) |
| Imagery & grids | GeoTIFF · IMG · VRT · HGT · ASCII Grid · ENVI DAT |
| Tiles & services | MBTiles · PMTiles · MVT · TPKX · WMTS |
| Projects & styles | MXD · LYR · LYRX · STYLE · STYLX |
| Archives | ZIP · 7z · RAR |

[Input formats, companion files and export options](docs/formats.md)

## Plugin Ecosystem

Open **Settings → Extension Marketplace** to browse and install plugins. Review permissions before enabling a plugin, then restart GeoPreviewer.

- [Spatial Analysis](plugins/SpatialAnalysis/) · Buffer six parks by 300 m and intersect the result with residential parcels.
- [Network Analysis](plugins/NetworkAnalysis/) · Compare the outbound and return routes on a street network with one-way roads.

[![Park buffers and routes on a one-way street network](assets/showcase/analysis.en.svg)](assets/showcase/analysis.en.svg)

[Official plugins](plugins/) · [Community registry](https://github.com/SpDDoggy/GeoPreviewer-PluginRegistry) · [Build a plugin](sdk/)

## Download & Installation

**[Download for Windows x64](https://github.com/SpDDoggy/GeoPreviewer/releases/latest)** · [Gitee mirror](https://gitee.com/springdoogy/GeoPreviewer-Releases/releases) · [All releases](https://github.com/SpDDoggy/GeoPreviewer/releases) · [Changelog](CHANGELOG.md)

Run the self-contained installer ending in `win-x64-self-contained-setup.exe`. It includes the runtime. Check for updates in Settings.

## Documentation

[Product tour](TOUR.en.md) · [Getting started in Chinese](docs/quickstart.md) · [Sample datasets](examples/) · [Guides](docs/)

## Developer Center

Start with the [lookup panel](examples/qingyu.lookup/). Two JSON files define its permissions, entry point and controls. Add algorithms with Python or build custom map tools and data providers with .NET.

[SDK](sdk/) · [UI Kit](sdk/ui-kit/) · [Python](examples/python-worker/) · [.NET](examples/managed/) · [Data providers](examples/providers/) · [MCP](mcp/) · [API](sdk/contracts/)

## Community & Support

[Report a bug or request a feature](https://github.com/SpDDoggy/GeoPreviewer/issues/new/choose) · [Contribute](CONTRIBUTING.md) · [Security](SECURITY.md) · [Sponsor Wangcai](docs/sponsor.md)

More from Wangcai · [DEMStudio](https://spddoggy.github.io/products/dem-studio/) · [DvStudio](https://spddoggy.github.io/products/dvstudio/)

## License

The [MIT license](LICENSE) covers the original SDK, MCP, plugin and example code in this repository. The desktop application, installer, branding, screenshots and documentation are excluded. [Scope and third-party notices](NOTICE.md)
