namespace BossMod.Dawntrail.Savage.M12S2Lindwurm;

[ConfigKey("encounter.m12s2lindwurm")]
[ConfigDisplay(Order = 0x160, Parent = typeof(DawntrailConfig))]
public sealed class M12S2LindwurmConfig : ConfigNode
{
    // ============================================================
    // Replication 1 — Strategy Selection
    // ============================================================

    [PropertyDisplay("自我复制 1 策略")]
    public Replication1Strategy Rep1Strategy = Replication1Strategy.CloneRelative;

    public Replication1Effective GetReplication1()
        => new(Rep1Strategy);

    public enum Replication1Strategy
    {
        [PropertyDisplay("以分身为基准")]
        CloneRelative,

        [PropertyDisplay("DN")]
        DN,

        [PropertyDisplay("固定站位")]
        Static
    }

    public readonly struct Replication1Effective(Replication1Strategy strat)
    {
        public Replication1Strategy Strategy { get; } = strat;

        public bool IsCloneRelative => Strategy == Replication1Strategy.CloneRelative;
        public bool IsDN => Strategy == Replication1Strategy.DN;

        public bool IsStatic => Strategy == Replication1Strategy.Static;
    }

    // ============================================================
    // Replication 2 — Strategy Selection
    // ============================================================

    [PropertyDisplay("自我复制 2 策略")]
    public Replication2Strategy Rep2Strategy = Replication2Strategy.DN;

    // ============================================================
    // Replication 3 — Idyllic Dream
    // ============================================================

    [PropertyDisplay("自我复制 3: 钟点站位 → 机制职责")]
    [GroupDetails(["N", "NE", "E", "SE", "S", "SW", "W", "NW"])]
    public Replication3Role[] Rep3Roles =
    [
        Replication3Role.Stack1,
        Replication3Role.Stack2,
        Replication3Role.Stack3,
        Replication3Role.Stack4,
        Replication3Role.Defam1,
        Replication3Role.Defam2,
        Replication3Role.Defam3,
        Replication3Role.Defam4
    ];

    [PropertyDisplay("尝试根据失误调整境中奇梦的塔逻辑")]
    public bool IdyllicDreamAdjustToMistakes = true;

    [PropertyDisplay("根据已踩塔显示大蛇的魔力站位提示")]
    public bool ShowLindwurmsPortentHints = true;

    // ============================================================
    // Effective Runtime Views (USED BY MODULE CODE)
    // ============================================================

    public Replication2Effective GetReplication2()
    {
        return Rep2Strategy switch
        {
            Replication2Strategy.DN => Replication2Effective.FromPreset(Replication2Presets.DN),
            Replication2Strategy.BananaCodex => Replication2Effective.FromPreset(Replication2Presets.BC),
            _ => Replication2Effective.FromPreset(Replication2Presets.DN)
        };
    }

    public Replication3Effective GetReplication3()
        => new(Rep3Roles);
}

//
// ============================================================
// Strategy Selection
// ============================================================
//

public enum Replication2Strategy
{
    [PropertyDisplay("DN（场地正北）")]
    DN,

    [PropertyDisplay("Banana Codex（以西为北）")]
    BananaCodex
}

//
// ============================================================
// Clock Positions
// ============================================================
//

public enum Clockspot
{
    [PropertyDisplay("北")] N,
    [PropertyDisplay("东北")] NE,
    [PropertyDisplay("东")] E,
    [PropertyDisplay("东南")] SE,
    [PropertyDisplay("南")] S,
    [PropertyDisplay("西南")] SW,
    [PropertyDisplay("西")] W,
    [PropertyDisplay("西北")] NW
}

//
// ============================================================
// Replication 2 Roles
// ============================================================
//

public enum Replication2Role
{
    [PropertyDisplay("首领")] Boss,
    [PropertyDisplay("无")] None,

    [PropertyDisplay("扇形（顺时针）")] Cone1,
    [PropertyDisplay("扇形（逆时针）")] Cone2,

    [PropertyDisplay("分摊（顺时针）")] Stack1,
    [PropertyDisplay("分摊（逆时针）")] Stack2,

