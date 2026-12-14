# 插件设置 · API 1

每个插件在“设置 → 扩展功能”占一行。使用 `contributes.setting` 添加行内开关，使用 `contributes.settings` 添加独立设置页。两者可同时使用。设置由宿主渲染，打开页面不会运行插件代码。

以下字段放在 plugin.json 的 contributes 中，与 panels 同级。

```json
{
  "setting": { "label": "仅选中要素", "default": false },
  "settings": [
    { "type": "text", "label": "报告名称", "bind": "title", "default": "面积统计" },
    { "type": "number", "label": "小数位数", "bind": "digits", "default": 2, "min": 0, "max": 6 },
    { "type": "select", "label": "面积单位", "bind": "unit", "default": "平方米", "options": ["平方米", "公顷"] },
    { "type": "checkbox", "label": "导出汇总行", "bind": "summary", "default": true }
  ]
}
```

## 字段

每个设置页支持 1 至 32 个字段。每项均需提供 type、label、bind 和 default。label 不能全为空白，最多 60 个字符。bind 在同一插件内唯一，格式为 `^[a-z][a-z0-9_]{0,39}$`，保留名称 value。

| type | 默认值 | 选项 |
|---|---|---|
| text | 字符串，最多 1024 个字符 | — |
| number | 十进制数 | 可分别指定 min 和 max，包含边界 |
| select | options 中的字符串 | options 为 1 至 64 个互异的非空字符串，每项最多 128 个字符 |
| checkbox | 布尔值 | — |

## 读取

- 声明式面板可用 `{"type":"value","label":"面积单位","bind":"setting.unit"}`。
- Python 面板命令从 `request["context"]["setting.unit"]` 读取。
- 托管插件从 `context.Snapshot.GetProperty("setting.unit").GetString()` 读取。
- 原有行内开关使用 `setting.value`。数值和开关保留 JSON 数字和布尔类型。

## 保存

仅已授权并启用的插件可进入设置页。返回扩展列表时保留草稿。“默认”恢复当前插件设置页的字段。“取消”放弃草稿。“保存”写入当前用户配置，重启后生效。配置按插件 ID 和 bind 隔离，未指定或与新版本字段不兼容的值使用当前默认值。设置以明文保存，勿用于密钥或密码。分发包不包含用户配置。
