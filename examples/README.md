# 用示例开发

[青屿河湾教程](../docs/quickstart.md) · [插件开发](../sdk/plugin-guide.md) · [MCP 源码](../mcp/)

## 先打开一份数据

把 [Qingyu.geojson](Qingyu.geojson) 拖进 GeoPreviewer。文件内有 825 个虚构的用地图斑。[land-use.json](land-use.json) 把八个类别映射到八种颜色，可用作 `geopreviewer_apply_symbology` 的 `style` 参数。按 `"片区" = '青屿' AND "用地" = '公园'` 选择后，核对 6 个要素和 16.51 公顷的字段合计。

希望看多图层和栅格时，用 [atlas](atlas/) 生成 FileGDB 和 GeoTIFF。路径分析可用[街区路网、起点和终点](../plugins/NetworkAnalysis/demo/)。

## 选择一个起点

| 目标 | 示例 | 可以验证的结果 |
| --- | --- | --- |
| 做一个只读查询面板 | [qingyu.lookup](qingyu.lookup/) | [两个 JSON 文件](../docs/developers.md#图层速查面板)分别声明权限与控件，区分表格记录数和地图选区 |
| 统计当前选区 | [selection](selection/) | Python 脚本读取选择上下文 |
| 给 MCP 加工具 | [mcp](mcp/) | 注册面积换算工具，支持设置小数位 |
| 拆分计算与交互 | [python-worker](python-worker/) | 面板和 MCP 工具复用同一面积换算模块 |
| 给现有工具箱加一项 | [spatial-extension](spatial-extension/) | 为「空间分析」添加经纬度建点工具 |
| 开发原生面板 | [managed](managed/) | 通过 .NET 接口注册面板、命令和设置 |
| 支持新的文件格式 | [providers](providers/) | 打开 `sample.gpfixture`，读取 3 个点及其属性 |

[验证示例](../CONTRIBUTING.md) · [UI Kit](../sdk/ui-kit/) · [完整插件源码](../plugins/)
