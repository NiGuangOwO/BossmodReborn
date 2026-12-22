using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;

namespace BossMod.Stormblood.Ultimate.UCOB;

[ConfigKey("encounter.ucob")]
[ConfigDisplay(Order = 0x200, Parent = typeof(StormbloodConfig))]
public sealed class UCOBConfig() : ConfigNode()
{
    [PropertyDisplay("使用 NAUR 攻略（naurffxiv.com/ultimate/ucob）", tooltip: "需先分配小队职能。启用后覆盖下方相关设置。双坦和一名治疗不参与第一次火球分摊以积攒极限槽。进军按 THMR 站位，左组 MT/H1/M1/R1，右组 OT/H2/M2/R2。天地从奈尔脚下开始顺时针分配 R1～R4 塔，逆时针分配 L1～L4 塔。天地俯冲、连击的三重奏和群龙的八重奏沿用进军站位。小怪阶段由物理远程在西侧拘束装置内处理魔力爆散，法系补位。")]
    public bool UseNAUR;

    [PropertyDisplay("P1 火球 1：为双坦和一名治疗提示不要参与分摊", separator: true)]
    public bool P1Fireball1LBHints = true;

    [PropertyDisplay("P3 进军/天地三重奏：安全点分配（假设巴哈姆特为相对北/上，L 组向左；L1/R1 最靠近首领）")]
    [GroupDetails(["L1", "L2", "L3", "L4", "R1", "R2", "R3", "R4"])]
    [GroupPreset("Hector: THMR", [0, 4, 1, 5, 2, 6, 3, 7])]
    [GroupPreset("LPDU: HTTH/RMMR", [1, 2, 0, 3, 5, 6, 4, 7])]
    public GroupAssignmentUnique P3QuickmarchTrioAssignments = new() { Assignments = [0, 4, 1, 5, 2, 6, 3, 7] };

    [PropertyDisplay("P3 天地的三重奏：塔优先级，从尼尔开始顺时针")]
    [GroupDetails(["0", "1", "2", "3", "4", "5", "6", "7"])]
    [GroupPreset("Hector: THMR, G1 CCW, G2 CW", [7, 0, 6, 1, 5, 2, 4, 3])]
    public GroupAssignmentUnique P3HeavensfallTrioTowers = new() { Assignments = [7, 0, 6, 1, 5, 2, 4, 3] };

    [SectionStart("仅限 AI 的设置")]
    [PropertyDisplay("P1：被分配踩垂直下落的玩家（用于极限技）", renderer: typeof(RolesRenderer))]
    public BitMask P1PlummetTargets = new();

    public bool Fireball1LBHints => UseNAUR || P1Fireball1LBHints;
    public GroupAssignmentUnique QuickmarchTrioAssignments => UseNAUR ? UCOBNaur.Quickmarch : P3QuickmarchTrioAssignments;
    public GroupAssignmentUnique HeavensfallTrioTowers => UseNAUR ? UCOBNaur.HeavensfallTowers : P3HeavensfallTrioTowers;

    public override bool IsFieldEnabled(string fieldName) => !UseNAUR || fieldName switch
    {
        nameof(P1Fireball1LBHints) or nameof(P3QuickmarchTrioAssignments) or nameof(P3HeavensfallTrioTowers) => false,
        _ => true
    };
}

public sealed class RolesRenderer : PropertyRenderer
{
    public override bool Draw(PropertyDisplayAttribute attrs, bool nested, ConfigNode node, object value, ConfigRoot root, UITree tree, WorldState ws)
    {
        var cfg = (UCOBConfig)node;

        if (attrs.Tooltip.Length > 0)
        {
            UIMisc.HelpMarker(attrs.Tooltip);
            ImGui.SameLine();
        }

        var modified = false;

        foreach (var _ in tree.Node(attrs.Label, false))
        {
            using (ImRaii.PushIndent())
            {
                for (var i = 2; i < 8; ++i)
                {
                    var assignment = (PartyRolesConfig.Assignment)i;
                    var isChecked = cfg.P1PlummetTargets[i];
                    if (UIMisc.Checkbox($"{assignment}###plummet{i}", ref isChecked))
                    {
                        if (isChecked)
                        {
                            cfg.P1PlummetTargets.Set(i);
                        }
                        else
                        {
                            cfg.P1PlummetTargets.Clear(i);
                        }
                        modified = true;
                    }
                    if (i < 7)
                    {
                        ImGui.SameLine();
                    }
                }
            }
        }

        return modified;
    }
}
