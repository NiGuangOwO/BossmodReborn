using BossMod.SCH;
using FFXIVClientStructs.FFXIV.Client.Game.Gauge;
using static BossMod.AIHints;

namespace BossMod.Autorotation.akechi;

public sealed class AkechiSCH(RotationModuleManager manager, Actor player) : AkechiTools<AID, TraitID>(manager, player)
{
    public enum Track { AOE = SharedTrack.Count, Bio, EnergyDrain, ChainStratagem, Aetherflow }
    public enum AOEStrategy { Auto, AutoNoRuin, ForceST, ForceRuin, ForceBroil, ForceArtOfWar }
    public enum BioStrategy { Bio3, Bio6, Bio9, Bio0, Force, Delay }
    public enum EnergyStrategy { Use3, Use2, Use1, Force, ForceWeave, Delay }

    public static RotationModuleDefinition Definition()
    {
        var res = new RotationModuleDefinition("Akechi SCH", "标准循环模块", "标准循环 (Akechi)|治疗", "Akechi", RotationModuleQuality.Ok, BitMask.Build((int)Class.SCH), 100);

        res.DefineTargeting();
        res.DefineHold();
        res.DefinePotion(ActionDefinitions.IDPotionMnd);

        res.Define(Track.AOE).As<AOEStrategy>("ST/AOE", "单体与 AOE 循环", 300)
            .AddOption(AOEStrategy.Auto, "根据附近目标选择技能，静止时使用炎法系魔法，移动时使用毁灭，有足够目标时使用破阵法")
            .AddOption(AOEStrategy.AutoNoRuin, "根据附近目标选择技能，禁用毁灭")
            .AddOption(AOEStrategy.ForceST, "无视目标数量，强制使用单体技能，静止用炎法系魔法、移动用毁灭")
            .AddOption(AOEStrategy.ForceRuin, "无视目标数量，只使用毁灭")
            .AddOption(AOEStrategy.ForceBroil, "无视附近目标数量，只使用炎法系魔法")
            .AddOption(AOEStrategy.ForceArtOfWar, "无视附近目标数量，只使用破阵法")
            .AddAssociatedActions(AID.Ruin1, AID.Ruin2, AID.Broil1, AID.Broil2, AID.Broil3, AID.Broil4, AID.ArtOfWar1, AID.ArtOfWar2);

        res.Define(Track.Bio).As<BioStrategy>("Bio", "蛊毒法（DoT）", 190)
            .AddOption(BioStrategy.Bio3, "对应 DoT 剩余不超过 3 秒时使用蛊毒法", 0, 30, ActionTargets.Hostile, 2)
            .AddOption(BioStrategy.Bio6, "对应 DoT 剩余不超过 6 秒时使用蛊毒法", 0, 30, ActionTargets.Hostile, 2)
            .AddOption(BioStrategy.Bio9, "对应 DoT 剩余不超过 9 秒时使用蛊毒法", 0, 30, ActionTargets.Hostile, 2)
            .AddOption(BioStrategy.Bio0, "目标没有对应 DoT 时使用蛊毒法", 0, 30, ActionTargets.Hostile, 2)
            .AddOption(BioStrategy.Force, "无视 DoT 状态，强制使用蛊毒法", 0, 30, ActionTargets.Hostile, 2)
            .AddOption(BioStrategy.Delay, "暂缓使用蛊毒法", 0, 0, ActionTargets.Hostile, 2)
            .AddAssociatedActions(AID.Bio1, AID.Bio2, AID.Biolysis);

        res.Define(Track.EnergyDrain).As<EnergyStrategy>("E.Drain", "能量吸收", 150)
            .AddOption(EnergyStrategy.Use3, "用能量吸收消耗全部以太超流层数", 0, 0, ActionTargets.Hostile, 45)
            .AddOption(EnergyStrategy.Use2, "用 2 层以太超流施放能量吸收，保留 1 层手动使用；以太超流即将转好时消耗剩余层数", 0, 0, ActionTargets.Hostile, 45)
            .AddOption(EnergyStrategy.Use1, "用 1 层以太超流施放能量吸收，保留 2 层手动使用；以太超流即将转好时消耗剩余层数", 0, 0, ActionTargets.Hostile, 45)
            .AddOption(EnergyStrategy.Force, "以太超流有层数时强制使用能量吸收", 0, 0, ActionTargets.Hostile, 45)
            .AddOption(EnergyStrategy.ForceWeave, "以太超流有层数时，在下一次可插能力技时强制使用能量吸收", 0, 0, ActionTargets.Hostile, 45)
            .AddOption(EnergyStrategy.Delay, "暂缓使用能量吸收", 0, 0, ActionTargets.None, 45)
            .AddAssociatedActions(AID.EnergyDrain);

        res.DefineOGCD(Track.ChainStratagem, AID.ChainStratagem, "C.Strat", "连环计", 170, 120, 20, ActionTargets.Hostile, 66);
        res.DefineOGCD(Track.Aetherflow, AID.Aetherflow, "A.flow", "以太超流", 160, 60, 10, ActionTargets.Self, 45);

        return res;
    }

