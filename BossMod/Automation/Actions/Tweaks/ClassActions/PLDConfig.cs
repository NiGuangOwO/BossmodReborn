namespace BossMod;

[ConfigKey("actions.pld")]
[ConfigDisplay(Parent = typeof(ActionTweaksConfig))]
class PLDConfig : ConfigNode
{
    [PropertyDisplay("预读阶段禁止过早使用圣灵", tooltip: "防止倒计时期间按下的技能过早生效。仅在启用手动技能自定义队列时生效。")]
    public bool ForbidEarlyHolySpirit = true;

    [PropertyDisplay("预读阶段禁止过早使用投盾（未习得圣灵时）", tooltip: "防止倒计时期间按下的技能过早生效。仅在启用手动技能自定义队列时生效。")]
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

    [PropertyDisplay("武装戍卫方向", tooltip: "仅在启用手动技能自定义队列时生效。")]
    public WingsBehavior Wings = WingsBehavior.Default;
}
