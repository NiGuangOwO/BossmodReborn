using Dalamud.Interface;
using RebornMaterial;
using System.Text.Json;

namespace BossMod.RebornUI;

[ConfigDisplay(Name = "界面", Order = -2, Tags = ["theme", "accent", "scale", "size", "material", "animation", "motion"])]
public sealed class InterfaceConfig : ConfigNode, IM3Settings
{
    [SectionStart("主题", icon: FontAwesomeIcon.Palette)]
    [PropertyDisplay("翻译语言", tooltip: "仅影响接入翻译表的文本，国服固定中文保持不变。")]
    public UILanguage Language = UILanguage.ChineseSimplified;

    [PropertyDisplay("强调色", tooltip: "界面配色由此颜色生成。可选择预设颜色，也可点击最后一个色块自定义颜色。")]
    public Color AccentColor = Color.FromRGBA(0x5BA7B7FF);

    [PropertyDisplay("文字大小", tooltip: "在 Dalamud 字号基础上缩放文字。", format: "%.2fx", step: 0.05f)]
    [PropertySlider(0.75f, 2f)]
    public float TextScale = 1f;

    [PropertyDisplay("文字对比度", tooltip: "提高文字和说明相对于背景的亮度。0% 为默认效果。", format: "%.0f%", step: 0.05f, factor: 100f)]
    [PropertySlider(0f, 1f)]
    public float TextContrast = 0f;

    [PropertyDisplay("控件大小", tooltip: "缩放按钮、开关、输入框等控件。", format: "%.2fx", step: 0.05f)]
    [PropertySlider(0.75f, 2f)]
    public float ElementScale = 1f;

    [PropertyDisplay("间距", tooltip: "缩放控件周围及控件之间的间距，控件大小保持原样。", format: "%.2fx", step: 0.05f)]
    [PropertySlider(0.5f, 2f)]
    public float PaddingScale = 1f;

    [PropertyDisplay("动画时长", tooltip: "调整折叠窗口、展开卡片等动画的时长。设为 0% 可关闭动画。", format: "%.0f%", step: 0.05f, factor: 100f)]
    [PropertySlider(0f, 2f)]
    public float MotionScale = 1f;

    [PropertyDisplay("紧凑布局", tooltip: "缩小内边距和行高，在窗口中显示更多内容。")]
    public bool CompactSettings = false;

    [PropertyDisplay("显示行内说明", tooltip: "在设置项名称下方显示说明。关闭后，将鼠标悬停在设置项上可查看说明。")]
    public bool InlineDescriptions = true;

    [PropertyDisplay("侧边栏仅显示图标", tooltip: "缩窄侧边栏，仅显示图标。将鼠标悬停在图标上可查看名称。")]
    public bool IconSidebar = false;

    public readonly record struct WindowAppearance(float? Opacity, float? Blur);

    public Dictionary<string, WindowAppearance> WindowAppearances = [];

    public override void Deserialize(JsonElement json, JsonSerializerOptions options)
    {
        base.Deserialize(json, options);
        TextScale = ClampScale(TextScale, 0.75f, 2f);
        ElementScale = ClampScale(ElementScale, 0.75f, 2f);
        PaddingScale = ClampScale(PaddingScale, 0.5f, 2f);
        MotionScale = ClampScale(MotionScale, 0f, 2f);
        TextContrast = float.IsFinite(TextContrast) ? Math.Clamp(TextContrast, 0f, 1f) : 0f;
        AccentColor = Color.FromFloat4(AccentColor.ToFloat4() with { W = 1f });
    }

    internal void RestoreWindowAppearance(M3FoldWindow window)
        => RestoreWindowAppearance(UIWindow.WindowId(window.WindowName), window);

    internal void RestoreWindowAppearance(string key, M3FoldWindow window)
    {
        var saved = WindowAppearances.GetValueOrDefault(key);
        window.WindowOpacity = saved.Opacity is float opacity && float.IsFinite(opacity) && opacity < 0.995f
            ? Math.Clamp(opacity, 0.1f, 1f) : null;
        window.BackgroundBlur = saved.Blur is float blur && float.IsFinite(blur) && blur > 0.005f
            ? Math.Clamp(blur, 0f, 1f) : null;
    }

    internal bool SaveWindowAppearance(M3FoldWindow window, bool themeChanged = false, bool notify = true)
        => SaveWindowAppearance(UIWindow.WindowId(window.WindowName), window, themeChanged, notify);

    internal bool SaveWindowAppearance(string key, M3FoldWindow window, bool themeChanged = false, bool notify = true)
    {
        var next = new WindowAppearance(window.WindowOpacity, window.BackgroundBlur);
        if (WindowAppearances.GetValueOrDefault(key) != next)
        {
            var updated = new Dictionary<string, WindowAppearance>(WindowAppearances);
            if (next == default)
            {
                updated.Remove(key);
            }
            else
            {
                updated[key] = next;
            }

            WindowAppearances = updated;
            themeChanged = true;
        }

        if (themeChanged && notify)
        {
            Modified.Fire();
        }

        return themeChanged;
    }

    private static float ClampScale(float value, float min, float max)
        => float.IsFinite(value) ? Math.Clamp(value, min, max) : 1f;

    Vector4 IM3Settings.UiAccentColor
    {
        get => AccentColor.ToFloat4();
        set => AccentColor = Color.FromFloat4(value);
    }

    float IM3Settings.UiTextScale
    {
        get => TextScale;
        set => TextScale = value;
    }

    float IM3Settings.UiTextContrast
    {
        get => TextContrast;
        set => TextContrast = value;
    }

    float IM3Settings.UiElementScale
    {
        get => ElementScale;
        set => ElementScale = value;
    }

    float IM3Settings.UiPaddingScale
    {
        get => PaddingScale;
        set => PaddingScale = value;
    }

    float IM3Settings.UiMotionScale
    {
        get => MotionScale;
        set => MotionScale = value;
    }

    bool IM3Settings.UiIconSidebar
    {
        get => IconSidebar;
        set => IconSidebar = value;
    }

    bool IM3Settings.UiCompactLayout
    {
        get => CompactSettings;
        set => CompactSettings = value;
    }

    bool IM3Settings.UiInlineDescriptions
    {
        get => InlineDescriptions;
        set => InlineDescriptions = value;
    }

    bool IM3Settings.UiDescriptionTooltips => !InlineDescriptions;
}
