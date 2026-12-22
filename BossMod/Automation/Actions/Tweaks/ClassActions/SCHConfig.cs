namespace BossMod;

[ConfigKey("actions.sch")]
[ConfigDisplay(Parent = typeof(ActionTweaksConfig))]
class SCHConfig : ConfigNode
{
    [PropertyDisplay("预读阶段禁止过早使用死炎法", tooltip: "防止倒计时期间按下的技能过早生效。仅在启用手动技能自定义队列时生效。")]
    public bool ForbidEarlyBroil = true;
}
