namespace BossMod.Endwalker.Ultimate.TOP;

[ConfigKey("encounter.top")]
[ConfigDisplay(Order = 0x210, Parent = typeof(EndwalkerConfig))]
public sealed class TOPConfig() : ConfigNode()
{
    [PropertyDisplay("使用 NAUR 打法（naurffxiv.com/ultimate/top）", tooltip: "覆盖下方设置。请先分配小队职责。排队顺序 H1-R1-M1-T1 | T2-M2-R2-H2，G1 在左，各半场内按 T > M > R > H 机动。循环程序和全能之主走蛇形，协作程序PT 按 HRMT 和 GPOB 排序，最北分摊机动。转场和探测式波动炮按 HRMT，波动炮按 TRHM，最南分摊机动。")]
    public bool UseNAUR;

    [PropertyDisplay("P1 循环程序：分配（G1 从西北顺时针，G2 默认逆时针，冲突时编号“较小”的机动）")]
    [GroupDetails(["G1 prio1", "G1 prio2", "G1 prio3", "G1 prio4", "G2 prio1", "G2 prio2", "G2 prio3", "G2 prio4"])]
    [GroupPreset("LPDU (global): M1>M2>MT>OT>R1>R2>H1>H2", [5, 4, 1, 0, 7, 6, 3, 2])]
    [GroupPreset("NA (snake prio): TMRH, group 2 north", [4, 0, 7, 3, 5, 1, 6, 2])]
    public GroupAssignmentUnique P1ProgramLoopAssignments = new() { Assignments = [5, 4, 1, 0, 7, 6, 3, 2] };

    [PropertyDisplay("P1 循环程序：改用全局优先级——将 G1 视为编号小于 G2（故 G1 更可能机动）")]
    public bool P1ProgramLoopGlobalPriority = true;

    [PropertyDisplay("P1 全能之主：分配（G1 北，G2 南，默认顺时针调整，冲突时编号“较小”的机动）")]
    [GroupDetails(["G1 prio1", "G1 prio2", "G1 prio3", "G1 prio4", "G2 prio1", "G2 prio2", "G2 prio3", "G2 prio4"])]
    [GroupPreset("LPDU (light parties): flex T>M>R", [0, 4, 3, 7, 1, 5, 2, 6])]
    [GroupPreset("NA (snake prio): TMRH, group 2 north", [4, 0, 7, 3, 5, 1, 6, 2])]
    public GroupAssignmentUnique P1PantokratorAssignments = new() { Assignments = [0, 4, 3, 7, 1, 5, 2, 6] };

    [PropertyDisplay("P1 全能之主：队伍站位")]
    [PropertyCombo("North/South", "NE/SW")]
    public bool P1PantokratorNESW = false;

    [PropertyDisplay("P1 全能之主：改用全局优先级——将 G1 视为编号小于 G2（故 G1 更可能机动）")]
    public bool P1PantokratorGlobalPriority = false;

    [PropertyDisplay("P2 协作程序：分配（G1 左，G2 右（面对眼睛时），冲突时编号“较小”的机动）")]
    [GroupDetails(["G1 prio1", "G1 prio2", "G1 prio3", "G1 prio4", "G2 prio1", "G2 prio2", "G2 prio3", "G2 prio4"])]
    [GroupPreset("LPDU (light parties): flex R>M>H", [3, 7, 2, 6, 1, 5, 0, 4])]
    [GroupPreset("NA (HRMT conga)", [0, 4, 3, 7, 1, 5, 2, 6])]
    public GroupAssignmentUnique P2PartySynergyAssignments = new() { Assignments = [3, 7, 2, 6, 1, 5, 0, 4] };

    [PropertyDisplay("P2 协作程序：改用全局优先级——将 G1 视为编号小于 G2（故 G1 更可能机动）")]
    public bool P2PartySynergyGlobalPriority = false;

    [PropertyDisplay("P2 协作程序：G2 在故障：远（远程连线）时的顺序")]
    [PropertyCombo("GPOB (only B and G swap) (NA)", "GOPB (reverse order) (LPDU)")]
    public bool P2PartySynergyG2ReverseAll = true;

    [PropertyDisplay("P2 协作程序：若两个分摊都在同一队伍则交换优先级")]
    [PropertyCombo("Northernmost pair (NA)", "Southernmost pair (LPDU)")]
    public bool P2PartySynergyStackSwapSouth = true;

