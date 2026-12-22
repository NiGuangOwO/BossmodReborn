namespace BossMod;

[ConfigKey("actions.whm")]
[ConfigDisplay(Parent = typeof(ActionTweaksConfig))]
class WHMConfig : ConfigNode
{
    [PropertyDisplay("以太步与镜头方向对齐", tooltip: "仅在启用手动技能自定义队列时生效。")]
    public bool AlignDashToCamera = false;
}
