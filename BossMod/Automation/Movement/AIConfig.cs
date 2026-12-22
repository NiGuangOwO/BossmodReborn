using Dalamud.Interface;
using System.Text.Json;

namespace BossMod.AI;

public enum AIMovementMode
{
    [PropertyDisplay("完整移动")]
    Full,
    [PropertyDisplay("仅身位")]
    PositionalOnly
}

readonly record struct TargetDistanceRange(float Minimum, float Maximum)
{
    public const float Limit = 30f;
    public static readonly TargetDistanceRange MeleeDefault = new(0f, 2.5f);
    public static readonly TargetDistanceRange RangedDefault = new(0f, 15f);

    public static TargetDistanceRange DefaultFor(Role role) => role is Role.Healer or Role.Ranged ? RangedDefault : MeleeDefault;

    public TargetDistanceRange Normalize(TargetDistanceRange fallback)
    {
        var maximum = float.IsFinite(Maximum) ? Math.Clamp(Maximum, 0f, Limit) : fallback.Maximum;
        var minimum = float.IsFinite(Minimum) ? Math.Clamp(Minimum, 0f, maximum) : Math.Min(fallback.Minimum, maximum);
        return new(minimum, maximum);
    }
}

readonly record struct RoleDistanceThresholds(TargetDistanceRange Tank, TargetDistanceRange Healer, TargetDistanceRange Melee, TargetDistanceRange Ranged);

[ConfigKey("ai")]
[ConfigDisplay(Name = "自动移动", Order = 7)]
sealed class AIConfig : ConfigNode
{
    [SectionStart("界面", icon: FontAwesomeIcon.Desktop)]
    [PropertyDisplay("显示自动移动窗口", tooltip: "在小窗口内开关自动移动并调整常用设置。也可使用 /bmrai ui。")]
    public bool DrawUI = false;

    [PropertyDisplay("在服务器信息栏中显示状态", tooltip: "显示自动移动状态，点击可切换开关。")]
    public bool ShowDTR = false;

    [PropertyDisplay("在聊天栏显示 /bmrai 命令反馈")]
    public bool EchoToChat = true;

    [SectionStart("自动移动", icon: FontAwesomeIcon.Robot)]
    [PropertyDisplay("跟随对象", tooltip: "启用自动移动后，AI 会跟随并协助这名队员。通常选自己。", renderer: typeof(AIFollowSlotRenderer))]
    public int FollowSlot = 0;

    [PropertyDisplay("移动模式", tooltip: "完整移动：躲避机制、跟随所选队员或当前目标，并移动到所需身位。\n仅身位：处于近战范围内时，只绕到当前目标侧面或背面。不会躲避机制、跟随队员或主动接近目标。处于危险区域时不会移动。")]
    [PropertyRadio]
    public AIMovementMode MovementMode = AIMovementMode.Full;

    public AIMovementMode? MovementModeOverride { get; set; }

    public AIMovementMode EffectiveMovementMode => MovementModeOverride ?? MovementMode;

    [PropertyDisplay("暂停移动", tooltip: "暂停一切自动移动。目标选择和预设仍然生效。其他插件也可暂时开启此选项。")]
    public bool ForbidMovement = false;

    [PropertyDisplay("骑乘时待机", tooltip: "骑乘期间，AI 不移动，也不选择目标。")]
    public bool ForbidAIMovementMounted = false;

    [SectionStart("跟随", icon: FontAwesomeIcon.Users)]
    [PropertyDisplay("战斗中跟随", tooltip: "跟随对象进入战斗后继续跟随。跟随当前目标也需要启用此选项。")]
    public bool FollowDuringCombat = true;

    [PropertyDisplay("Boss 战中跟随", tooltip: "Boss 模块运行期间继续跟随。关闭此项时，站位由 Boss 模块决定。", depends: nameof(FollowDuringCombat))]
    public bool FollowDuringActiveBossModule = true;

    [PropertyDisplay("脱战时跟随")]
    public bool FollowOutOfCombat = false;

    [PropertyDisplay("跟随距离", tooltip: "与跟随对象保持的距离。", format: "%.1f y", step: 0.1f)]
    [PropertySlider(0f, 30f, Speed = 0.1f)]
    public float MaxDistanceToSlot = 1f;

    [PropertyDisplay("将跟随对象设为焦点目标")]
    public bool FocusTargetMaster = false;

    [PropertyDisplay("跟随当前目标", tooltip: "存在当前目标时，跟随该目标。上方的跟随开关仍决定何时跟随。")]
    public bool FollowTarget = true;

    [PropertyDisplay("各职能跟随距离", tooltip: "按职能设置与目标碰撞圈边缘的最小和最大距离。最小距离设为 0 表示不限制。", depends: nameof(FollowTarget), tags: ["Tank", "Healer", "Melee DPS", "Ranged DPS"], renderer: typeof(AIDistanceThresholdsRenderer))]
    public RoleDistanceThresholds DistanceThresholds = new(TargetDistanceRange.MeleeDefault, TargetDistanceRange.RangedDefault, TargetDistanceRange.MeleeDefault, TargetDistanceRange.RangedDefault);

