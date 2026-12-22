namespace BossMod;

[ConfigKey("actions.rpr")]
[ConfigDisplay(Parent = typeof(ActionTweaksConfig))]
class RPRConfig : ConfigNode
{
    [PropertyDisplay("预读阶段禁止过早使用勾刃", tooltip: "防止倒计时期间按下的技能过早生效。仅在启用手动技能自定义队列时生效。")]
    public bool ForbidEarlyHarpe = true;

    [PropertyDisplay("地狱出/入口与镜头方向对齐", tooltip: "仅在启用手动技能自定义队列时生效。")]
    public bool AlignDashToCamera = false;
}
