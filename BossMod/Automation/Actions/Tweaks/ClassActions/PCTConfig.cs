namespace BossMod;

[ConfigKey("actions.pct")]
[ConfigDisplay(Parent = typeof(ActionTweaksConfig))]
class PCTConfig : ConfigNode
{
    [PropertyDisplay("速涂与镜头方向对齐", tooltip: "仅在启用手动技能自定义队列时生效。")]
    public bool AlignDashToCamera = false;
}
