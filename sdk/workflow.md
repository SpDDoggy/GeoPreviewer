# 跨插件工作流

在可发现已授权插件工具的常规 MCP 会话中调用 `geopreviewer_workflow`。通过 `tools/list` 读取当前可用的 `gp_*` 工具和参数结构。附加桌面窗口模式及隔离开发模式下没有插件执行器，不能运行此工具。

## 创建和复用

以 SDK 中的 Python Worker 面积换算示例为例。安装插件并授权它的 MCP 工具后，提交以下参数保存工作流。

```json
{
  "action":"save",
  "id":"land.area",
  "workflow":{
    "version":1,
    "steps":[{
      "id":"area",
      "tool":"gp_example_pyworker_hectares",
      "arguments":{"square_meters":{"$input":"size"}}
    }]
  }
}
```

用另一组输入重复运行，无需重建步骤。

```json
{"action":"run","id":"land.area","inputs":{"size":12500}}
```

成功时返回 `status: "succeeded"`、完成的步骤 ID 及最后一步的 `result`。此例得到 1.25 公顷。运行时也可以直接传 `workflow` 代替 `id`。

| action | 参数与结果 |
| --- | --- |
| validate | 传 id 或 workflow。检查工具授权、参数名、常量类型及依赖顺序，返回运行时所需输入名 |
| save | 传 id 和 workflow。默认拒绝同名覆盖，确认需要替换时传 overwrite 为 true |
| list | 返回已保存的工作流 ID |
| get | 传 id 读取工作流 |
| run | 传 id 或 workflow，可传 inputs、keep_jobs 和 timeout_ms |
| export | 传 id，返回可分享的 workflow JSON |
| import | 传新的 id 和收到的 workflow，校验后保存，不执行且不覆盖 |

## 传递步骤结果

每个步骤都有独立的工具名，工具可来自不同插件。调用顺序与 steps 数组一致，引用只允许指向之前的步骤。参数绑定写在 arguments 的直接子项。

| 写法 | 含义 |
| --- | --- |
| `{"$input":"size"}` | 从本次调用的 inputs 读取 size |
| `{"$from":"area","path":"hectares"}` | 从 area 步骤的输出读取 hectares。多层对象用点分隔，省略 path 传整个输出 |
| `{"$job":"features"}` | 向 result 类型的参数传入上游 Worker 的会话结果 ID |
| 普通 JSON 值 | 原样传给工具 |

例如有一个已授权的报表插件，工具名为 `gp_report_summary`，参数 `area_ha` 接收公顷数。把下列对象追加到上面的 steps 后，即可将面积换算结果交给报表工具。工具名与参数应以本机的 tools/list 为准。

```json
{"id":"report","tool":"gp_report_summary","arguments":{"area_ha":{"$from":"area","path":"hectares"}}}
```

## 运行和分享

- 允许 1 至 32 步，每次请求最多 256 KiB。默认超时 120 秒，可设置 1 至 600000 毫秒。
- 开始前检查所需工具。每一步都会校验实际参数、插件状态和授权。步骤失败后停止，已执行步骤产生的文件等外部效果会保留。
- 默认在工作流结束后释放 Worker 任务。需要读取任务输出目录、保留大结果或继续传给其他工具时，在 run 中传 `keep_jobs:true`。成功后使用返回的 `job_ids` 配合 `geopreviewer_plugin_job` 读取结果，使用完毕后调用 release。任务 ID 仅在本次会话内有效。
- 工作流保存在当前用户配置目录的 workflows 子目录中。分享时只复制 export 返回的 workflow 对象。建议用 `$input` 传入本地路径及私有数据，分享前核对常量。接收方需要独立安装、启用和授权相应插件。
