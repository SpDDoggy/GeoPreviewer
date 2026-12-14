# 属性、编辑、格式转换与数据质量

| MCP 工具 | 插件动作 | action |
| --- | --- | --- |
| geopreviewer_attribute_table | table.analyze | sort、filter、statistics、unique、calculate |
| geopreviewer_data_edit | data.edit | begin、insert、update、delete、calculate、status、undo、rollback、commit |
| geopreviewer_data_convert | data.convert | convert |
| geopreviewer_data_quality | data.quality | geometry、topology、duplicates、nulls |

每次调用都传入 source_path 绝对路径、table_id 整数和 action。细节参数放在 options 对象里。插件声明相应动作权限及 layers.read，选中图层可用 layer 对象指定。直接传入 source_path 或写入 output_path 时还需 data.files。MCP 示例中的路径和表号请换成本机实际值。

SHP、FileGDB、个人地理数据库 MDB 先调用 geopreviewer_inspect_source 获取 table_id。GeoJSON 和 CSV 传 0。一次操作读取单个图层，支持最多 10 万条记录、200 万个顶点。文本文件和原生数据行内容各限 128 MiB。使用二维坐标。请对最终成果核对投影、数值精度与字段类型。

## 属性表

| action | options | 返回内容 |
| --- | --- | --- |
| sort | field，descending 可选，默认 false | 按字段排序的要素 ID 和属性 |
| filter | expression | 谓词为真的记录 |
| statistics | field | 总数、空值数、不同值数、数值数、最小值、最大值、总和及均值 |
| unique | field | 不同值及其频数，按频数降序排列 |
| calculate | expression | 计算预览，按要素 ID 返回结果 |

列表可传 offset 和 limit。offset 从 0 开始，limit 默认 100，最大 1000。统计中的数值指标只计可解析的有限数值。表达式使用 DataColumn 行表达式，字段引用写成 [字段名]，字符串用单引号。只允许行内计算，最长 512 个字符。

~~~json
{"action":"filter","source_path":"D:/GIS/plot.gdb","table_id":4,"options":{"expression":"[AREA] >= 100 AND [TYPE] = '林地'","limit":50}}
~~~

## 编辑事务

在同一宿主中调用 begin，保存返回的 transaction_id。后续请求都带相同的 source_path、table_id 和 options.transaction_id。编辑按图层快照进行，commit 将成果写入全新路径，原数据保持不变。导出后在宿主中打开成果才能看到新版本。事务在进程退出或闲置 30 分钟后失效。每个宿主最多 8 个事务，撤销历史最多 100 步、累计 50 万行。

~~~json
{"action":"begin","source_path":"D:/GIS/plot.gdb","table_id":4}
~~~

以下示例把返回值写作 TX。先创建面积字段，然后提交新数据库。

~~~json
{"action":"calculate","source_path":"D:/GIS/plot.gdb","table_id":4,"options":{"transaction_id":"TX","field":"AREA_HA","expression":"[AREA] / 10000"}}
~~~

~~~json
{"action":"commit","source_path":"D:/GIS/plot.gdb","table_id":4,"options":{"transaction_id":"TX"},"output_path":"D:/GIS/plot_edited.gdb"}
~~~

| action | options 中的其他字段 |
| --- | --- |
| insert | 可选整数 id，缺省为最大 ID 加 1。传 properties 或 GeoJSON geometry，属性名须已存在 |
| update | id，传 properties 局部修改属性，或传 geometry 替换几何 |
| delete | id |
| calculate | field 为新字段或已有字段，expression 对全部记录求值 |
| undo | 撤销上一步 |
| status | 返回记录数、字段、末条记录 ID 和可撤销步数 |
| rollback | 放弃事务 |
| commit | 顶层 output_path 必填。失败后可更换路径重试 |

## 格式转换

~~~json
{"action":"convert","source_path":"D:/GIS/stations.csv","table_id":0,"options":{"x_field":"lon","y_field":"lat","crs":"EPSG:4326"},"output_path":"D:/GIS/stations.gdb"}
~~~

输出由扩展名决定。父目录须已存在，目标须为新路径，不能位于数据源、地理数据库、链接目录或程序安装目录内。转换保留坐标数值，不执行重投影。options.crs 可为文本输入指定 EPSG 代码或 WKT。MDB 只作输入。

- .gdb 输出新 FileGDB，含所选图层的要素和普通属性。其他图层、关系、附件、域、索引和数据库级配置不随单层转换复制。
- .shp 输出一组 Shapefile 文件。字段名最多 10 个 UTF-8 字节，文本值最多 254 个字节。原生输出要求同一几何族，目标驱动会重新分配要素 ID。日期、布尔等在原生输出中按文本写出。
- .geojson 输入为 FeatureCollection，支持整数 ID、标量属性、点、线、面及其多部件。缺少 crs 时按 EPSG:4326 读取。输出保留原始坐标，已知坐标系写入传统 crs 成员。
- .csv 使用 UTF-8 和逗号分隔，WKT 列保存几何。没有 WKT 时可用 x_field 和 y_field 指定点坐标。空白单元格读为 null，无损往返的数字列按数值读取。CSV 从 1 编号，坐标系须在再次导入时指定。

## 数据质量

~~~json
{"action":"topology","source_path":"D:/GIS/plot.gdb","table_id":4,"options":{"limit":200}}
~~~

geometry 检查空几何、无效几何和非简单几何。topology 另外检查重合、面内部重叠和交叉。duplicates 比较规范化后的精确几何，忽略属性。nulls 检查缺少或值为 null 的属性，可用 options.field 限定字段。

结果包含 checked_count、issue_count、truncated 和 issues。每条问题记录含 id 和 issue，涉及另一条要素时给出 other，缺失属性时给出 field。limit 默认 100，最大 1000，仅限制返回的明细条数。源文件解析失败时返回读取错误。
