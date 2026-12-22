namespace BossMod;

[ConfigKey("actions.dnc")]
[ConfigDisplay(Parent = typeof(ActionTweaksConfig))]
class DNCConfig : ConfigNode
{
    [PropertyDisplay("前冲步与镜头方向对齐", tooltip: "仅在启用手动技能自定义队列时生效。")]
    public bool AlignDashToCamera = false;
}
