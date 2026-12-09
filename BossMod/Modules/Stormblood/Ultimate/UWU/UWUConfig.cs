namespace BossMod.Stormblood.Ultimate.UWU;

[ConfigDisplay(Order = 0x210, Parent = typeof(StormbloodConfig))]
public sealed class UWUConfig() : ConfigNode()
{
    [PropertyDisplay("突破极限踩圈分工")]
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
