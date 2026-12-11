namespace BossMod.AI;

public enum AIMovementMode
{
    [PropertyDisplay("完整移动")]
    Full,
    [PropertyDisplay("仅身位")]
    PositionalOnly
}

[ConfigDisplay(Name = "自动移动", Order = 7)]
sealed class AIConfig : ConfigNode
{
    [PropertyDisplay("跟随对象", tooltip: "启用自动移动后，AI 会跟随并协助这名队员。通常选自己。", renderer: typeof(AIFollowSlotRenderer))]
    public int FollowSlot = 0;

    [PropertyDisplay("移动模式", tooltip: "完整移动：躲避机制、跟随所选队员或当前目标，并移动到所需身位。\n仅身位：处于近战范围内时，只绕到当前目标侧面或背面。不会躲避机制、跟随队员或主动接近目标。处于危险区域时不会移动。")]
    [PropertyRadio]
    public AIMovementMode MovementMode = AIMovementMode.Full;

    [PropertyDisplay("暂停移动", tooltip: "暂停所有自动移动，保留目标选择和 AI 自动循环。其他插件也可以临时启用此选项。")]
    public bool ForbidMovement = false;

    [PropertyDisplay("骑乘时待机", tooltip: "骑乘期间，AI 不移动，也不选择目标。")]
    public bool ForbidAIMovementMounted = false;

    [PropertyDisplay("战斗中跟随", tooltip: "跟随对象进入战斗后继续跟随。跟随当前目标也需要启用此选项。")]
    public bool FollowDuringCombat = true;

    [PropertyDisplay("Boss 战中跟随", tooltip: "Boss 模块运行期间继续跟随。关闭此项时，站位由 Boss 模块决定。")]
    public bool FollowDuringActiveBossModule = true;

    [PropertyDisplay("脱战时跟随")]
    public bool FollowOutOfCombat = false;

    [PropertyDisplay("跟随距离", tooltip: "与跟随对象保持的距离。")]
    [PropertySlider(0f, 30f, Speed = 0.1f)]
    public float MaxDistanceToSlot = 1f;

    [PropertyDisplay("将跟随对象设为焦点目标")]
    public bool FocusTargetMaster = false;

    [PropertyDisplay("跟随当前目标", tooltip: "存在当前目标时，跟随该目标。上方的跟随开关仍决定何时跟随。")]
    public bool FollowTarget = true;

    [PropertyDisplay("到目标的最大距离（近战）", tooltip: "近战和坦克超出此距离时才会因跟随而接近目标。距离从目标碰撞圈边缘算起。")]
    [PropertySlider(0f, 30f, Speed = 0.1f)]
    public float MaxDistanceToTarget = 2.6f;

    [PropertyDisplay("到目标的最大距离（远程）", tooltip: "远程和治疗超出此距离时才会因跟随而接近目标。距离从目标碰撞圈边缘算起，设为 0 时沿用近战设置。")]
    [PropertySlider(0f, 25f, Speed = 0.1f)]
    public float MinDistance = 0f; // Legacy config key for the ranged follow distance.

    [PropertyDisplay("身位", tooltip: "选择在目标周围的站位。适用于仅身位模式，也适用于完整移动模式下跟随目标且未使用 AI 自动循环预设的情况。目标正在攻击你时会跳过侧面和背面，目标读条时除外。")]
    [PropertyCombo(["任意", "侧面", "背面", "正面"])]
    [PropertyRadio]
    public Positional DesiredPositional = Positional.Any;

    [PropertyDisplay("使用 Rotation Solver Reborn 请求的身位", tooltip: "Rotation Solver Reborn 请求身位时，优先使用其请求。")]
    public bool FollowRSRDesiredPositional = true;

    [PropertyDisplay("禁止使用技能", tooltip: "AI 自动循环停止选择目标和使用技能，移动仍可继续。")]
    public bool ForbidActions = false;

    [PropertyDisplay("手动选择目标", tooltip: "AI 自动循环攻击你选中的目标，由你负责选中目标。")]
    public bool ManualTarget = false;

    [PropertyDisplay("脱战后自动待机", tooltip: "跟随对象脱战并静止一段时间后，AI 停止选择目标和执行自动循环。移动后自动恢复。")]
    public bool AutoAFK = false;

    [PropertyDisplay("待机前等待时间", tooltip: "脱战且静止多少秒后进入待机。")]
    [PropertySlider(0f, 300f)]
    public float AFKModeTimer = 10f;

    [PropertyDisplay("显示自动移动窗口", tooltip: "在小窗口内开关自动移动并调整常用设置。也可使用 /bmrai ui。")]
    public bool DrawUI = false;

    [PropertyDisplay("在服务器信息栏中显示状态", tooltip: "显示自动移动状态，点击可切换开关。")]
    public bool ShowDTR = false;

    [PropertyDisplay("在聊天栏显示 /bmrai 命令反馈")]
    public bool EchoToChat = true;

    [PropertyDisplay("移动反应延迟", tooltip: "找到新安全点后，等待多久才开始移动。请设为较低数值，延迟过高可能来不及到达安全位置。机制较快时可再降低。")]
    [PropertySlider(0f, 2f, Speed = 0.01f)]
    public double MoveDelay = default;

    [PropertyDisplay("与危险区域的额外距离", tooltip: "优先选择至少离危险区域这么远的位置。上限为 3 码，以便寻路仍能找到可用位置。")]
    [PropertySlider(0f, 3f, Speed = 0.1f)]
    public float PreferredDistance = 0f;

    [PropertyDisplay("禁用障碍地图", tooltip: "障碍地图用于识别墙壁和悬崖边缘。仅在自动移动卡住时启用，例如在部分深层迷宫中。")]
    public bool DisableObstacleMaps = false;

    [PropertyDisplay("将按键广播到其他游戏窗口", tooltip: "适用于多开，部分电脑可能出现卡顿。仅在需要时启用。")]
    public bool BroadcastToSlaves = false;

    public string? AIAutorotPresetName;
}
