using BossMod.SMN;
using static BossMod.AIHints;

namespace BossMod.Autorotation.akechi;

public sealed class AkechiSMNPvP(RotationModuleManager manager, Actor player) : AkechiTools<AID, TraitID>(manager, player)
{
    public enum Track { Targeting, RoleActions, LimitBreak, Placement, RadiantAegis, RuinIV, CrimsonCyclone, MountainBuster, Slipstream, Necrotize }
    public enum TargetingStrategy { Auto, FocusTargetsTarget, Manual }
    public enum RoleActionStrategy { Forbid, Comet, PhantomDart, Rust }
    public enum LBStrategy { Bahamut, Phoenix, Forbid }
    public enum LBPlacement { Self, Target, Crystal, CrystalOrTarget }
    public enum AegisStrategy { Auto, Two, Three, Four, LessThanFull, LessThan75, LessThan50, Forbid }
    public enum Ruin4Strategy { Early, Late, Forbid }
    public enum CycloneStrategy { Five, Ten, Fifteen, Twenty, Allow, Forbid }
    public enum BusterStrategy { Allow, HighestHPP, Forbid }
    public enum CommonStrategy { Allow, Forbid }

    public static RotationModuleDefinition Definition()
    {
        var res = new RotationModuleDefinition("Akechi SMN (PvP)", "PvP 循环模块", "PvP", "Akechi", RotationModuleQuality.Basic, BitMask.Build((int)Class.SMN), 100, 30, PvP: PvPCompatibility.PvPOnly);
        res.Define(Track.Targeting).As<TargetingStrategy>("Targeting", "目标选择", 300)
            .AddOption(TargetingStrategy.Auto, "自动选择最佳目标")
            .AddOption(TargetingStrategy.FocusTargetsTarget, "优先选择焦点目标的目标。焦点为空或是敌方时自动选择最佳目标")
            .AddOption(TargetingStrategy.Manual, "手动选择目标");

        res.Define(Track.RoleActions).As<RoleActionStrategy>("Role Actions", "职能技能", 300)
            .AddOption(RoleActionStrategy.Forbid, "禁用所有职能技能")
            .AddOption(RoleActionStrategy.Comet, "彗星可用时使用")
            .AddOption(RoleActionStrategy.PhantomDart, "幻影弹可用时使用")
            .AddOption(RoleActionStrategy.Rust, "武装削弱可用时使用")
            .AddAssociatedActions(AID.CometPvP, AID.PhantomDartPvP, AID.RustPvP);

        res.Define(Track.LimitBreak).As<LBStrategy>("LB Summon", "LB 召唤", 300)
            .AddOption(LBStrategy.Bahamut, "LB 可用时仅使用巴哈姆特")
            .AddOption(LBStrategy.Phoenix, "LB 可用时仅使用菲尼克斯")
            .AddOption(LBStrategy.Forbid, "禁用 LB")
            .AddAssociatedActions(AID.SummonBahamutPvP, AID.SummonPhoenixPvP);

        res.Define(Track.Placement).As<LBPlacement>("LB Placement", "LB 放置位置", 300)
            .AddOption(LBPlacement.Self, "将 LB 召唤物放到自己脚下")
            .AddOption(LBPlacement.Target, "将 LB 召唤物放到当前目标处")
            .AddOption(LBPlacement.Crystal, "仅将 LB 召唤物放在水晶处，靠近水晶后才使用（仅水晶冲突）")
            .AddOption(LBPlacement.CrystalOrTarget, "优先将 LB 召唤物放在水晶处，水晶不可用则改放到目标处");

        res.Define(Track.RadiantAegis).As<AegisStrategy>("Radiant Aegis", "守护之光", 300)
            .AddOption(AegisStrategy.Auto, "HP 低于 75% 且被至少 2 个目标选中时使用守护之光，HP 低于 33% 时也使用")
            .AddOption(AegisStrategy.Two, "HP 未满且被至少 2 个目标选中时使用守护之光")
            .AddOption(AegisStrategy.Three, "HP 未满且被至少 3 个目标选中时使用守护之光")
            .AddOption(AegisStrategy.Four, "HP 未满且被至少 4 个目标选中时使用守护之光")
            .AddOption(AegisStrategy.LessThanFull, "HP 低于 100% 时使用守护之光")
            .AddOption(AegisStrategy.LessThan75, "HP 低于 75% 时使用守护之光")
            .AddOption(AegisStrategy.LessThan50, "HP 低于 50% 时使用守护之光")
            .AddOption(AegisStrategy.Forbid, "禁用守护之光")
            .AddAssociatedActions(AID.RadiantAegisPvP);

        res.Define(Track.RuinIV).As<Ruin4Strategy>("Ruin IV", "毁绝", 300)
            .AddOption(Ruin4Strategy.Early, "毁绝可用时立即使用")
            .AddOption(Ruin4Strategy.Late, "尽可能晚地使用毁绝")
            .AddOption(Ruin4Strategy.Forbid, "禁用毁绝")
            .AddAssociatedActions(AID.Ruin4PvP);

        res.Define(Track.CrimsonCyclone).As<CycloneStrategy>("Crimson Cyclone", "深红旋风", 300)
            .AddOption(CycloneStrategy.Five, "仅在距目标不超过 5 码时使用深红旋风")
            .AddOption(CycloneStrategy.Ten, "仅在距目标不超过 10 码时使用深红旋风")
            .AddOption(CycloneStrategy.Fifteen, "仅在距目标不超过 15 码时使用深红旋风")
            .AddOption(CycloneStrategy.Twenty, "仅在距目标不超过 20 码时使用深红旋风")
            .AddOption(CycloneStrategy.Allow, "深红旋风可用时使用，无视距离")
            .AddOption(CycloneStrategy.Forbid, "禁用深红旋风")
            .AddAssociatedActions(AID.CrimsonCyclonePvP);

        res.Define(Track.MountainBuster).As<BusterStrategy>("Mountain Buster", "山崩", 300)
            .AddOption(BusterStrategy.Allow, "山崩可用时对附近最合适的目标使用")
            .AddOption(BusterStrategy.HighestHPP, "山崩可用时对附近 HP 百分比最高的目标使用")
            .AddOption(BusterStrategy.Forbid, "禁用山崩")
            .AddAssociatedActions(AID.MountainBusterPvP);

        res.Define(Track.Slipstream).As<CommonStrategy>("Slipstream", "螺旋气流", 300)
            .AddOption(CommonStrategy.Allow, "螺旋气流可用时使用")
            .AddOption(CommonStrategy.Forbid, "禁用螺旋气流")
            .AddAssociatedActions(AID.SlipstreamPvP);

        res.Define(Track.Necrotize).As<CommonStrategy>("Necrotize", "坏死爆发", 300)
            .AddOption(CommonStrategy.Allow, "坏死爆发可用时使用")
            .AddOption(CommonStrategy.Forbid, "禁用坏死爆发")
            .AddAssociatedActions(AID.NecrotizePvP);

        return res;
    }

