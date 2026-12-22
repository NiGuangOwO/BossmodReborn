namespace BossMod.Stormblood.Ultimate.UWU;

[ConfigKey("encounter.uwu")]
[ConfigDisplay(Order = 0x210, Parent = typeof(StormbloodConfig))]
public sealed class UWUConfig() : ConfigNode()
{
    [PropertyDisplay("使用 NAUR 攻略（naurffxiv.com/ultimate/uwu）", tooltip: "需先分配小队职能。启用后覆盖下方相关设置。突破极限由 H1（迦楼罗）、法系（伊弗利特）、M1（泰坦）依次踩圈。R1/R2 中的法系接东侧中高压，按 M1 → M2 → OT 消除低气压。第二次寒风之歌用美服站位，炎狱之楔按 Z 字击杀，牢狱按头顶标记排列。R1 和 R2 引导究极神兵地火，爆击之究极幻想按 2-2-1-1 撞球，以太波动按美服常规撞球。")]
    public bool UseNAUR;

    [PropertyDisplay("突破极限踩圈分工", separator: true)]
    [GroupDetails(["迦楼罗", "伊弗利特", "泰坦"])]
    [GroupPreset("H1 -> R2 -> M1", [-1, -1, 0, -1, 2, -1, -1, 1])]
    public GroupAssignment3 BeyondLimits = new() { Assignments = [-1, -1, 0, -1, 2, -1, -1, 1] };

    [PropertyDisplay("P1 低气压消除顺序")]
    [GroupDetails(["1", "2", "3"])]
    [GroupPreset("M1 -> M2 -> OT", [-1, 2, -1, -1, 0, 1, -1, -1])]
    public GroupAssignment3 P1Friction = new() { Assignments = [-1, 2, -1, -1, 0, 1, -1, -1] };

    [PropertyDisplay("P1 显示快速觉醒提示（烈风刃期间）")]
    public bool P1FastAwaken;

    [PropertyDisplay("显示寒风之歌 2 的固定位置")]
    public bool P1MistralSongFixedLocation = true;

    [PropertyDisplay("P1 寒风之歌 2 策略")]
    public MistralSong2Strategy P1MistralSong2 = MistralSong2Strategy.NA;

    public enum MistralSong2Strategy
    {
        [PropertyDisplay("美服：从正北顺时针，MT 接第一只小怪，OT 接另一只，其余人东南集合")]
        NA,

        [PropertyDisplay("全队远离两只小怪的攻击范围")]
        Outrange,
    }

    [PropertyDisplay("P1 东侧中高压接线人", tooltip: "需要一层低气压；若不满足，改由任意一名有一层低气压的输出接线")]
    public PartyRolesConfig.Assignment P1MesohighEast = PartyRolesConfig.Assignment.R2;

    [PropertyDisplay("P2 炎狱之楔击杀顺序")]
    public NailKillOrder P2NailOrder = NailKillOrder.ZNails;

    public enum NailKillOrder
    {
        [PropertyDisplay("美服 Z 字楔：先远后近，每对先斜向后正向")]
        ZNails,

        [PropertyDisplay("任意顺序")]
        Any,
    }

    [PropertyDisplay("泰坦的牢狱优先级（近 < 远）")]
    [GroupDetails(["0", "1", "2", "3", "4", "5", "6", "7"])]
    public GroupAssignmentUnique P3GaolPriorities = GroupAssignmentUnique.Default();

    [PropertyDisplay("泰坦的牢狱：有头顶标记时按 1～3 排列", tooltip: "没有标记时使用上方设置的优先级")]
    public bool P3GaolsUseSigns = true;

    [PropertyDisplay("究极神兵召唤蛮神：地火引导分工")]
    public EruptionBaiters P4EruptionBaiters = EruptionBaiters.R1R2;

    public enum EruptionBaiters
    {
        [PropertyDisplay("R1 + R2（美服）")]
        R1R2,

        [PropertyDisplay("H2 + R1")]
        H2R1,
    }

    [PropertyDisplay("爆击之究极幻想：撞球分工")]
    public AnnihilationOrbs P4AnnihilationOrbs = AnnihilationOrbs.Orbs2211;

    public enum AnnihilationOrbs
    {
        [PropertyDisplay("2-2-1-1：双坦克撞第 1、2 颗，MT 撞第 3、4 颗")]
        Orbs2211,

        [PropertyDisplay("2-2-2-2：双坦克一起撞每颗球")]
        Orbs2222,
    }

    [PropertyDisplay("以太波动：撞球分工")]
    public AethericBoomOrbs P5AethericBoom = AethericBoomOrbs.Standard;

    public enum AethericBoomOrbs
    {
        [PropertyDisplay("美服常规：其余人东南 → 东北，坦克西南 → 西北")]
        Standard,

        [PropertyDisplay("坦克分撞：其余人东南，MT 西南 → 西北，OT 东北 → 西北")]
        TankBooms,
    }

    [PropertyDisplay("AI 自动使用极限技", tooltip: "转场时由持有突破极限的法系、治疗和近战使用 LB3，对究极神兵使用坦克 LB3")]
    public bool AutoLimitBreaks = false;

    public GroupAssignment3 BeyondLimitsAssignment(PartyState party) => UseNAUR ? UWUNaur.BeyondLimits(party) : BeyondLimits;
    public PartyRolesConfig.Assignment MesohighEast(PartyState party) => UseNAUR ? UWUNaur.CasterAssignment(party) : P1MesohighEast;
    public GroupAssignment3 FrictionAssignment => UseNAUR ? UWUNaur.Friction : P1Friction;
    public bool FastAwaken => !UseNAUR && P1FastAwaken;
    public bool MistralSongFixedLocation => UseNAUR || P1MistralSongFixedLocation;
    public MistralSong2Strategy MistralSong2 => UseNAUR ? MistralSong2Strategy.NA : P1MistralSong2;
    public NailKillOrder NailOrder => UseNAUR ? NailKillOrder.ZNails : P2NailOrder;
    public bool GaolsUseSigns => UseNAUR || P3GaolsUseSigns;
    public EruptionBaiters UltimaEruptionBaiters => UseNAUR ? EruptionBaiters.R1R2 : P4EruptionBaiters;
    public AnnihilationOrbs AnnihilationOrbSoaks => UseNAUR ? AnnihilationOrbs.Orbs2211 : P4AnnihilationOrbs;
    public AethericBoomOrbs AethericBoom => UseNAUR ? AethericBoomOrbs.Standard : P5AethericBoom;

    public override bool IsFieldEnabled(string fieldName) => !UseNAUR || fieldName switch
    {
        nameof(BeyondLimits) or nameof(P1Friction) or nameof(P1FastAwaken) or nameof(P1MistralSongFixedLocation) or nameof(P1MistralSong2) or nameof(P1MesohighEast)
            or nameof(P2NailOrder) or nameof(P3GaolsUseSigns) or nameof(P4EruptionBaiters) or nameof(P4AnnihilationOrbs) or nameof(P5AethericBoom) => false,
        _ => true
    };
}

// exactly one role assigned to each of three groups, everyone else unassigned
public sealed class GroupAssignment3 : GroupAssignment
{
    public override bool Validate()
    {
        Span<int> counts = stackalloc int[3];
        counts.Clear();
        var len = Assignments.Length;
        for (var i = 0; i < len; ++i)
        {
            var group = Assignments[i];
            if (group is < -1 or > 2)
            {
                return false;
            }
            if (group >= 0)
            {
                ++counts[group];
            }
        }
        return counts[0] == 1 && counts[1] == 1 && counts[2] == 1;
    }
}
