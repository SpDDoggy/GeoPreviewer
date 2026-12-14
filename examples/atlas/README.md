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
