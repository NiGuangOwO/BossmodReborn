using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;

namespace BossMod.Autorotation;

public class TargetingRenderer : TrackRenderer
{
    public override void DrawLabel(StrategyContext context, StrategyConfig config)
    {
        ImGui.Text("目标选择");
        ImGui.SameLine();
        UIMisc.HelpMarker("这些设置仅影响循环模块选择技能的目标。无论选择哪个选项，本模块都不会更改您的游戏内目标（\"硬目标\"）。\n\n如需自动切换硬目标的模块，请使用 AI -> 自动目标选择。");
    }

    public override bool DrawValue(StrategyContext context, StrategyConfigTrack config, ref StrategyValueTrack value)
    {
        var ix = value.Option;
        var modified = false;
        var opt = (Targeting)ix;

        var forcepri = opt == Targeting.AutoPrimary;
        var trypri = forcepri || opt == Targeting.AutoTryPri;

        if (UIMisc.Radio("Use player's target", opt == Targeting.Manual))
        {
            value.Option = 0;
            modified = true;
        }
        if (UIMisc.Radio("Automatically pick best target", opt != Targeting.Manual))
        {
            if (opt != Targeting.Auto)
            {
                value.Option = 1;
                modified = true;
            }
        }
        using (ImRaii.Disabled(opt == Targeting.Manual))
        {
            ImGui.Indent();
            if (UIMisc.Checkbox("Make sure player's target is hit", ref trypri))
            {
                value.Option = trypri ? 3 : 1;
                modified = true;
            }
            using (ImRaii.Disabled(!trypri))
            {
                if (UIMisc.Checkbox("Do nothing if the player doesn't have a target", ref forcepri))
                {
                    value.Option = forcepri ? 2 : 3;
                    modified = true;
                }
            }
            ImGui.Unindent();
        }

        return modified;
    }
}

public class OffensiveStrategyRenderer : TrackRenderer
{
    private static readonly List<string> optionNames = ["自动", "禁用", "强制"];

    public override bool DrawValue(StrategyContext context, StrategyConfigTrack config, ref StrategyValueTrack value) => UICombo.Radio(typeof(OffensiveStrategy), ref value.Option, true, i => optionNames.BoundSafeAt(i, "")!);
}

public class DefaultOnRenderer : TrackRenderer
{
    public override bool DrawValue(StrategyContext context, StrategyConfigTrack config, ref StrategyValueTrack value)
    {
        var enabled = value.Option == 0;

        if (UIMisc.Checkbox("Enabled", ref enabled))
        {
            value.Option = enabled ? 0 : 1;
            return true;
        }

        return false;
    }
}

public class DefaultOffRenderer : TrackRenderer
{
    public override bool DrawValue(StrategyContext context, StrategyConfigTrack config, ref StrategyValueTrack value)
    {
        var enabled = value.Option == 1;

        if (UIMisc.Checkbox("Enabled", ref enabled))
        {
            value.Option = enabled ? 1 : 0;
            return true;
        }

        return false;
    }
}
