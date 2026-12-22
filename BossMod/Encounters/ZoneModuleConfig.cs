using Dalamud.Interface;

namespace BossMod;

[ConfigKey("zonemodules")]
[ConfigDisplay(Name = "完整任务自动化", Order = 6)]
public sealed class ZoneModuleConfig : ConfigNode
{
    [SectionStart("常规", icon: FontAwesomeIcon.None)]
    [PropertyCombo(["Dummy (dev work only)", "Work in progress", "Contributed", "Verified", "AI support"])]
    [PropertyDisplay("要加载的区域模块所需的成熟度")]
    public BossModuleInfo.Maturity MinMaturity = BossModuleInfo.Maturity.Contributed;

    [PropertyDisplay("启用任务战斗/单独任务的自动执行")]
    public bool EnableQuestBattles = false;

    [PropertyDisplay("使用冲刺技能进行导航（速涂、回避跳跃等）")]
    public bool UseDash = true;

    [SectionStart("显示", icon: FontAwesomeIcon.WindowMaximize)]
    [PropertyDisplay("在游戏世界中绘制航点")]
    public bool ShowWaypoints = false;

    [PropertyDisplay("锁定区域模块窗口移动和鼠标交互")]
    public bool Lock = false;

    [PropertyDisplay("使区域模块窗口透明", tooltip: "移除区域模块窗口的黑色背景。透明效果仅在游戏所在的显示器上生效。")]
    public bool TransparentMode = false;
}
