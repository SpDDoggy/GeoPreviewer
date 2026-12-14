# 布局制图

工具名统一加 `geopreviewer_` 前缀。默认会话在隔离工作区内运行，保存的布局位于该工作区。需要操作已打开的窗口时，先确认该窗口已授权接入，再使用对应进程的 MCP 连接。

1. 打开数据源、显示图层、设置符号并缩放到目标范围。用 get_layout 查看布局记录和当前元素。
2. 调用 create_layout 创建图纸，或用 open_layout 和记录 id 打开已有布局。切换前先保存本次修改，遇到用户未保存的编辑时交由用户决定。
3. 用 apply_layout_template 选择 classic 底部图例或 sidebar 侧栏图例。隐藏或锁定的元素保持不动。没有可见图例时采用底部排版。
   用 insert_layout_element 插入元素，返回 inserted_id 和 layout。kind 可选 text、picture、marker、neatline、source、crs、date、ratio。文字内容用 text 传入。图片使用 image_base64 传入 PNG 或 JPEG 的 Base64，原图上限 4 MiB、单边不超过 8192 像素、总像素不超过 8388608。含图片的布局建议使用支持图片的版本打开。来源、坐标系和日期按插入时的值生成可编辑文字。ratio 使用当前比例尺。
4. 根据返回的 elements 调用 patch_layout。以纸张左上角为原点，向右、向下为正，单位毫米。一次修改 1 至 64 个不同元素。标题和文字支持 4 至 288 磅字号及 #RRGGBB 颜色。地图支持 fit 完整显示和 fill 等比裁切。图例图层名称须与 legend_labels 顺序和数量一致，分级标签由符号规则 label 决定，可通过 rendered_legend 核对，空标题隐藏图例标题。
5. 调用 preview_layout 检查整页 PNG，特别注意图例标签和地图范围。restore_layout 撤销一步，传入 redo 为 true 重做。save_layout 保存。export_layout 输出到新文件，目录须已存在。可循环修改、预览并导出多个版本。

| 工具 | 参数示例 |
|---|---|
| create_layout | {"name":"区县分布","size":"A4","orientation":"landscape","include_basemap":false} |
| apply_layout_template | {"template":"sidebar"} |
| insert_layout_element | {"kind":"text","text":"制图单位"} |
| insert_layout_element | {"kind":"neatline"} |
| patch_layout | {"elements":[{"id":"title","text":"区县分布图","font_size":21,"text_color":"#173652"},{"id":"map","map_fit":"fit"},{"id":"legend","legend_title":"行政区"}]} |
| preview_layout | {} |
| save_layout | {} |
| export_layout | {"output_path":"D:/Maps/districts.png","dpi":300} |

默认沿用当前底图。在线瓦片未加载完整时可用 include_basemap 为 false 生成纯专题图。支持 A4、A3，默认 A4 纵向 portrait。预览 96 DPI，导出支持 96、150、300、600 DPI，默认 300。PNG、TIFF 支持 transparent，JPEG、BMP 使用不透明背景。地图细节取决于当前快照与已加载的高清缓存。预览和导出需要可见、已就绪的地图框。
