namespace GeoPreviewer.Contracts.Rendering;

public enum RasterRenderMode { Auto, Grayscale, Pseudocolor, Rgb }
public enum RasterStretchMode { AutoMinMax, None, Manual, PercentClip, HistogramEqualization }
public enum RasterColorRamp { Viridis, Terrain, BlueRed }

/// <summary>Immutable source-value display mapping; band indices are one-based.</summary>
public sealed record RasterSymbolSpec
{
    public RasterRenderMode Mode { get; init; } = RasterRenderMode.Auto;
    public int Band { get; init; } = 1;
    public int RedBand { get; init; } = 1;
    public int GreenBand { get; init; } = 2;
    public int BlueBand { get; init; } = 3;
    public RasterStretchMode Stretch { get; init; } = RasterStretchMode.AutoMinMax;
    public double Min { get; init; } = 0;
    public double Max { get; init; } = 255;
    public double Gamma { get; init; } = 1;
    public double Opacity { get; init; } = 1;
    public RasterColorRamp ColorRamp { get; init; } = RasterColorRamp.Viridis;
    public bool Reverse { get; init; }
    public double ClipPercent { get; init; } = 2;
    public int ClassCount { get; init; }
    public double Relief { get; init; }

    public void Validate(int? bandCount = null)
    {
        if (!Enum.IsDefined(Mode) || !Enum.IsDefined(Stretch) || !Enum.IsDefined(ColorRamp))
            throw new ArgumentException("栅格符号模式无效。");
        if (!double.IsFinite(Gamma) || Gamma <= 0 || !double.IsFinite(Opacity) || Opacity < 0 || Opacity > 1)
            throw new ArgumentException("Gamma 或不透明度无效。");
        if (Stretch == RasterStretchMode.Manual && (!double.IsFinite(Min) || !double.IsFinite(Max) || Min >= Max))
            throw new ArgumentException("拉伸范围无效。");
        if (!double.IsFinite(ClipPercent) || ClipPercent is < 0 or >= 50 ||
            !double.IsFinite(Relief) || Relief is < 0 or > 1 ||
            ClassCount != 0 && (ClassCount is < 2 or > 32 || Mode != RasterRenderMode.Pseudocolor) ||
            Relief != 0 && Mode is not (RasterRenderMode.Grayscale or RasterRenderMode.Pseudocolor) ||
            Mode == RasterRenderMode.Auto && Stretch is RasterStretchMode.PercentClip or RasterStretchMode.HistogramEqualization)
            throw new ArgumentException("栅格分级、阴影或截断范围无效。");
        var bands = Mode == RasterRenderMode.Rgb ? new[] { RedBand, GreenBand, BlueBand } : Mode == RasterRenderMode.Auto ? Array.Empty<int>() : new[] { Band };
        if (bands.Any(x => x < 1 || bandCount.HasValue && x > bandCount.Value))
            throw new ArgumentException("栅格波段超出范围。");
    }
}
