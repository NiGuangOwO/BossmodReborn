namespace BossMod;

[ConfigKey("actions.gnb")]
[ConfigDisplay(Parent = typeof(ActionTweaksConfig))]
class GNBConfig : ConfigNode
{
    [PropertyDisplay("预读阶段禁止过早使用闪雷弹", tooltip: "防止倒计时期间按下的技能过早生效。仅在启用手动技能自定义队列时生效。")]
    public bool ForbidEarlyLightningShot = true;
}
