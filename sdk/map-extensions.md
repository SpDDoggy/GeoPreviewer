# 托管地图扩展

托管插件在 `Activate(IPluginContext context)` 中用 `context is IMapExtensions map` 检查宿主支持情况。所有成员在 Avalonia UI 线程调用。注册可以从激活时开始，主地图挂接前 `CurrentFrame` 为空。插件卸载自动清理注册，交互工具停用或临时图层移除时也可以立即调用返回对象的 `Dispose()`。

每项需要 `managed.run`、`viewport.get` 和下列对应权限。自定义渲染、标注还需要 `geometry.read`、`layers.read`、`selection.read`。

| 权限 | 接口 | 用法 |
| --- | --- | --- |
| `map.draw` | `RegisterDrawingLayer` | 在主地图上方绘制 Avalonia 内容 |
| `map.customBasemap` | `RegisterBasemap` | 在内置底图上方、业务图层下方绘制自定义背景 |
| `map.renderer` | `RegisterRenderer` | 为未选中、未栅格化的矢量要素返回符号。返回 null 沿用已有符号，后注册的非空符号优先 |
| `map.tool` | `RegisterTool` | 监听鼠标按下、移动、释放和滚轮事件。后注册优先，返回 true 消费事件；按下时消费可接收后续拖动和释放 |
| `map.temporary` | `AddTemporaryLayer` | 在当前坐标系匹配时绘制临时矢量，不写入数据源、图层目录或选择集 |
| `map.animate` | `AnimateToAsync` | 按地图坐标范围居中缩放，时长 0 至 30 秒，可取消。新的导航会中断旧动画 |
| `map.canvas` | `CreateCanvas` | 创建独立画布，传入自己的 GeometryPreview，使用 View 放入面板，SetScene 更换场景，Fit 回到全幅 |
| `map.labels` | `RegisterLabels` | 根据当前帧可用的预览要素计算文本和锚点，按返回顺序避让。每个引擎最多 10000 个，字号 4 至 120 |

`MapFrame.Extent` 和 `MapPointer.Coordinate` 使用当前地图坐标系。屏幕参数为 Avalonia 逻辑单位，以画布左上角为原点。使用 `Project` 和 `Unproject` 转换。鼠标事件 `Phase` 为 `pressed`、`moved`、`released` 或 `wheel`。绘制回调中只使用当前 DrawingContext。耗时操作在后台准备，完成后在 UI 线程调用 `InvalidateMap()` 请求重绘。视图可能使用预渲染栅格，此时预览要素列表不代表完整源数据。

以下示例需要 `map.draw` 和 `map.tool`。把注册句柄保存在插件字段中，可随面板开关释放、重新注册。

```csharp
if (context is IMapExtensions map)
{
    GeometryCoordinate? coordinate = null;
    map.RegisterTool(e =>
    {
        if (e.Phase != "pressed" || !e.Buttons.IsLeftButtonPressed) return false;
        coordinate = e.Coordinate;
        map.InvalidateMap();
        return true;
    });
    map.RegisterDrawingLayer((drawing, frame) =>
    {
        if (coordinate is { } p)
            drawing.DrawEllipse(null, new Pen(Brushes.Cyan, 2), frame.Project(p), 6, 6);
    });
}
```

临时图层使用与 `CurrentFrame.Crs` 一致的坐标系字符串，坐标由插件提供。绘制层、临时图层与标注随当前视图一起渲染。需要可复用的独立视图时，为每个 `IMapCanvas` 提供有范围的场景。
