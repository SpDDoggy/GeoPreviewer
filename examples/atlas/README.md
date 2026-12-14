# 八个要素类与一幅高程栅格

[generate.py](generate.py) 在当前目录生成两个独立样例。两者均为合成数据，空间范围不同。脚本不会覆盖已有的同名输出。

## 生成文件

使用 Python 3.12 和带有 OpenFileGDB 写入支持的 Pyogrio。在仓库根目录打开 PowerShell。

~~~powershell
python -m venv .venv
$python = (Resolve-Path .venv/Scripts/python.exe).Path
& $python -m pip install geopandas numpy pyogrio rasterio scipy
$script = (Resolve-Path examples/atlas/generate.py).Path
$output = New-Item -ItemType Directory -Path (Join-Path $env:TEMP ([guid]::NewGuid()))
Push-Location $output.FullName
try { & $python $script } finally { Pop-Location }
~~~

## 地理数据库

打开整个 `青屿河湾.gdb` 目录。原来的 [825 个图斑](../Qingyu.geojson) 按「用地」分成八个要素类并投影到 EPSG:32651。分别勾选各层，按[颜色表](../land-use.json)为每层设单色。居住层有 412 条，公园层有 57 条，其中青屿片区有 6 条。

![八个要素类在 GeoPreviewer 中叠加](../../assets/screenshots/database.png)

## 栅格

单独打开 `云岭高程.tif`。这是 1,536 × 1,536 的单波段模拟高程，像元大小为 30 米。选用连续地形色带，加上阴影后观察山脊和谷地。以下对象可直接作为 [MCP 符号工具](../../sdk/symbology.md)的 `style`。

~~~json
{"mode":"Pseudocolor","stretch":"PercentClip","clipPercent":2,"colorRamp":"Terrain","classCount":0,"relief":0.63}
~~~

![模拟高程的分层设色与阴影](../../assets/screenshots/terrain.png)

## 六个调查点

在「打开文件」中选择 [stations.csv](stations.csv)，勾选首行表头，分别选择「经度」为 X、「纬度」为 Y，指定 WGS 1984。文件内的 6 组坐标是虚构数据，可用于练习坐标文本导入。

## 河谷街区的 393 个网格

使用 Python 3 标准库运行 [districts.py](districts.py)。在仓库根目录执行以下命令，程序在临时目录生成一份虚构的 GeoJSON，不需要安装上方的地理数据依赖。

~~~powershell
$script = (Resolve-Path examples/atlas/districts.py).Path
$output = New-Item -ItemType Directory -Path (Join-Path $env:TEMP ([guid]::NewGuid()))
Push-Location $output.FullName
try { python -X utf8 $script } finally { Pop-Location }
~~~

打开生成的「河谷街区.geojson」，勾选图层。可用下面的参数重现[首页动图](../../assets/showcase/themes.gif)。每行 JSON 分别是一次 `geopreviewer_apply_symbology` 调用的 `style` 值。源路径和图层编号使用 `geopreviewer_inspect_source` 实际返回的值。

~~~json
{"field":"住户","breaks":[0,85,160,260,350,500,900],"colors":["#F5EBD7","#F5CF91","#F3A061","#DC6248","#A53352","#572652"],"outline":"#FFFFFF","width":0.9}
~~~

~~~json
{"field":"绿地率","breaks":[0,10,20,35,50,70,100],"colors":["#E4EED9","#B3D8A3","#7FC4A1","#4FA2A0","#237481","#11384C"],"outline":"#FFFFFF","width":0.9}
~~~

~~~json
{"field":"住户","method":"NaturalBreaks","classes":7,"scheme":"gp.science.viridis"}
~~~

自动分级使用独立的参数组合。需要再改描边时，通过单独的样式修改操作更新。
