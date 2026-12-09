using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;

namespace BossMod;

[ConfigDisplay(Name = "技能调整", Order = 4)]
public sealed class ActionTweaksConfig : ConfigNode
{
    // TODO: consider exposing max-delay to config; 0 would mean 'remove all delay', max-value would mean 'disable'
    [PropertyDisplay("移除瞬发技能因延迟引起的额外动画锁定延迟（请阅读提示！）", tooltip: "请不要与XivAlexander或NoClippy一起使用——如果检测到这些工具，它应会自动禁用，但请务必先检查！")]
    public bool RemoveAnimationLockDelay = false;

    [PropertyDisplay("最大动画锁模拟延迟（请阅读提示！）", tooltip: "配置使用动画锁定移除时的最大模拟延迟（以毫秒为单位）——这是必需的，且不能减少到零。将此设置为20毫秒时，在使用自动循环时将启用三插。移除三插的最小设置为26毫秒。20毫秒的最小值已被FFLogs接受，不应对你的日志造成问题。")]
    [PropertySlider(20, 50, Speed = 0.1f)]
    public int AnimationLockDelayMax = 20;

    [PropertyDisplay("移除因帧率引起的额外冷却延迟", tooltip: "动态调整冷却和动画锁，以确保无论帧率限制如何，队列中的技能都能立即执行")]
    public bool RemoveCooldownDelay = false;

    [PropertyDisplay("咏唱时阻止移动", tooltip: "Rotation Solver Reborn 的自动循环运行时忽略此设置", tags: ["slidecast"])]
    public bool PreventMovingWhileCasting = false;

    public enum ModifierKey
    {
        [PropertyDisplay("无")]
        None,
        [PropertyDisplay("Control")]
        Ctrl,
        [PropertyDisplay("Alt")]
        Alt,
        [PropertyDisplay("Shift")]
        Shift,
        [PropertyDisplay("左右键同时按下")]
        M12
    }

    [PropertyDisplay("按住此键可在读条时允许移动", tooltip: "需要同时启用上面的设置", tags: ["slidecast"])]
    public ModifierKey MoveEscapeHatch = ModifierKey.None;

    [PropertyDisplay("当目标死亡时自动打断读条")]
    public bool CancelCastOnDeadTarget = false;

    [PropertyDisplay("在即将出现类似热病的机制时，防止移动和使用技能（设置为0以禁用，否则根据你的延迟增加阈值）。")]
    [PropertySlider(0, 10, Speed = 0.01f)]
    public float PyreticThreshold = 1.0f;

    [PropertyDisplay("自动精神失常：如果正常移动和精神失常之间的角度大于此阈值（设置为 180 度以禁用），则防止精神失常下的移动。")]
    [PropertySlider(0, 180)]
    public float MisdirectionThreshold = 180f;

    [PropertyDisplay("使用技能后恢复角色面向")]
    public bool RestoreRotation = false;

    [PropertyDisplay("对鼠标悬停的目标使用技能")]
    public bool PreferMouseover = false;

    public bool SmartTargeting = false;

    [PropertyDisplay("为手动按下的技能使用自定义队列", tooltip: "此设置可以更好地与自动循环结合，并防止在自动循环过程中按下治疗技能时出现三插或卡GCD的情况")]
    public bool UseManualQueue = false;

    [PropertyDisplay("尽量避免冲入 AOE", tooltip: "如果自动使用定向冲刺（例如战士的猛攻）会将你带入危险区域，则阻止其生效。在没有模块的副本中可能无法正常工作。\n\n如果你启用了“使用自定义队列执行手动操作”，则此选项也适用于手动按下的冲刺。")]
    public bool DashSafety = true;

    [PropertyDisplay("将上一个选项应用于所有冲刺，而不仅仅是缩短距离的冲刺", tooltip: "包括后跳（例如武士的必杀剑·夜天）、瞬移（例如忍者的缩地）和固定距离的冲刺（例如龙骑士的回避跳跃）")]
    public bool DashSafetyExtra = true;

    [PropertyDisplay("自动管理自动攻击", tooltip: "此设置可防止在倒计时期间提前开启自动攻击，并在开怪时、切换目标时以及使用任何未明确取消自动攻击的技能时自动开启自动攻击。")]
    public bool AutoAutos = false;

    [PropertyDisplay("使用技能时自动下坐骑")]
    public bool AutoDismount = true;

    [PropertyDisplay("允许禁止选中目标", tooltip: "某些模块需要防止攻击特定目标，例如为了不提前触发狂暴。开启 AI 时此设置会被忽略。")]
    public bool PreventForbiddenTargets = true;

    public enum GroundTargetingMode
    {
        [PropertyDisplay("通过额外点击手动选择位置（正常游戏行为）")]
        Manual,

        [PropertyDisplay("在当前鼠标位置施放")]
        AtCursor,

        [PropertyDisplay("在选定目标的位置施放")]
        AtTarget
    }
    [PropertyDisplay("地面目标技能的自动目标选择")]
    public GroundTargetingMode GTMode = GroundTargetingMode.Manual;

    public bool ActivateAnticheat = true;

    private static bool _rsrEnabled;
    private static long _rsrNextCheck;

    internal static bool IsRSREnabled()
    {
        var now = Environment.TickCount64;
        if (now < _rsrNextCheck)
        {
            return _rsrEnabled;
        }

        _rsrNextCheck = now + 1000;
        _rsrEnabled = false;
        try
        {
            const string rsrName = "Rotation Solver Reborn";
            foreach (var p in Service.PluginInterface.InstalledPlugins)
            {
                if ((p.Name.Equals(rsrName, StringComparison.OrdinalIgnoreCase) || p.InternalName.Equals(rsrName, StringComparison.OrdinalIgnoreCase)) && p.IsLoaded)
                {
                    _rsrEnabled = true;
                    break;
                }
            }
        }
        catch
        {

        }
        return _rsrEnabled;
    }

    public override void DrawCustom(UITree tree, WorldState ws)
    {
        ImGui.AlignTextToFramePadding();
        UIMisc.HelpMarker("若鼠标悬停目标或当前目标无法接受技能，则自动选择其他合适的目标，例如对 OT 使用退避");
        ImGui.SameLine();
        var rsrEnabled = IsRSREnabled();
        using var color = ImRaii.PushColor(ImGuiCol.Text, 0xFF0000FFu, rsrEnabled);
        if (ImGui.Checkbox("智能技能目标选择（请勿与RSR同时使用）", ref SmartTargeting))
        {
            Modified.Fire();
        }
    }
}
