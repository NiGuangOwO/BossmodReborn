using BossMod.MCH;
using static BossMod.AIHints;

namespace BossMod.Autorotation.akechi;

public sealed class AkechiMCHPvP(RotationModuleManager manager, Actor player) : AkechiTools<AID, TraitID>(manager, player)
{
    public enum Track { Targeting, RoleActions, LimitBreak, Analysis, Tools, Scattergun, FullMetalField, Wildfire, BishopAutoturret, TurretPlacement }
    public enum TargetingStrategy { Auto, FocusTargetsTarget, Manual }
    public enum RoleActionStrategy { Forbid, Dervish, Bravery, EagleEyeShot }
    public enum LBStrategy { ASAP, LessThan70, LessThan60, LessThan50, LessThan40, Forbid }
    public enum AnalysisStrategy { Any, DrillAA, BBCS, Forbid }
    public enum ToolsStrategy { ASAP, BuffOrOvercap, Forbid }
    public enum CommonStrategy { Allow, Forbid }
    public enum TurretPlacement { Self, Target, Crystal, CrystalOrTarget }

    public static RotationModuleDefinition Definition()
    {
        var res = new RotationModuleDefinition("Akechi MCH (PvP)", "PvP 循环模块", "PvP", "Akechi", RotationModuleQuality.Basic, BitMask.Build((int)Class.MCH), 100, 30, PvP: PvPCompatibility.PvPOnly);
        res.Define(Track.Targeting).As<TargetingStrategy>("Targeting", "目标选择", 300)
            .AddOption(TargetingStrategy.Auto, "自动选择最佳目标")
            .AddOption(TargetingStrategy.FocusTargetsTarget, "优先选择焦点目标的目标。焦点为空或是敌方时自动选择最佳目标")
            .AddOption(TargetingStrategy.Manual, "手动选择目标");

        res.Define(Track.RoleActions).As<RoleActionStrategy>("Role Actions", "职能技能", 300)
            .AddOption(RoleActionStrategy.Forbid, "禁用所有职能技能")
            .AddOption(RoleActionStrategy.Dervish, "速度之星可用时使用")
            .AddOption(RoleActionStrategy.Bravery, "勇气可用时使用")
            .AddOption(RoleActionStrategy.EagleEyeShot, "多变锐眼追击可用时使用")
            .AddAssociatedActions(AID.DervishPvP, AID.BraveryPvP, AID.EagleEyeShotPvP);

        res.Define(Track.LimitBreak).As<LBStrategy>("Limit Break", "LB", 300)
            .AddOption(LBStrategy.ASAP, "LB 可用时立即使用")
            .AddOption(LBStrategy.LessThan70, "目标 HP 低于 70% 时使用 LB")
            .AddOption(LBStrategy.LessThan60, "目标 HP 低于 60% 时使用 LB")
            .AddOption(LBStrategy.LessThan50, "目标 HP 低于 50% 时使用 LB")
            .AddOption(LBStrategy.LessThan40, "目标 HP 低于 40% 时使用 LB")
            .AddOption(LBStrategy.Forbid, "禁用 LB")
            .AddAssociatedActions(AID.MarksmansSpitePvP);

        res.Define(Track.Analysis).As<AnalysisStrategy>("Analysis", "分析", 300)
            .AddOption(AnalysisStrategy.Any, "用分析强化任意工具技能")
            .AddOption(AnalysisStrategy.DrillAA, "仅用分析强化钻头和空气锚")
            .AddOption(AnalysisStrategy.BBCS, "仅用分析强化毒菌冲击和回转飞锯")
            .AddOption(AnalysisStrategy.Forbid, "禁用分析")
            .AddAssociatedActions(AID.AnalysisPvP);

        res.Define(Track.Tools).As<ToolsStrategy>("Tools", "工具技能", 300)
            .AddOption(ToolsStrategy.ASAP, "工具技能可用时立即使用")
            .AddOption(ToolsStrategy.BuffOrOvercap, "分析生效或充能即将溢出时使用工具技能")
            .AddOption(ToolsStrategy.Forbid, "禁用工具技能")
            .AddAssociatedActions(AID.DrillPvP, AID.BioblasterPvP, AID.AirAnchorPvP, AID.ChainSawPvP);

        res.Define(Track.Scattergun).As<CommonStrategy>("Scattergun", "霰弹枪", 300)
            .AddOption(CommonStrategy.Allow, "霰弹枪可用时使用")
            .AddOption(CommonStrategy.Forbid, "禁用霰弹枪")
            .AddAssociatedActions(AID.ScattergunPvP);

        res.Define(Track.FullMetalField).As<CommonStrategy>("Full Metal Field", "全金属爆发", 300)
            .AddOption(CommonStrategy.Allow, "未过热且全金属爆发可用时使用")
            .AddOption(CommonStrategy.Forbid, "禁用全金属爆发")
            .AddAssociatedActions(AID.FullMetalFieldPvP);

        res.Define(Track.Wildfire).As<CommonStrategy>("Wildfire", "野火", 300)
            .AddOption(CommonStrategy.Allow, "野火可用时使用")
            .AddOption(CommonStrategy.Forbid, "禁用野火")
            .AddAssociatedActions(AID.WildfirePvP);

        res.Define(Track.BishopAutoturret).As<CommonStrategy>("Bishop Autoturret", "象式浮空炮塔", 300)
            .AddOption(CommonStrategy.Allow, "象式浮空炮塔可用时放在目标位置")
            .AddOption(CommonStrategy.Forbid, "禁用象式浮空炮塔")
            .AddAssociatedActions(AID.BishopAutoturretPvP);

        res.Define(Track.TurretPlacement).As<TurretPlacement>("Turret Placement", "炮塔放置位置", 300)
            .AddOption(TurretPlacement.Self, "将炮塔放到自己脚下")
            .AddOption(TurretPlacement.Target, "将炮塔放到目标位置")
            .AddOption(TurretPlacement.Crystal, "仅将炮塔放到水晶处，靠近水晶后才使用（仅水晶冲突）")
            .AddOption(TurretPlacement.CrystalOrTarget, "优先将炮塔放到水晶处，水晶不可用则改放到目标处");

        return res;
    }