    private AID BestBroil => Unlocked(AID.Broil4) ? AID.Broil4 : Unlocked(AID.Broil3) ? AID.Broil3 : Unlocked(AID.Broil2) ? AID.Broil2 : AID.Broil1;
    private AID BestRuin => Unlocked(AID.Ruin2) ? AID.Ruin2 : AID.Ruin1;
    private AID BestBio => Unlocked(AID.Biolysis) ? AID.Biolysis : Unlocked(AID.Bio2) ? AID.Bio2 : AID.Bio1;
    private SID BestDOT => Unlocked(AID.Biolysis) ? SID.Biolysis : Unlocked(AID.Bio2) ? SID.Bio2 : SID.Bio1;
    private AID BestST => Unlocked(AID.Broil1) ? BestBroil : BestRuin;
    private AID BestAOE => Unlocked(AID.ArtOfWar2) ? AID.ArtOfWar2 : AID.ArtOfWar1;

    private static SID[] GetDotStatus() => [SID.Bio1, SID.Bio2, SID.Biolysis];
    private float BioRemaining(Actor? target) => target == null ? float.MaxValue : GetDotStatus().Select(stat => StatusDetails(target, (uint)stat, Player.InstanceID).Left).FirstOrDefault(dur => dur > 0);

    public override void Execution(StrategyValues strategy, Enemy? primaryTarget)
    {
        var gauge = World.Client.GetGauge<ScholarGauge>();
        var mainTarget = primaryTarget?.Actor;
        var aetherflow = gauge.Aetherflow;
        var CanED = Unlocked(AID.EnergyDrain) && aetherflow > 0;
        var CanAF = ActionReady(AID.Aetherflow) && aetherflow == 0;
        var (dotTargets, BioLeft) = GetDOTTarget(primaryTarget, BioRemaining, TargetsInAOECircle(5f, 4) ? 3 : 4);
        var BestDOTTarget = Unlocked(AID.Bio1) ? dotTargets : primaryTarget;
        var dotLeft = Status(BestDOT, on: dotTargets?.Actor);
        var csLeft = Status(SID.ChainStratagem, on: mainTarget);

        var aoe = strategy.Option(Track.AOE);
        var aoeStrat = aoe.As<AOEStrategy>();
        var stTarget = SingleTargetChoice(mainTarget, aoe);
        var wantAOE = aoeStrat == AOEStrategy.ForceArtOfWar || TargetsInAOECircle(5f, 2);
        var bestTarget = wantAOE ? Player : stTarget;
        var (aoeAction, aoeTarget) = aoeStrat switch
        {
            AOEStrategy.Auto => (wantAOE ? BestAOE : (IsMoving ? BestRuin : BestST), bestTarget),
            AOEStrategy.AutoNoRuin => (wantAOE ? BestAOE : BestST, bestTarget),
            AOEStrategy.ForceST => (IsMoving ? BestRuin : BestST, stTarget),
            AOEStrategy.ForceRuin => (BestRuin, stTarget),
            AOEStrategy.ForceBroil => (BestST, stTarget),
            AOEStrategy.ForceArtOfWar => (BestAOE, Player),
            _ => (AID.None, null)
        };
        if (InCombat(aoeTarget) && aoeAction != AID.None)
            QueueGCD(aoeAction, aoeTarget, GCDPriority.Low);

        if (Unlocked(AID.Bio1))
        {
            var b = strategy.Option(Track.Bio);
            var bStrat = b.As<BioStrategy>();
            var bTarget = AOETargetChoice(mainTarget, BestDOTTarget?.Actor, b, strategy);
            var bMinimum = Player.InCombat && bTarget != null && In25y(bTarget);
            if (InCombat(bTarget) && In25y(bTarget) && bStrat switch
            {
                BioStrategy.Bio3 => BioLeft <= 3,
                BioStrategy.Bio6 => BioLeft <= 6,
                BioStrategy.Bio9 => BioLeft <= 9,
                BioStrategy.Bio0 => BioLeft == 0,
                BioStrategy.Force => true,
                _ => false
            })
                QueueGCD(BestBio, bTarget, GCDPriority.Average);
        }

        if (HasStatus(SID.ImpactImminent))
            QueueOGCD(AID.BanefulImpaction, aoeTarget, OGCDPriority.VeryHigh);

        var cs = strategy.Option(Track.ChainStratagem);
        var csStrat = cs.As<OGCDStrategy>();
        var csTarget = SingleTargetChoice(mainTarget, cs);
        if (ShouldUseOGCD(csStrat, csTarget, ActionReady(AID.ChainStratagem), InCombat(csTarget) && CanWeaveIn && !HasStatus(SID.ChainStratagem)))
            QueueOGCD(AID.ChainStratagem, csTarget, OGCDPrio(csStrat, OGCDPriority.High + 1));

        var afStrat = strategy.Option(Track.Aetherflow).As<OGCDStrategy>();
        if (ShouldUseOGCD(afStrat, mainTarget, ActionReady(AID.Aetherflow), InCombat(mainTarget) && CanWeaveIn && aetherflow == 0))
            QueueOGCD(AID.Aetherflow, Player, OGCDPrio(afStrat, OGCDPriority.High));

        if (Unlocked(AID.EnergyDrain))
        {
            var ed = strategy.Option(Track.EnergyDrain);
            var edStrat = ed.As<EnergyStrategy>();
            var edTarget = SingleTargetChoice(mainTarget, ed);
            var normal = aetherflow > 0 && InCombat(edTarget) && In25y(edTarget) && CanWeaveIn;
            var needTimer = Cooldown(AID.Aetherflow) <= 5;
            var need = aetherflow > 0 && needTimer;
            var (edCondition, edPrio) = edStrat switch
            {
                EnergyStrategy.Use3 => (normal, OGCDPriority.Average),
                EnergyStrategy.Use2 => (normal && ((aetherflow > 1 && !needTimer) || need), OGCDPriority.Average),
                EnergyStrategy.Use1 => (normal && ((aetherflow > 2 && !needTimer) || need), OGCDPriority.Average),
                EnergyStrategy.Force => (aetherflow > 0, OGCDPriority.Average + 2000),
                EnergyStrategy.ForceWeave => (aetherflow > 0 && CanWeaveIn, OGCDPriority.Average + 1000),
                _ => (false, OGCDPriority.None)
            };
            if (edCondition)
                QueueOGCD(AID.EnergyDrain, edTarget, edPrio);
        }

        if (ActionReady(AID.LucidDreaming) && MP <= 9000 && CanWeaveIn)
            QueueOGCD(AID.LucidDreaming, Player, OGCDPriority.Average - 1);

        if (strategy.Potion() switch
        {
            PotionStrategy.AlignWithBuffs => Player.InCombat && Cooldown(AID.ChainStratagem) <= 4f,
            PotionStrategy.AlignWithRaidBuffs => Player.InCombat && (RaidBuffsIn <= 5000 || RaidBuffsLeft > 0),
            PotionStrategy.Immediate => true,
            _ => false
        })
            QueuePotMND();

        AnyGoalZoneCombined(25, Hints.GoalAOECircle(5), AID.ArtOfWar1, Unlocked(AID.Broil1) ? 2 : 1);
    }
}
