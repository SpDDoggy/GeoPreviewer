[GeoPreviewer](../README.zh-CN.md)　/　5.0　/　数据格式

# 打开数据，选择交付格式

## 读取与预览

| 类型 | 支持的输入 |
| --- | --- |
| 地理数据库 | File Geodatabase（GDB）、Personal Geodatabase（MDB）、GeoPackage、SQLite |
| 矢量与表格 | Shapefile、独立 DBF、GeoJSON、GeoJSONSeq、TopoJSON、KML、KMZ、FlatGeobuf、MapInfo TAB / MIF、OSM PBF |
| CAD 与交换格式 | DXF、DGN v7、ArcInfo E00、S-57（.000），DWG 为试验性二维只读预览 |
| 影像 | TIFF、GeoTIFF、IMG、JPEG、PNG、BMP、FileGDB 栅格、GeoPackage 栅格、本地栅格 VRT |
| 地形与网格 | ASCII Grid、HGT、BIL / BIP / BSQ、ENVI DAT、ArcGIS GRID、Surfer GRD、SAGA SDAT、规则网格 XYZ |
| 离线瓦片 | 矢量或 PNG / JPEG MBTiles、矢量 PMTiles、MVT、栅格 TPKX |
| 坐标表 | CSV、TXT，可指定 X/Y 字段与坐标系 |
| 压缩包 | ZIP、7z、RAR，按包内支持的数据源识别 |

以上列出 5.0 的读取范围。部分格式只提供浏览与查询。WebP MBTiles、DGN v8 和专业海图符号化不在此范围内。

## 需要保留哪些文件

- **GDB**　打开完整的 `.gdb` 目录。要从资源管理器双击打开，在「设置 → 文件关联」中检查 GDB 目录行的「默认打开」。
- **SHP**　同名的 `.shp`、`.shx`、`.dbf` 一起保留。已有 `.prj` 或 `.cpg` 时也一并复制，以便识别坐标系和编码。
- **栅格**　保留配套的头文件。ArcGIS GRID 可选目录或 `hdr.adf`。VRT 镶嵌采用相对路径，只引用同目录及子目录下的本地影像。
- **坐标表**　经纬度数据通常以经度为 X、纬度为 Y。用数据提供方给出的坐标系，避免仅根据列名猜测。

## 属性编辑与恢复

FileGDB、Shapefile 和 MDB 提供属性写回入口。能否保存还取决于数据源、图层、字段类型和当前写入权限。表格中可以修改可编辑的单元格、粘贴多格内容、保存或放弃尚未提交的编辑。程序检测到可恢复记录时会询问是否恢复。请在有权修改的数据副本上练习写入。

在表头菜单中可以调整显示字段，按最多三个字段排序，或查看字段的空值、重复、高频值与类型摘要。分页时搜索与排序针对已加载页。统计优先取选中行，否则取当前显示记录。

## 输出给谁

| 交付目标 | 推荐格式 | 输出前核对 |
| --- | --- | --- |
| 同事继续做 GIS 分析 | GeoPackage、FileGDB、Shapefile | 当前图层或所选要素、字段名、坐标系 |
| 在地球浏览器中核对位置 | KML、KMZ | 源坐标系、要素名称字段、符号转换 |
| 在表格软件中核对记录 | Excel（.xlsx）、CSV | 记录范围、字段与编码 |
| 在 CAD 中继续查看 | DXF、DWG | 每次导出一个要素类，可指定所选要素。核对图形和注记，不包含整套 CAD 工程设置 |
| 插入报告或交付整页地图 | PNG、TIFF、JPEG、BMP | 纸张、方向、图例、比例尺、输出分辨率 |

KML 与 KMZ 导出会转换为 WGS 84。数据缺少坐标系时，请先核对源坐标系，可用 PRJ 或 WKT 指定。复杂符号只保留可以转换的部分。

[用青屿河湾练习数据与地图输出](quickstart.md)　·　[返回主页](../README.zh-CN.md)