    private AID BestTool => HasStatus(SID.ChainSawPrimed) ? AID.ChainSawPvP : HasStatus(SID.AirAnchorPrimed) ? AID.AirAnchorPvP : HasStatus(SID.BioblasterPrimed) ? AID.BioblasterPvP : AID.DrillPvP;
    private bool IsReady(AID aid) => Cooldown(aid) <= 0.2f;

    public override void Execution(StrategyValues strategy, Enemy? primaryTarget)
    {
        if (Player.IsDeadOrDestroyed || Player.MountId != 0 || Player.FindStatus(ClassShared.SID.GuardPvP) != null)
            return;

        var strat = strategy.Option(Track.Targeting).As<TargetingStrategy>();
        var auto = strat == TargetingStrategy.Auto;
        var focus = strat == TargetingStrategy.FocusTargetsTarget;
        var mainTarget = primaryTarget?.Actor;
        Actor? Retarget(Actor? newTarget) => auto ? newTarget : mainTarget;
        var bestConeTarget = Retarget(GetBestTarget(primaryTarget, 12, Is12yConeTarget).Best?.Actor);

        if (auto)
        {
            GetPvPTarget(5, false);
        }
        if (focus)
        {
            GetPvPTarget(5, true);
        }

        if (HasLOS(mainTarget))
        {
            if (World.Party.LimitBreakLevel >= 1 && mainTarget != null && //Limit Break ready
                DistanceFrom(mainTarget, 50) && //50y range
                mainTarget.NameID is 0 or 541 && //guaranteed enemy player (or striking dummy)
                mainTarget.FindStatus(3039) == null && //no DRK invuln active - no point in using if invulnerable
                mainTarget.FindStatus(1302) == null && //no PLD invuln active - no point in using if invulnerable
                mainTarget.FindStatus(1301) == null && mainTarget.FindStatus(1300) == null && //no PLD Cover active - resistant; look for a better target
                mainTarget.FindStatus(1978) == null && //no Rampart active - resistant; look for a better target
                mainTarget.FindStatus(1240) == null && //no SAM buff active - using this results in us receiving a debuff if they just so happen to survive
                mainTarget.FindStatus(ClassShared.SID.GuardPvP) == null && //no Guard active - resistant; look for a better target
                strategy.Option(Track.LimitBreak).As<LBStrategy>() switch
                {
                    LBStrategy.ASAP => true,
                    LBStrategy.LessThan70 => mainTarget?.PendingHPRatio < 0.7f,
                    LBStrategy.LessThan60 => mainTarget?.PendingHPRatio < 0.6f,
                    LBStrategy.LessThan50 => mainTarget?.PendingHPRatio < 0.5f,
                    LBStrategy.LessThan40 => mainTarget?.PendingHPRatio < 0.4f,
                    LBStrategy.Forbid => false,
                    _ => false
                })
                QueueGCD(AID.MarksmansSpitePvP, mainTarget, GCDPriority.Max);

            if (In25y(mainTarget))
            {
                if (HasStatus(SID.OverheatedPvP))
                {
                    if (IsReady(AID.WildfirePvP) && mainTarget != null && strategy.Option(Track.Wildfire).As<CommonStrategy>() == CommonStrategy.Allow)
                        QueueGCD(AID.WildfirePvP, mainTarget, GCDPriority.High + 2);

                    QueueGCD(AID.BlazingShotPvP, mainTarget, GCDPriority.Low);
                }
                else
                {
                    var (roleCondition, roleAction, roleTarget) = strategy.Option(Track.RoleActions).As<RoleActionStrategy>() switch
                    {
                        RoleActionStrategy.Dervish => (HasStatus(SID.DervishEquippedPvP) && IsReady(AID.DervishPvP), AID.DervishPvP, Player),
                        RoleActionStrategy.Bravery => (HasStatus(SID.BraveryEquippedPvP) && IsReady(AID.BraveryPvP), AID.BraveryPvP, Player),
                        RoleActionStrategy.EagleEyeShot => (HasStatus(SID.EagleEyeShotEquippedPvP) && IsReady(AID.EagleEyeShotPvP), AID.EagleEyeShotPvP, Retarget(Hints.PotentialTargets.FirstOrDefault(x => !x.Actor.IsDeadOrDestroyed)?.Actor)),
                        _ => (false, AID.None, null)
                    };
                    if (roleCondition)
                        QueueGCD(roleAction, roleTarget, GCDPriority.VeryHigh + 1);

                    if (IsReady(AID.FullMetalFieldPvP) && !HasStatus(SID.OverheatedPvP) && mainTarget != null && strategy.Option(Track.FullMetalField).As<CommonStrategy>() == CommonStrategy.Allow)
                        QueueGCD(AID.FullMetalFieldPvP, Retarget(GetBestTarget(primaryTarget, 25, IsSplashTarget).Best?.Actor), GCDPriority.High + 5);

                    var crystal = World.Actors.FirstOrDefault(x => x.OID == 0x3886); //crystal
                    if (IsReady(AID.BishopAutoturretPvP) && mainTarget != null && strategy.Option(Track.BishopAutoturret).As<CommonStrategy>() == CommonStrategy.Allow)
                        QueueGCD(AID.BishopAutoturretPvP, strategy.Option(Track.TurretPlacement).As<TurretPlacement>() switch
                        {
                            TurretPlacement.Self => Player,
                            TurretPlacement.Target => mainTarget,
                            TurretPlacement.Crystal => crystal,
                            TurretPlacement.CrystalOrTarget => crystal ?? mainTarget,
                            _ => null
                        }, GCDPriority.High + 4);

                    if (mainTarget != null && !HasStatus(SID.AnalysisPvP) && Cooldown(AID.AnalysisPvP) <= 20.6f && strategy.Option(Track.Analysis).As<AnalysisStrategy>() switch
                    {
                        AnalysisStrategy.Any => (HasStatus(SID.DrillPrimed) && Cooldown(AID.DrillPvP) <= 11f) || (HasStatus(SID.BioblasterPrimed) && Cooldown(AID.BioblasterPvP) <= 11f) || (HasStatus(SID.AirAnchorPrimed) && Cooldown(AID.AirAnchorPvP) <= 11f) || (HasStatus(SID.ChainSawPrimed) && Cooldown(AID.ChainSawPvP) <= 11f),
                        AnalysisStrategy.DrillAA => (HasStatus(SID.DrillPrimed) && Cooldown(AID.DrillPvP) <= 11f) || (HasStatus(SID.AirAnchorPrimed) && Cooldown(AID.AirAnchorPvP) <= 11f),
                        AnalysisStrategy.BBCS => (HasStatus(SID.BioblasterPrimed) && Cooldown(AID.BioblasterPvP) <= 11f) || (HasStatus(SID.ChainSawPrimed) && Cooldown(AID.ChainSawPvP) <= 11f),
                        _ => false
                    })
                        QueueGCD(AID.AnalysisPvP, Player, GCDPriority.High + 3);

                    if (IsReady(AID.ScattergunPvP) && In12y(mainTarget) && mainTarget != null && strategy.Option(Track.Scattergun).As<CommonStrategy>() == CommonStrategy.Allow)
                        QueueGCD(AID.ScattergunPvP, bestConeTarget, GCDPriority.High + 1);

                    if (Cooldown(BestTool) <= 10.2f && strategy.Option(Track.Tools).As<ToolsStrategy>() != ToolsStrategy.Forbid)
                        QueueGCD(BestTool, Retarget(HasStatus(SID.ChainSawPrimed) ? Retarget(GetBestTarget(primaryTarget, 25, Is25yRectTarget).Best?.Actor) : HasStatus(SID.Bioblaster) ? bestConeTarget : mainTarget), GCDPriority.Average);

                    QueueGCD(AID.BlastChargePvP, mainTarget, GCDPriority.Low);
                }
            }
        }
    }
}
