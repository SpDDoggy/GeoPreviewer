# 官方开源插件

GeoPreviewer 5.0 的「设置 → 扩展超市」提供插件安装入口。也可以查看下方项目源码，在各插件目录构建 `.gpplugin`。普通浏览、查询和布局制图可以单独使用桌面端。

| 插件 | 功能与用例 | 独立项目 |
| --- | --- | --- |
| [空间分析 1.1.1](SpatialAnalysis/) | 17 组 86 个工具。距公园 300 米内有哪些居住用地？用缓冲区、融合与相交回答。 | [源码基线](https://github.com/SpDDoggy/GPPlugins-official-SpatialAnalysis/tree/2345ca6701b7758a6c2a7b39eeef309001caf3cd) |
| [网络分析 1.0.1](NetworkAnalysis/) | 18 个工具。把单行线、车速和障碍点交给路网，再比较距离、时间和服务范围。 | [源码基线](https://github.com/SpDDoggy/GPPlugins-official-NetworkAnalysis/tree/ec270cf45579348939accc79ae1940740e1127ed) |

[![青屿公园缓冲范围与另一份单行路网的往返路径](../assets/showcase/analysis.svg)](../docs/quickstart.md#空间分析与网络分析)

## 从算法到工具箱

| 环节 | 空间分析 | 网络分析 |
| --- | --- | --- |
| 工具、参数与清单 | [工具目录](SpatialAnalysis/make_catalog.py) · [清单](SpatialAnalysis/manifest.py) | [清单与目录](NetworkAnalysis/manifest.py) |
| 计算入口 | [任务分发](SpatialAnalysis/main.py) · [矢量参数](SpatialAnalysis/VECTOR.md) | [任务分发](NetworkAnalysis/main.py) · [建图](NetworkAnalysis/graph.py) |
| 回归用例 | [矢量](SpatialAnalysis/test_vector.py) · [栅格](SpatialAnalysis/test_raster.py) | [路径](NetworkAnalysis/test_graph.py) · [分析](NetworkAnalysis/test_analysis.py) |
| 扩展与练习 | [给工具箱加一个工具](../examples/spatial-extension/) | [示例街区](NetworkAnalysis/demo/) |

## 本地验证

从仓库根目录运行。建议使用独立的 Windows x64 Python 3.12 环境，两套测试使用各自清单中的固定依赖版本。

~~~powershell
python -m pip install -r plugins/SpatialAnalysis/requirements.txt -r plugins/NetworkAnalysis/requirements.txt
python -B plugins/SpatialAnalysis/test_compat.py
python -B plugins/SpatialAnalysis/test_vector.py
python -B plugins/SpatialAnalysis/test_raster.py
python -B plugins/NetworkAnalysis/test_compat.py
python -B plugins/NetworkAnalysis/test_graph.py
python -B plugins/NetworkAnalysis/test_analysis.py
~~~

网络示例会核对两次路线，A 到 B 约 1,036.09 米，B 到 A 约 769.62 米。安装时按[打包与授权指南](../sdk/distribution.md)检查来源、版本和权限。桌面启用与 MCP 授权分开管理。

[复现地图分析](../docs/quickstart.md#空间分析与网络分析) · [插件 SDK](../sdk/) · [许可范围](../NOTICE.md)