    [SectionStart("身位", icon: FontAwesomeIcon.Crosshairs)]
    [PropertyDisplay("身位", tooltip: "仅身位模式下生效。完整移动模式跟随当前目标时，若预设未指定身位或距离，也使用此设置。目标攻击你时忽略侧面和背面要求，除非目标正在咏唱。")]
    [PropertyCombo(["任意", "侧面", "背面", "正面"])]
    [PropertyRadio]
    public Positional DesiredPositional = Positional.Any;

    [PropertyDisplay("使用 Rotation Solver Reborn / AEAssist4 请求的身位", tooltip: "Rotation Solver Reborn 或 AEAssist4 请求身位时，优先使用其请求。")]
    public bool FollowRSRDesiredPositional = true;

    [SectionStart("高级", icon: FontAwesomeIcon.Cogs)]
    [PropertyDisplay("移动反应延迟", tooltip: "找到新安全点后，等待多久才开始移动。请设为较低数值，延迟过高可能来不及到达安全位置。机制较快时可再降低。", format: "%.2f s", step: 0.05f)]
    [PropertySlider(0f, 2f, Speed = 0.01f)]
    public double MoveDelay = default;

    [PropertyDisplay("与危险区域的额外距离", tooltip: "优先选择至少离危险区域这么远的位置。上限为 3 码，以便寻路仍能找到可用位置。", format: "%.1f y", step: 0.1f)]
    [PropertySlider(0f, 3f, Speed = 0.1f)]
    public float PreferredDistance = 0f;

    [PropertyDisplay("使用障碍物地图", tooltip: "寻路时使用地图识别墙壁和断崖。仅在移动卡住时关闭，例如在部分深层迷宫中。")]
    public bool UseObstacleMaps = true;

#if DEBUG
    [PropertyDisplay("使用 NavReborn 动态避障", tooltip: "在没有模块或障碍地图覆盖的区域，利用 NavReborn 提供的可通行地形绕开墙壁和悬崖。需要加载 NavReborn。", depends: nameof(UseObstacleMaps))]
    public bool UseNavReborn = true;
#else
    public bool UseNavReborn => false;
#endif

    [PropertyDisplay("将按键广播到其他游戏窗口", tooltip: "适用于多开，部分电脑可能出现卡顿。仅在需要时启用。")]
    public bool BroadcastToSlaves = false;

    [SectionStart("预设", icon: FontAwesomeIcon.Bolt)]
    [PropertyDisplay("使用技能", tooltip: "允许自动移动选择目标并使用疾跑等技能。关闭后仍会自动移动，但需手动选择目标和使用技能。")]
    public bool AllowActions = false;

    [PropertyDisplay("手动选择目标", tooltip: "始终使用你手动选择的目标，不自动选择目标。")]
    public bool ManualTarget2 = true;

    [PropertyDisplay("脱战后自动待机", tooltip: "跟随对象脱战并静止一段时间后停止自动选择目标，重新移动后恢复。")]
    public bool AutoAFK = false;

    [PropertyDisplay("待机前等待时间", tooltip: "脱战且静止多少秒后进入待机。", depends: nameof(AutoAFK), format: "%.0f s", step: 1f)]
    [PropertySlider(0f, 300f)]
    public float AFKModeTimer = 10f;

    public string? PresetName;

    public TargetDistanceRange TargetDistanceFor(Role role) => (role switch
    {
        Role.Tank => DistanceThresholds.Tank,
        Role.Healer => DistanceThresholds.Healer,
        Role.Ranged => DistanceThresholds.Ranged,
        _ => DistanceThresholds.Melee
    }).Normalize(TargetDistanceRange.DefaultFor(role));

    public void SetTargetDistance(Role role, TargetDistanceRange range) => DistanceThresholds = role switch
    {
        Role.Tank => DistanceThresholds with { Tank = range },
        Role.Healer => DistanceThresholds with { Healer = range },
        Role.Ranged => DistanceThresholds with { Ranged = range },
        _ => DistanceThresholds with { Melee = range }
    };

    public override void Deserialize(JsonElement j, JsonSerializerOptions ser)
    {
        if (!j.TryGetProperty(nameof(DistanceThresholds), out _))
        {
            var legacy = TargetDistanceRange.MeleeDefault;
            // The CN build stored the ranged maximum in MinDistance; zero inherited the melee maximum.
            if (j.TryGetProperty("MaxDistanceToTarget", out var max) || j.TryGetProperty("MinDistance", out _))
            {
                var maximum = max.ValueKind == JsonValueKind.Number && max.TryGetSingle(out var high) ? high : legacy.Maximum;
                var melee = new TargetDistanceRange(0f, maximum).Normalize(legacy);
                var ranged = j.TryGetProperty("MinDistance", out var min) && min.ValueKind == JsonValueKind.Number && min.TryGetSingle(out var low) && low > 0f
                    ? new TargetDistanceRange(0f, low).Normalize(melee) : melee;
                DistanceThresholds = new(melee, ranged, melee, ranged);
            }
        }

        base.Deserialize(j, ser);
    }

    public override bool IsFieldEnabled(string fieldName) => fieldName switch
    {
        nameof(FollowDuringCombat) or nameof(FollowOutOfCombat) or nameof(MaxDistanceToSlot) or nameof(FollowTarget) => MovementMode == AIMovementMode.Full,
        nameof(DesiredPositional) or nameof(FollowRSRDesiredPositional) => MovementMode == AIMovementMode.PositionalOnly || FollowTarget,
        _ => true
    };
}
