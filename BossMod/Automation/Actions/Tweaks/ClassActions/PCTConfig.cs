namespace BossMod;

[ConfigDisplay(Parent = typeof(ActionTweaksConfig))]
class PCTConfig : ConfigNode
{
    [PropertyDisplay("速涂与镜头方向对齐", tooltip: "Only works while 'Use custom queueing for manually pressed actions' is on.")]
    public bool AlignDashToCamera = false;
}
