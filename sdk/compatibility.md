# 插件兼容性

GeoPreviewer 5 的插件 API 独立于应用构建号。先用 `GeoPreviewer.Mcp.exe --plugin capabilities` 查询宿主能力，再用 `--plugin validate <插件路径>` 检查实际生效的面板和能力。

## 一个包覆盖旧版和新版

需要支持尚未实现能力协商的旧宿主时，plugin.json 和 panel.json 只写最低支持版本已认识的字段。保留 `"apiVersion":"1"`，选用通用图标 Extensions，确保仅用图层输入就能完成计算。旧版严格校验字段，直接添加 minApiVersion、requires、optional、presentation、fallback 或 pick 都可能导致拒载。

使用 Python Worker 的工具箱可将以下内容保存到插件根目录 toolbox.ui.json，并把文件名加入 worker.files。旧宿主按普通资源校验，新宿主读取增强配置。文件上限 1 MiB，内容计入包摘要。修改后需要重新打包并授权。

```json
{
  "optional": ["panel.icons", "map.pick", "toolbox.optional-layers"],
  "panels": {
    "network": {
      "icon": "NetworkAnalysis",
      "pick": ["origins", "destinations", "barriers"],
      "optionalLayers": [
        {"key":"barriers", "label":"障碍点", "tools":["route"]}
      ]
    }
  }
}
```

panels 的键对应面板 ID，tools 填写实际工具 ID。pick 仅作用于匹配的图层参数。optionalLayers 只能补充 MCP 已声明且基础表单未占用的可选对象，其 path 必须为字符串。必填输入应始终保留在基础面板。旧版可能自动选择可选图层，因此基础面板应省略可能改变计算结果的可选障碍点。

## 支持协商的宿主

以下片段适用于已支持协商的宿主。

```json
{
  "apiVersion":"1",
  "minApiVersion":"1.0",
  "requires":["toolbox.v1"],
  "optional":["map.pick"]
}
```

- 当前 API 为 1.1。最低版本默认为 1.0。主版本不符、最低版本过高、缺少必需能力时拒绝加载。必需和可选能力不能重叠。
- validate 返回的 compatibility 中，enabled 为已满足的声明，unavailable 为缺失的可选能力，notes 记录降级，panels 列出生效图标和拾点字段。声明能力不授予权限。
- 未知面板图标回退到基础图标或 Extensions。展示提示放在 presentation 对象中。其他未知字段仍按错误处理。未来新增展示提示应放在该对象内。
- 新控件可以声明显式回退，如 `{"type":"futureText","fallback":"text","bind":"query"}`。回退后继续验证绑定、条件、动作和权限。没有等价控件时声明必需能力。未知权限、协议、命令和输入类型不可降级。

## 发布验证

用同一份 gpplugin 在最低支持宿主与当前宿主分别验证、安装、授权、启用。核对摘要、工具目录、输入和相同样例的结果，再检查增强面板。只在新版上验证无法证明旧版兼容。网络分析 1.0.1 与空间分析 1.1.1 的旧版验证起点为 20261213000539。
