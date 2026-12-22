using Dalamud.Interface;

namespace BossMod;

[ConfigKey("actions.tweaks")]
[ConfigDisplay(Name = "技能调整", Order = 4)]
public sealed class ActionTweaksConfig : ConfigNode
{
    [SectionStart("技能", icon: FontAwesomeIcon.Bolt)]
    // TODO: consider exposing max-delay to config; 0 would mean 'remove all delay', max-value would mean 'disable'
    [PropertyDisplay("移除瞬发技能因延迟引起的额外动画锁定延迟（请阅读提示！）", tooltip: "请不要与XivAlexander或NoClippy一起使用——如果检测到这些工具，它应会自动禁用，但请务必先检查！")]
    public bool RemoveAnimationLockDelay = false;

    [PropertyDisplay("最大动画锁模拟延迟（请阅读提示！）", tooltip: "移除动画锁延迟时模拟的最大延迟（毫秒），不能设为 0。20 毫秒允许在一个公共冷却内插入三个能力技，26 毫秒及以上可避免这种情况。原作者说明 FFLogs 接受的最低值为 20 毫秒。", depends: nameof(RemoveAnimationLockDelay))]
    [PropertySlider(20, 50, Speed = 0.1f)]
    public int AnimationLockDelayMax = 20;

    [PropertyDisplay("移除因帧率引起的额外冷却延迟", tooltip: "调整冷却和动画锁，使队列中的技能不受帧率影响，在可用时立即执行。")]
    public bool RemoveCooldownDelay = false;

    [PropertyDisplay("为手动按下的技能使用自定义队列", tooltip: "将手动按下的技能送入 BossMod 队列，避免与冷却规划或自动移动冲突，防止一次插入三个能力技或拖延公共冷却。\n智能选目标、手动突进保护、按镜头方向突进及各职业的开怪前保护均需开启此项。\nRotation Solver Reborn 使用的技能不经过此队列。")]
    public bool UseManualQueue2 = false;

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

    [PropertyDisplay("自动管理自动攻击", tooltip: "此设置可防止在倒计时期间提前开启自动攻击，并在开怪时、切换目标时以及使用任何未明确取消自动攻击的技能时自动开启自动攻击。")]
    public bool AutoAutos = false;

    [PropertyDisplay("使用技能时自动下坐骑")]
    public bool AutoDismount = true;

    [PropertyDisplay("当目标死亡时自动打断读条")]
    public bool CancelCastOnDeadTarget = false;

    [SectionStart("移动", icon: FontAwesomeIcon.Running)]
    [PropertyDisplay("咏唱时阻止移动", tooltip: "Rotation Solver Reborn 的自动循环运行时忽略此设置", tags: ["slidecast"])]
    public bool PreventMovingWhileCasting = false;

    [PropertyDisplay("按住此键可在读条时允许移动", tooltip: "即使已开启咏唱时阻止移动，按住此键仍可移动。", tags: ["slidecast"], depends: nameof(PreventMovingWhileCasting))]
    public ModifierKey MoveEscapeHatch = ModifierKey.None;

    [PropertyDisplay("热病保护阈值", tooltip: "即将出现热病类机制时阻止移动和 BossMod 执行的技能（包括自定义队列、冷却规划及自动移动）。设为 0 关闭，可根据网络延迟适当提高阈值。", format: "%.2f s")]
    [PropertySlider(0, 10, Speed = 0.01f)]
    public float PyreticThreshold = 1.0f;

    public bool SmartTargeting = false;

    [PropertyDisplay("方向偏差保护阈值", tooltip: "移动方向受干扰时，若实际方向与正常方向的夹角超过此阈值，则阻止移动。设为 180 度关闭。", format: "%.0f°")]
    [PropertySlider(0, 180)]
    public float MisdirectionThreshold = 180f;

    [PropertyDisplay("使用技能后恢复角色面向")]
    public bool RestoreRotation = false;

    [PropertyDisplay("尽量避免冲入 AOE", tooltip: "若指向目标的突进会使你进入危险区域，则阻止冷却规划或自动移动使用该技能。没有战斗模块的副本中可能无法正常生效。\n\n启用手动技能自定义队列后，也适用于手动突进。")]
    public bool DashSafety = true;

    [PropertyDisplay("将上一个选项应用于所有冲刺，而不仅仅是缩短距离的冲刺", tooltip: "包括后跳（例如武士的必杀剑·夜天）、瞬移（例如忍者的缩地）和固定距离的冲刺（例如龙骑士的回避跳跃）", depends: nameof(DashSafety))]
    public bool DashSafetyExtra = true;

    [SectionStart("目标选择", icon: FontAwesomeIcon.Crosshairs)]
    [PropertyDisplay("对鼠标悬停的目标使用技能")]
    public bool PreferMouseover = false;

    [PropertyDisplay("允许禁止选中目标", tooltip: "部分模块会禁止攻击特定目标，例如防止提前狂暴。阻止 BossMod 对这些目标使用技能（包括自定义队列），停止自动攻击并中断咏唱。自动移动期间，即使关闭此项，仍会停止自动攻击并中断咏唱。")]
    public bool PreventForbiddenTargets2 = false;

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
            const string aeAssistName = "AEAssist4";
            foreach (var p in Service.PluginInterface.InstalledPlugins)
            {
                if (p.IsLoaded && (p.Name.Equals(rsrName, StringComparison.OrdinalIgnoreCase)
                    || p.InternalName.Equals(rsrName, StringComparison.OrdinalIgnoreCase)
                    || p.Name.Equals(aeAssistName, StringComparison.OrdinalIgnoreCase)
                    || p.InternalName.Equals(aeAssistName, StringComparison.OrdinalIgnoreCase)))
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
}
