using Dalamud.Interface;

namespace BossMod.Autorotation;

[ConfigKey("planner")]
[ConfigDisplay(Name = "冷却规划", Order = 5)]
public sealed class PlannerConfig : ConfigNode
{
    [SectionStart("界面", icon: FontAwesomeIcon.Desktop)]
    [PropertyDisplay("显示冷却规划窗口")]
    public bool ShowUI = false;

    public enum DtrStatus
    {
        [PropertyDisplay("禁用")]
        None,
        [PropertyDisplay("仅文字")]
        TextOnly,
        [PropertyDisplay("带图标")]
        Icon
    }

    [PropertyDisplay("在服务器信息栏显示预设和规划状态")]
    [PropertyRadio]
    public DtrStatus ShowDTR = DtrStatus.None;

    [PropertyDisplay("显示身位提示", tooltip: "使用有身位要求的技能时，提示应移动到目标侧面还是背面。")]
    public bool ShowPositionals = false;

    [SectionStart("自动暂停", icon: FontAwesomeIcon.PauseCircle)]
    [PropertyDisplay("死亡时暂停冷却规划")]
    public bool SuspendPlanOnDeath = true;

    [PropertyDisplay("触发诱饵陷阱时暂停冷却规划", tooltip: "仅适用于深层迷宫")]
    public bool SuspendPlanOnLuring = false;

    [PropertyDisplay("脱战时恢复已暂停的冷却规划")]
    public bool ResumePlanOnCombatEnd = true;

    [SectionStart("防止提前开怪", icon: FontAwesomeIcon.ShieldAlt)]
    [PropertyDisplay("提前开怪阈值", tooltip: "倒计时剩余时间大于此值时，若有人与 Boss 进入战斗，则视为提前开怪并暂停冷却规划。", format: "%.1f s")]
    [PropertySlider(0, 30, Speed = 1)]
    public float EarlyPullThreshold = 1.5f;

    [PropertyDisplay("未经倒计时开怪时暂停冷却规划", tooltip: "仅当您启用了冷却规划时生效。")]
    public bool PlannedPullSafety = true;
}
