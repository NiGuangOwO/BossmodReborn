namespace BossMod;

[ConfigDisplay(Parent = typeof(ActionTweaksConfig))]
class WHMConfig : ConfigNode
{
    [PropertyDisplay("以太步与镜头方向对齐", tooltip: "Only works while 'Use custom queueing for manually pressed actions' is on.")]
    public bool AlignDashToCamera = false;
}
