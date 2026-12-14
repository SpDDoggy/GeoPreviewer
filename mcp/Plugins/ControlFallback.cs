using System.Text.RegularExpressions;
using static GeoPreviewer.Plugins.PluginPackage;

namespace GeoPreviewer.Plugins;

// A fallback changes only the renderer. The normal validation pass still owns
// all bindings, conditions, permissions, commands and their relationships.
internal static class ControlFallback
{
    internal static ControlSpec[] Resolve(ControlSpec[] children, ICollection<string> notes)
    {
        var count = 0;
        ControlSpec[] Walk(ControlSpec[] controls, int depth)
        {
            Require(depth <= 6 && (count += controls.Length) <= 256, "面板嵌套过深或控件过多");
            var result = new ControlSpec[controls.Length];
            for (var index = 0; index < controls.Length; index++)
            {
                var item = controls[index] ?? throw new InvalidDataException("面板包含空控件");
                var known = Types.Contains(item.Type);
                if (item.Fallback is { } fallback)
                {
                    Require(!string.IsNullOrEmpty(item.Type) && item.Type.Length <= 80 &&
                        Regex.IsMatch(item.Type, @"\A[a-zA-Z][a-zA-Z0-9_.-]*\z"), "控件类型无效");
                    Require(CanRender(item, fallback, known), $"控件 {item.Type} 无法安全回退为 {fallback}。请检查输入绑定、命令和参数。");
                    if (!known)
                    {
                        notes.Add($"当前版本不支持控件 {item.Type}，已改用 {fallback}。");
                        item = item with { Type = fallback, Fallback = null };
                    }
                }
                else Require(known, $"当前版本不支持控件 {item.Type}，插件未提供兼容控件。请升级 GeoPreviewer。");

                result[index] = item.Children is { } nested ? item with { Children = Walk(nested, depth + 1) } : item;
            }
            return result;
        }
        return Walk(children, 1);
    }

    private static bool CanRender(ControlSpec item, string fallback, bool known)
    {
        // A known widget may only name an alternative with the same data contract.
        if (known && item.Type != fallback && (item.Type, fallback) is not
            (("chart" or "treeView" or "dataGrid" or "progress", "value") or
             ("tabs", "group") or ("sqlEditor", "text"))) return false;

        if (item.Min != null || item.Max != null || item.Step != null ||
            (item.Command != null || item.Fetch != null || item.Variant != null) && fallback != "button" ||
            (item.Layer != null || item.Filter != null) && fallback != "fieldPicker" ||
            item.Geometry != null && fallback != "layerPicker" ||
            item.Options != null && fallback != "select" ||
            item.Children != null && fallback != "group" ||
            item.Text != null && fallback is not ("label" or "text" or "button")) return false;

        return fallback switch
        {
            "label" or "button" or "group" => item.Bind == null,
            "value" or "text" or "number" or "checkbox" or "select" or "layerPicker" or "fieldPicker"
                => !string.IsNullOrWhiteSpace(item.Bind),
            _ => false
        };
    }
}