    [PropertyDisplay("大圈（顺时针）")] Defam1,
    [PropertyDisplay("大圈（逆时针）")] Defam2,
}

//
// ============================================================
// Replication 3 Roles
// ============================================================
//

public enum Replication3Role
{
    [PropertyDisplay("分摊 N1")] Stack1,
    [PropertyDisplay("分摊 N2")] Stack2,
    [PropertyDisplay("分摊 S1")] Stack3,
    [PropertyDisplay("分摊 S2")] Stack4,

    [PropertyDisplay("大圈 N1")] Defam1,
    [PropertyDisplay("大圈 N2")] Defam2,
    [PropertyDisplay("大圈 S1")] Defam3,
    [PropertyDisplay("大圈 S2")] Defam4,
}

//
// ============================================================
// Effective Runtime Containers
// ============================================================
//

public readonly struct Replication2Effective(Clockspot relativeNorth, Replication2Role[] roles)
{
    public Clockspot RelativeNorth { get; } = relativeNorth;
    public Replication2Role[] Roles { get; } = roles;

    public static Replication2Effective FromPreset(Replication2Preset p)
        => new(p.RelativeNorth, p.Roles);

    public Replication2Role GetRole(Clockspot spot)
        => Roles[(int)spot];
}

public readonly struct Replication3Effective(Replication3Role[] roles)
{
    public Replication3Role[] Roles { get; } = roles;

    public Replication3Role GetRole(Clockspot spot)
        => Roles[(int)spot];
}

//
// ============================================================
// Presets (Original BossMod Behavior Preserved)
// ============================================================
//

public readonly struct Replication2Preset(Clockspot relativeNorth, Replication2Role[] roles)
{
    public Clockspot RelativeNorth { get; } = relativeNorth;
    public Replication2Role[] Roles { get; } = roles;
}

public static class Replication2Presets
{
    // DN — true north
    public static readonly Replication2Preset DN = new(
        Clockspot.N,
        [
            Replication2Role.Boss,
            Replication2Role.Cone1,
            Replication2Role.Stack1,
            Replication2Role.Defam1,
            Replication2Role.None,
            Replication2Role.Defam2,
            Replication2Role.Stack2,
            Replication2Role.Cone2
        ]
    );

    // Banana Codex — west treated as north, stack/cone pairing differs
    public static readonly Replication2Preset BC = new(
        Clockspot.W,
        [
            Replication2Role.Boss,
            Replication2Role.Stack1,
            Replication2Role.Cone1,
            Replication2Role.Defam1,
            Replication2Role.None,
            Replication2Role.Defam2,
            Replication2Role.Cone2,
            Replication2Role.Stack2
        ]
    );
}

//
// ============================================================
// Other Shared Types (unchanged)
// ============================================================
//

public enum Cardinal { N, S }

public record struct ReplicatedCloneOrder(Cardinal Group, int Order)
{
    public override readonly string ToString() => $"{Group}{Order + 1}";
}

public enum Element
{
    None,
    Wind,
    Dark,
    Earth,
    Fire
}

//
// ============================================================
// Utility Extensions
// ============================================================
//

// false positive
#pragma warning disable CA1708

public static class WurmExtensions
{
    extension(Clockspot c)
    {
        public Angle Angle => AngleExtensions.Degrees(180 - (int)c * 45);

        public static Clockspot GetClosest(Angle input)
        {
            var values = Enum.GetValues<Clockspot>();
            var best = values[0];
            var bestDist = float.MaxValue;
            for (var i = 0; i < values.Length; ++i)
            {
                var d = Math.Abs(values[i].Angle.Rad - input.Rad);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = values[i];
                }
            }
            return best;
        }
    }

    extension(Replication2Role r)
    {
        public bool IsDefam => r is Replication2Role.None or Replication2Role.Defam1 or Replication2Role.Defam2;
        public bool IsStack => r is Replication2Role.Stack1 or Replication2Role.Stack2;
        public bool IsCone => r is Replication2Role.Cone1 or Replication2Role.Cone2;
    }
}
