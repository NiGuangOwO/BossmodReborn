namespace BossMod;

[ConfigDisplay(Parent = typeof(ActionTweaksConfig))]
class PLDConfig : ConfigNode
{
    [PropertyDisplay("预读阶段禁止过早使用圣灵", tooltip: "Stops a Holy Spirit you press during the countdown from going off too early. Only works while 'Use custom queueing for manually pressed actions' is on.")]
    public bool ForbidEarlyHolySpirit = true;

    [PropertyDisplay("预读阶段禁止过早使用投盾（未习得圣灵时）", tooltip: "Stops a Shield Lob you press during the countdown from going off too early. Only works while 'Use custom queueing for manually pressed actions' is on.")]
    public bool ForbidEarlyShieldLob = true;

    public enum WingsBehavior : uint
    {
        [PropertyDisplay("游戏默认（角色相对，向后）")]
        Default = 0,

        [PropertyDisplay("角色相对，向前")]
        CharacterForward = 1,

        [PropertyDisplay("镜头相对，向后")]
        CameraBackward = 2,

        [PropertyDisplay("镜头相对，向前")]
        CameraForward = 3,
    }

    [PropertyDisplay("武装戍卫方向", tooltip: "Only works while 'Use custom queueing for manually pressed actions' is on.")]
    public WingsBehavior Wings = WingsBehavior.Default;
}
