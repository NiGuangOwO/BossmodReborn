namespace BossMod.Shadowbringers.Ultimate.TEA;

public sealed class GroupAssignmentFourUnique : GroupAssignment
{
    public static GroupAssignmentFourUnique Default()
    {
        var r = new GroupAssignmentFourUnique();
        r[PartyRolesConfig.Assignment.M1] = 3;
        r[PartyRolesConfig.Assignment.M2] = 2;
        r[PartyRolesConfig.Assignment.R1] = 1;
        r[PartyRolesConfig.Assignment.R2] = 0;
        r[PartyRolesConfig.Assignment.MT] = r[PartyRolesConfig.Assignment.OT] = r[PartyRolesConfig.Assignment.H1] = r[PartyRolesConfig.Assignment.H2] = 4;
        return r;
    }

    public override bool Validate()
    {
        var assigned = new int[5];

        for (var i = 0; i < (int)PartyRolesConfig.Assignment.Unassigned; ++i)
        {
            if (Assignments[i] >= 0)
            {
                ++assigned[Assignments[i]];
            }
        }

        // TODO: implement doll skip, i don't know what people do with dolls there
        //if (assigned.Sum() == 0)
        //    return true;

        return assigned[0] == 1 && assigned[1] == 1 && assigned[2] == 1 && assigned[3] == 1;
    }
}

[ConfigKey("encounter.tea")]
[ConfigDisplay(Order = 0x200, Parent = typeof(ShadowbringersConfig))]
public sealed class TEAConfig() : ConfigNode()
{
    [PropertyDisplay("使用 NAUR 攻略（Elinabin，naurffxiv.com/ultimate/tea）", tooltip: "需先分配小队职能。G1 为 MT/H1/M1/R1。启用后覆盖下方分配：人偶 M1 西南、M2 东南、R1 西北、R2 东北；1/2/5/6 号从西到东北；Nisi 配对 MT-M1、OT-R2、H1-R1、H2-M2。时间停止时远线自由分配（BJ 侧靠墙，CC 侧靠标点）；时空潜行阵列时双坦和判决确定：集团罪的目标站在「真心」左侧；H1 在南、H2 在北引导阿尔法之剑。另提供 P1 万变水波、P2 起手八方站位、大地导弹、地雷和超级跳跃的引导提示。")]
    public bool UseNAUR;

    [PropertyDisplay("P1：人偶分配（中间龙卷 = 相对南）", separator: true)]
    [GroupDetails(["NW", "NE", "SE", "SW", "Ignore"])]
    [GroupPreset("NA standard", [4, 4, 4, 4, 3, 2, 1, 0])]
    //[GroupPreset("Ignore dolls", [4, 4, 4, 4, 4, 4, 4, 4])]
    public GroupAssignmentFourUnique P1DollAssignments = GroupAssignmentFourUnique.Default();

    [PropertyDisplay("P1：将其他玩家的人偶标记为禁止目标", tooltip: "需要有效的「人偶分配」配置（文字不能为黄色）。\n\n在技能调整中启用自定义队列后，会阻止你对禁止目标施放攻击技能。\n\n如有必要，可快速连按两次技能来攻击禁止目标。")]
    public bool P1DollPullSafety = true;

    public enum P2Intermission
    {
        [PropertyDisplay("不显示任何提示")]
        None,

        [PropertyDisplay("始终显示 W->NE 提示")]
        AlwaysFirst,

        [PropertyDisplay("1/2/5/6 号从西到东北，3/4/7/8 号从东到西")]
        FirstForOddPairs,
    }

    [PropertyDisplay("间歇：安全点提示")]
    public P2Intermission P2IntermissionHints = P2Intermission.FirstForOddPairs;

    [PropertyDisplay("P2：nisi 配对分配")]
    [GroupDetails(["Pair 1", "Pair 2", "Pair 3", "Pair 4"])]
    [GroupPreset("Melee together", [0, 1, 2, 3, 0, 1, 2, 3])]
    [GroupPreset("DD CCW", [0, 2, 1, 3, 1, 0, 2, 3])]
    public GroupAssignmentDDSupportPairs P2NisiPairs = GroupAssignmentDDSupportPairs.DefaultMeleeTogether();

    public GroupAssignmentFourUnique DollAssignments => UseNAUR ? TEANaur.Dolls : P1DollAssignments;
    public P2Intermission IntermissionHints => UseNAUR ? P2Intermission.FirstForOddPairs : P2IntermissionHints;
    public GroupAssignmentDDSupportPairs NisiPairs => UseNAUR ? TEANaur.NisiPairs : P2NisiPairs;

    public override bool IsFieldEnabled(string fieldName) => !UseNAUR || fieldName switch
    {
        nameof(P1DollAssignments) or nameof(P2IntermissionHints) or nameof(P2NisiPairs) => false,
        _ => true
    };
}
