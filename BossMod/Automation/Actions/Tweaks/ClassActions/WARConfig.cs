namespace BossMod;

[ConfigKey("actions.war")]
[ConfigDisplay(Parent = typeof(ActionTweaksConfig))]
class WARConfig : ConfigNode
{
    [PropertyDisplay("优先对自己使用死斗；需要启用智能选择目标（允许通过鼠标悬停覆盖目标）", tooltip: "仅在启用手动技能自定义队列时生效。加载 Rotation Solver Reborn 时，智能选目标会自动关闭，此设置无效。")]
    public bool HolmgangSelf = true;

    [PropertyDisplay("预读阶段禁止过早使用飞斧", tooltip: "防止倒计时期间按下的技能过早生效。仅在启用手动技能自定义队列时生效。")]
    public bool ForbidEarlyTomahawk = true;
}