    [PropertyDisplay("P3 幕间：分散/分摊站位分配，从西到东")]
    [GroupDetails(["1", "2", "3", "4", "5", "6", "7", "8"])]
    [GroupPreset("LPDU (RMTH HTMR)", [2, 5, 3, 4, 1, 6, 0, 7])]
    [GroupPreset("NA (HRMT conga)", [3, 4, 0, 7, 2, 5, 1, 6])]
    public GroupAssignmentUnique P3IntermissionAssignments = new() { Assignments = [2, 5, 3, 4, 1, 6, 0, 7] };

    [PropertyDisplay("P3 幕间：分散/分摊站位")]
    [PropertyCombo("Stacks S, spreads N", "Stacks N, spreads S")]
    public bool P3IntermissionStacksNorth = true;

    [PropertyDisplay("P3 监视者：优先级，从北到南")]
    [GroupDetails(["1", "2", "3", "4", "5", "6", "7", "8"])]
    [GroupPreset("LPDU (HTMR)", [2, 3, 0, 1, 4, 5, 6, 7])]
    [GroupPreset("NA (HRMT conga)", [3, 4, 0, 7, 2, 5, 1, 6])]
    public GroupAssignmentUnique P3MonitorsAssignments = new() { Assignments = [2, 3, 0, 1, 4, 5, 6, 7] };

    [PropertyDisplay("P3 监视者：安全侧监视者的站位")]
    [PropertyCombo("North (LPDU)", "South (Aether)")]
    public bool P3LastMonitorSouth = false;

    [PropertyDisplay("P3 监视者：机制判定前自动面向正确方向", tooltip: "此功能需要先在「设置 → 技能调整 → 智能角色定位」中启用。")]
    public bool P3MonitorForbiddenDirections = true;

    [PropertyDisplay("P4 波动炮：优先级，从北到南（假设南侧机动）")]
    [GroupDetails(["W1", "E1", "W2", "E2", "W3", "E3", "W4", "E4"])]
    [GroupPreset("LPDU (TRHM)", [0, 1, 4, 5, 6, 7, 2, 3])]
    public GroupAssignmentUnique P4WaveCannonAssignments = new() { Assignments = [0, 1, 4, 5, 6, 7, 2, 3] };

    public GroupAssignmentUnique ProgramLoopAssignments => UseNAUR ? TOPNaur.Snake : P1ProgramLoopAssignments;
    public bool ProgramLoopGlobalPriority => !UseNAUR && P1ProgramLoopGlobalPriority;
    public GroupAssignmentUnique PantokratorAssignments => UseNAUR ? TOPNaur.Snake : P1PantokratorAssignments;
    public bool PantokratorNESW => UseNAUR ? TOPNaur.PantokratorNESW : P1PantokratorNESW;
    public bool PantokratorGlobalPriority => !UseNAUR && P1PantokratorGlobalPriority;
    public GroupAssignmentUnique PartySynergyAssignments => UseNAUR ? TOPNaur.HRMTConga : P2PartySynergyAssignments;
    public bool PartySynergyGlobalPriority => !UseNAUR && P2PartySynergyGlobalPriority;
    public bool PartySynergyG2ReverseAll => !UseNAUR && P2PartySynergyG2ReverseAll;
    public bool PartySynergyStackSwapSouth => !UseNAUR && P2PartySynergyStackSwapSouth;
    public GroupAssignmentUnique IntermissionAssignments => UseNAUR ? TOPNaur.HRMTLine : P3IntermissionAssignments;
    public bool IntermissionStacksNorth => UseNAUR ? TOPNaur.IntermissionStacksNorth : P3IntermissionStacksNorth;
    public GroupAssignmentUnique MonitorsAssignments => UseNAUR ? TOPNaur.HRMTLine : P3MonitorsAssignments;
    public bool LastMonitorSouth => UseNAUR ? TOPNaur.LastMonitorSouth : P3LastMonitorSouth;
    public GroupAssignmentUnique WaveCannonAssignments => UseNAUR ? TOPNaur.WaveCannon : P4WaveCannonAssignments;

    public override bool IsFieldEnabled(string fieldName) => !UseNAUR || fieldName switch
    {
        nameof(P1ProgramLoopAssignments) or nameof(P1ProgramLoopGlobalPriority) or nameof(P1PantokratorAssignments) or nameof(P1PantokratorNESW) or nameof(P1PantokratorGlobalPriority)
            or nameof(P2PartySynergyAssignments) or nameof(P2PartySynergyGlobalPriority) or nameof(P2PartySynergyG2ReverseAll) or nameof(P2PartySynergyStackSwapSouth)
            or nameof(P3IntermissionAssignments) or nameof(P3IntermissionStacksNorth) or nameof(P3MonitorsAssignments) or nameof(P3LastMonitorSouth) or nameof(P4WaveCannonAssignments) => false,
        _ => true
    };
}
