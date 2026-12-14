# AI 临时输入面板

使用 MCP 工具 `geopreviewer_agent_panel` 在当前桌面窗口创建非模态输入面板。面板只接受宿主提供的文本、数字、开关和单选下拉框。

## 创建

```json
{
  "action": "create",
  "options": {
    "id": "river-map",
    "title": "河流标注",
    "fields": [
      {"id":"field","label":"字段名","type":"text","value":"NAME"},
      {"id":"size","label":"字号","type":"number","value":12},
      {"id":"overlap","label":"避让","type":"checkbox","value":true},
      {"id":"position","label":"位置","type":"select","items":["居中","上方","下方"],"value":"上方"}
    ]
  }
}
```

每个面板有 1 至 24 个字段，字段 ID 唯一，ID 使用小写英文字母开头，允许小写字母、数字、短横线、下划线和点分段。单个标题或标签最多 128 字符。下拉框的 `items` 有 1 至 100 个非空字符串，初值须属于选项。不支持脚本、命令、文件选择和密码输入。

## 读取或关闭

```json
{"action":"read","options":{"id":"river-map"}}
```

| status | inputs |
|---|---|
| `editing` | 空。用户正在填表 |
| `submitted` | 用户单击「提交给 AI」后，按字段 ID 返回原生类型的值 |
| `closed` | 空。面板已关闭或不存在 |

提交后表单锁定，读取结果后再关闭。用户直接关闭面板会清空结果。每个宿主实例最多同时打开 8 个面板，重复使用同一 ID 前应先关闭上一面板。

```json
{"action":"close","options":{"id":"river-map"}}
```