    public bool IsReady(AID aid) => Cooldown(aid) <= 0.2f;

    public override void Execution(StrategyValues strategy, Enemy? primaryTarget)
    {
        if (Player.IsDeadOrDestroyed || Player.MountId != 0 || Player.FindStatus(ClassShared.SID.GuardPvP) != null)
            return;

        var strat = strategy.Option(Track.Targeting).As<TargetingStrategy>();
        var auto = strat == TargetingStrategy.Auto;
        var focus = strat == TargetingStrategy.FocusTargetsTarget;
        var mainTarget = primaryTarget?.Actor;
        Actor? Retarget(Actor? newTarget) => auto ? newTarget : mainTarget;
        var bestSplashTarget = Retarget(GetBestTarget(primaryTarget, 25, IsSplashTarget).Best?.Actor);
        var bestBigSplashTarget = Retarget(GetBestTarget(primaryTarget, 25, Is10ySplashTarget).Best?.Actor);

        if (auto)
        {
            GetPvPTarget(25, false);
        }
        if (focus)
        {
            GetPvPTarget(25, true);
        }

        if (In25y(mainTarget) && HasLOS(mainTarget))
        {
            if (World.Party.LimitBreakLevel >= 1)
            {
                var crystal = World.Actors.FirstOrDefault(x => x.OID == 0x3886);
                var summon = strategy.Option(Track.LimitBreak).As<LBStrategy>() switch
                {
                    LBStrategy.Bahamut => AID.SummonBahamutPvP,
                    LBStrategy.Phoenix => AID.SummonPhoenixPvP,
                    _ => AID.None
                };
                var placement = strategy.Option(Track.Placement).As<LBPlacement>() switch
                {
                    LBPlacement.Self => Player,
                    LBPlacement.Target => mainTarget,
                    LBPlacement.Crystal => crystal,
                    LBPlacement.CrystalOrTarget => crystal ?? mainTarget,
                    _ => null
                };
                QueueGCD(summon, placement, GCDPriority.High + 1);
            }

            var (roleCondition, roleAction, roleTarget) = strategy.Option(Track.RoleActions).As<RoleActionStrategy>() switch
            {
                RoleActionStrategy.Comet => (HasStatus(SID.CometEquippedPvP) && IsReady(AID.CometPvP) && !IsMoving, AID.CometPvP, bestBigSplashTarget),
                RoleActionStrategy.PhantomDart => (HasStatus(SID.PhantomDartEquippedPvP) && IsReady(AID.PhantomDartPvP), AID.PhantomDartPvP, mainTarget),
                RoleActionStrategy.Rust => (HasStatus(SID.RustEquippedPvP) && IsReady(AID.RustPvP), AID.RustPvP, mainTarget),
                _ => (false, AID.None, null)
            };
            if (roleCondition)
                QueueGCD(roleAction, roleTarget, GCDPriority.High + 1);

            if (IsReady(AID.BrandOfPurgatoryPvP) && HasStatus(SID.FirebirdTrance))
                QueueGCD(AID.BrandOfPurgatoryPvP, bestSplashTarget, GCDPriority.High);

            if (IsReady(AID.DeathflarePvP) && HasStatus(SID.DreadwyrmTrance))
                QueueGCD(AID.DeathflarePvP, bestSplashTarget, GCDPriority.High);

            if (IsReady(AID.Ruin4PvP) && HasStatus(SID.FurtherRuinPvP))
            {
                var (r4Condition, r4Priority) = strategy.Option(Track.RuinIV).As<Ruin4Strategy>() switch
                {
                    Ruin4Strategy.Early => (true, GCDPriority.High + 1),
                    Ruin4Strategy.Late => (Status(SID.FurtherRuinPvP) <= 3f || Cooldown(AID.NecrotizePvP) <= 1f, GCDPriority.ModeratelyHigh),
                    _ => (false, GCDPriority.None)
                };
                if (r4Condition)
                    QueueGCD(AID.Ruin4PvP, bestSplashTarget, r4Priority);
            }

            if (strategy.Option(Track.Necrotize).As<CommonStrategy>() == CommonStrategy.Allow && Cooldown(AID.NecrotizePvP) < 10.6f && !HasStatus(SID.FurtherRuinPvP))
                QueueGCD(AID.NecrotizePvP, mainTarget, GCDPriority.SlightlyHigh);

            if (IsReady(AID.CrimsonCyclonePvP) && strategy.Option(Track.CrimsonCyclone).As<CycloneStrategy>() switch
            {
                CycloneStrategy.Five => In5y(bestSplashTarget),
                CycloneStrategy.Ten => In10y(bestSplashTarget),
                CycloneStrategy.Fifteen => In15y(bestSplashTarget),
                CycloneStrategy.Twenty => In20y(bestSplashTarget),
                CycloneStrategy.Allow => true,
                _ => false
            })
                QueueGCD(AID.CrimsonCyclonePvP, bestSplashTarget, GCDPriority.AboveAverage);

            if (HasStatus(SID.CrimsonStrikeReadyPvP))
                QueueGCD(AID.CrimsonStrikePvP, bestSplashTarget, Status(SID.FurtherRuinPvP) <= 3f ? GCDPriority.High + 1 : GCDPriority.AboveAverage);

            var mbStrat = strategy.Option(Track.MountainBuster).As<BusterStrategy>();
            var (mbTarget, mbPrio) = mbStrat switch
            {
                BusterStrategy.Allow => (Retarget(GetBestTarget(primaryTarget, 8, ConeTargetCheck(8)).Best?.Actor) ?? mainTarget, GCDPriority.Average),
                BusterStrategy.HighestHPP => (Hints.PotentialTargets.Where(x => Player.DistanceToHitbox(x.Actor) <= 8f && HasLOS(x.Actor)).MaxBy(x => x.Actor.PendingHPRatio)?.Actor, GCDPriority.High + 1),
                _ => (null, GCDPriority.None)
            };
            if (IsReady(AID.MountainBusterPvP) && DistanceFrom(mbTarget, 8f))
                QueueGCD(AID.MountainBusterPvP, mbTarget, mbPrio);

            if (strategy.Option(Track.Slipstream).As<CommonStrategy>() == CommonStrategy.Allow && IsReady(AID.SlipstreamPvP) && !IsMoving)
                QueueGCD(AID.SlipstreamPvP, bestBigSplashTarget, GCDPriority.BelowAverage);

            if (IsReady(AID.AstralImpulsePvP) && HasStatus(SID.DreadwyrmTrance))
                QueueGCD(AID.AstralImpulsePvP, mainTarget, GCDPriority.SlightlyLow);

            if (IsReady(AID.FountainOfFirePvP) && HasStatus(SID.FirebirdTrance))
                QueueGCD(AID.FountainOfFirePvP, mainTarget, GCDPriority.SlightlyLow);

            if (IsReady(AID.RadiantAegisPvP) && strategy.Option(Track.RadiantAegis).As<AegisStrategy>() switch
            {
                AegisStrategy.Auto => (Player.PendingHPRatio is < 0.75f and not 0.0f && EnemiesTargetingPlayer >= 2) || Player.PendingHPRatio is < 0.33f and not 0.0f,
                AegisStrategy.Two => EnemiesTargetingPlayer >= 2 && Player.PendingHPRatio is < 1.0f and not 0.0f,
                AegisStrategy.Three => EnemiesTargetingPlayer >= 3 && Player.PendingHPRatio is < 1.0f and not 0.0f,
                AegisStrategy.Four => EnemiesTargetingPlayer >= 4 && Player.PendingHPRatio is < 1.0f and not 0.0f,
                AegisStrategy.LessThanFull => Player.PendingHPRatio is < 1.0f and not 0.0f,
                AegisStrategy.LessThan75 => Player.PendingHPRatio is < 0.75f and not 0.0f,
                AegisStrategy.LessThan50 => Player.PendingHPRatio is < 0.5f and not 0.0f,
                _ => false
            })
                QueueGCD(AID.RadiantAegisPvP, mainTarget, GCDPriority.Max);

            QueueGCD(AID.Ruin3PvP, mainTarget, GCDPriority.Low);
        }
    }
}
