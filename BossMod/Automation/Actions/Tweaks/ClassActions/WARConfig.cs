namespace BossMod;

[ConfigDisplay(Parent = typeof(ActionTweaksConfig))]
class WARConfig : ConfigNode
{
    [PropertyDisplay("优先对自己使用死斗；需要启用智能选择目标（允许通过鼠标悬停覆盖目标）", tooltip: "Only works while 'Use custom queueing for manually pressed actions' is on. Has no effect while Rotation Solver Reborn is loaded, because smart targeting switches itself off then.")]
    public bool HolmgangSelf = true;

    [PropertyDisplay("预读阶段禁止过早使用飞斧", tooltip: "Stops a Tomahawk you press during the countdown from going off too early. Only works while 'Use custom queueing for manually pressed actions' is on.")]
    public bool ForbidEarlyTomahawk = true;
}
