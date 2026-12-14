# 工作空间事件与插件管理

## 调用方式

MCP 通过 `tools/list` 发现下表中的工具。插件在 `permissions` 中声明对应命令，C# 面板调用 InvokeAsync，声明式面板使用同名按钮，Python 脚本可通过按钮 fetch 读取只读命令结果。每次传入 `action`，操作参数放在 `options` 对象中。声明式文本输入接受 JSON 字符串。操作组的授权覆盖组内全部操作。

| MCP | SDK 命令 | action |
|---|---|---|
| geopreviewer_layer_manage | layer.manage | list、group、sort、rename、copy、remove、batch |
| geopreviewer_workspace_manage | workspace.manage | snapshot、save、restore、bookmark、list、goto、remove |
| geopreviewer_label_manage | label.manage | get、set、clear |
| geopreviewer_attribute_table | table.analyze | sort、filter、statistics、unique、calculate |
| geopreviewer_data_edit | data.edit | begin、insert、update、delete、calculate、undo、rollback、commit、status |
| geopreviewer_data_convert | data.convert | convert |
| geopreviewer_data_quality | data.quality | topology、duplicates、geometry、nulls |
| geopreviewer_map_interaction | map.interaction | pick、select_point、select_box、select_polygon、measure |
| geopreviewer_map_crs | map.crs | identify、transform、set |
| geopreviewer_map_cartography | map.cartography | north、scale、legend、grid、export_batch |
| geopreviewer_workspace_events | events.read | snapshot、poll、wait |
| geopreviewer_plugin_manage | plugin.manage | search、inspect、install、enable、disable、update、dependencies |

[图层、工作空间和标注](scene-ops.md) · [属性、编辑、格式转换与数据质量](data-ops.md) · [地图交互、坐标系统和制图](map-ops.md)

除 events.read、plugin.manage 外，各组需 layers.read。图层定位使用 `layer: {"path":"D:\\GIS\\demo.gdb","tableId":3}`。直接读取外部数据文件、读写场景文件或输出数据、地图需 data.files。清单仍用 API 1，分发前核对宿主 capabilities 的 commands 和 readCommands。旧包的授权保持原样。

## 按窗口读取事件

每个窗口独立保存最近 256 条事件。从首次订阅或调用操作组开始记录。先 snapshot 获取当前 cursor，再传入 options.after 读取更晚的事件。连续读取时使用每次返回的新 cursor。若 truncated 为 true，请重新获取工作空间状态。更换窗口后从 snapshot 开始。

| kind | 记录内容 |
|---|---|
| layer | 加载数据源、可见图层、符号、标注和底图变化 |
| selection | 主画布选择变化 |
| data | 属性编辑保存、事务操作及数据转换 |
| window | 标题、客户区尺寸、活动状态、窗口状态和关闭 |

```json
{"action":"snapshot"}
```

```json
{"action":"poll","options":{"after":0}}
```

```json
{"action":"wait","options":{"after":0,"kind":"selection","wait_ms":5000}}
```

wait 在有匹配事件时立即返回，默认等待 10 秒，允许 1 至 30000 毫秒。超时返回空 events。MCP 同一连接按顺序处理命令，等待期间用户可操作地图。记录只含 cursor、kind、reason、utc。视口的主动回调见[宿主操作](actions.md)。

## 查找与管理插件

独立 MCP 的 scope 为 session，使用单独的测试目录，授权记录仅在此目录生效，不自动加载代码。需要管理电脑上的扩展时，连接已启用 MCP 的桌面窗口，确认 scope 为 installation。实际安装、启用、禁用和更新需用户在桌面确认。重启后加载变更。插件授权与允许 MCP 调用插件工具分别选择。

1. 传 `{"action":"search","options":{"query":"分析"}}` 按名称、ID、作者搜索。plugins 包含本地插件。可传 directory 绝对路径检索目录下的 gpplugin 包。连接桌面时 available 还包含扩展超市缓存和离线索引中匹配的条目。索引只用于发现，请先下载并核对包来源。
2. 传 `{"action":"inspect","options":{"path":"D:\\Plugins\\demo.gpplugin"}}` 读取包摘要、运行时、权限和依赖。查看已安装版本时改传 id。digest 使用 inspect 返回的包内容摘要。
3. 安装传 `action=install`、options.path 和 options.digest。更新传 `action=update`，另传 options.previous_digest，值取自已安装版本。更新后重新核对授权。
4. 传 `{"action":"dependencies","options":{"id":"demo"}}` 读取 dependencies、missing、dependents。先安装并启用缺少的前置插件，再启用目标插件。禁用前先禁用依赖它的插件。循环依赖无法启用。
5. 启用或禁用分别传 enable 或 disable，options 传 id 和 digest。隔离测试时，执行型包仅在核对后按需传 trust_python、trust_managed、trust_worker。真实窗口以用户的授权选择为准。
