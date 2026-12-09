using BossMod.WHM;
using static BossMod.AIHints;

namespace BossMod.Autorotation.akechi;

public sealed class AkechiWHMPvP(RotationModuleManager manager, Actor player) : AkechiTools<AID, TraitID>(manager, player)
{
    public enum Track { Targeting, RoleActions, LimitBreak, Cure, CureTarget, Aquaveil, SeraphStrike, MiracleOfNature, AfflatusMisery }
    public enum TargetingStrategy { Auto, FocusTargetsTarget, Manual }
    public enum RoleActionStrategy { Forbid, Haelan, Stoneskin2, Diabrosis }
    public enum LBStrategy { Any, Two, Three, Forbid }
    public enum CureStrategy { Eighty, Seventy, Sixty, Fifty, Fourty, Forbid }
    public enum CureTargetStrategy { Self, Party, SelfOrParty }
    public enum AquaveilStrategy { Auto, Two, Three, Four, LessThanFull, LessThan75, LessThan50, DebuffOnly, Forbid }
    public enum SeraphStrategy { Five, Ten, Fifteen, Twenty, Forbid }
    public enum CommonStrategy { Allow, Forbid }

    public static RotationModuleDefinition Definition()
    {
        var res = new RotationModuleDefinition("Akechi WHM (PvP)", "PvP 循环模块", "PvP", "Akechi", RotationModuleQuality.Basic, BitMask.Build((int)Class.WHM), 100, 30, PvP: PvPCompatibility.PvPOnly);
        res.Define(Track.Targeting).As<TargetingStrategy>("Targeting", "目标选择", 300)
            .AddOption(TargetingStrategy.Auto, "自动选择最佳目标")
            .AddOption(TargetingStrategy.FocusTargetsTarget, "优先选择焦点目标的目标。焦点为空或是敌方时自动选择最佳目标")
            .AddOption(TargetingStrategy.Manual, "手动选择目标");

        res.Define(Track.RoleActions).As<RoleActionStrategy>("Role Actions", "职能技能", 300)
            .AddOption(RoleActionStrategy.Forbid, "禁用所有职能技能")
            .AddOption(RoleActionStrategy.Haelan, "HP 低于 70% 时对自己使用疗愈")
            .AddOption(RoleActionStrategy.Stoneskin2, "HP 低于 80% 或至少有 2 个敌人选中自己时使用坚石肤")
            .AddOption(RoleActionStrategy.Diabrosis, "溃破可用时对最佳目标使用");

        res.Define(Track.LimitBreak).As<LBStrategy>("Limit Break", "LB", 300)
            .AddOption(LBStrategy.Any, "LB 可用时使用")
            .AddOption(LBStrategy.Two, "可命中至少 2 个敌人时使用 LB")
            .AddOption(LBStrategy.Three, "可命中至少 3 个敌人时使用 LB")
            .AddOption(LBStrategy.Forbid, "禁用 LB");

        res.Define(Track.Cure).As<CureStrategy>("Cure", "治疗", 300)
            .AddOption(CureStrategy.Eighty, "HP 低于 80% 时使用治疗")
            .AddOption(CureStrategy.Seventy, "HP 低于 70% 时使用治疗")
            .AddOption(CureStrategy.Sixty, "HP 低于 60% 时使用治疗")
            .AddOption(CureStrategy.Fifty, "HP 低于 50% 时使用治疗")
            .AddOption(CureStrategy.Fourty, "HP 低于 40% 时使用治疗")
            .AddOption(CureStrategy.Forbid, "禁用治疗");

        res.Define(Track.CureTarget).As<CureTargetStrategy>("Cure Target", "治疗目标", 300)
            .AddOption(CureTargetStrategy.Self, "仅对自己使用治疗")
            .AddOption(CureTargetStrategy.Party, "仅对队员使用治疗")
            .AddOption(CureTargetStrategy.SelfOrParty, "对自己或队员使用治疗");

        res.Define(Track.Aquaveil).As<AquaveilStrategy>("Aquaveil", "水流幕", 300)
            .AddOption(AquaveilStrategy.Auto, "HP 未满且被至少 2 个敌人选中时使用水流幕")
            .AddOption(AquaveilStrategy.Two, "被至少 2 个敌人选中时使用水流幕")
            .AddOption(AquaveilStrategy.Three, "被至少 3 个敌人选中时使用水流幕")
            .AddOption(AquaveilStrategy.Four, "被至少 4 个敌人选中时使用水流幕")
            .AddOption(AquaveilStrategy.LessThanFull, "HP 未满时使用水流幕")
            .AddOption(AquaveilStrategy.LessThan75, "HP 低于 75% 时使用水流幕")
            .AddOption(AquaveilStrategy.LessThan50, "HP 低于 50% 时使用水流幕")
            .AddOption(AquaveilStrategy.DebuffOnly, "仅在有可驱散减益时使用水流幕")
            .AddOption(AquaveilStrategy.Forbid, "禁用水流幕");

        res.Define(Track.SeraphStrike).As<SeraphStrategy>("Seraph Strike", "炽天强袭", 300)
            .AddOption(SeraphStrategy.Five, "目标在 5 码内时使用炽天强袭")
            .AddOption(SeraphStrategy.Ten, "目标在 10 码内时使用炽天强袭")
            .AddOption(SeraphStrategy.Fifteen, "目标在 15 码内时使用炽天强袭")
            .AddOption(SeraphStrategy.Twenty, "目标在 20 码内时使用炽天强袭")
            .AddOption(SeraphStrategy.Forbid, "禁用炽天强袭");

        res.Define(Track.MiracleOfNature).As<CommonStrategy>("Miracle of Nature", "自然的奇迹", 300)
            .AddOption(CommonStrategy.Allow, "自然的奇迹可用时使用")
            .AddOption(CommonStrategy.Forbid, "禁用自然的奇迹");

        res.Define(Track.AfflatusMisery).As<CommonStrategy>("Afflatus Misery", "苦难之心", 300)
            .AddOption(CommonStrategy.Allow, "苦难之心可用时使用")
            .AddOption(CommonStrategy.Forbid, "禁用苦难之心");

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
        var (lineTarget, lineTargets) = GetBestTarget(primaryTarget, 40, LineTargetCheck(40));
        Actor? Retarget(Actor? newTarget) => auto ? newTarget : mainTarget;
        var bestLineTarget = Retarget(lineTarget?.Actor);
        var bestSplashTarget = Retarget(GetBestTarget(primaryTarget, 25, IsSplashTarget).Best?.Actor);
        var bestSeraphStrikeTarget = Retarget(GetBestTarget(primaryTarget, 25, Is10ySplashTarget).Best?.Actor);

        if (auto)
        {
            GetPvPTarget(25, false);
        }
        if (focus)
        {
            GetPvPTarget(25, true);
        }

        if (HasLOS(mainTarget))
        {
            var lb = strategy.Option(Track.LimitBreak).As<LBStrategy>();
            if (DistanceFrom(bestLineTarget, 40f) && World.Party.LimitBreakLevel >= 1 && lb switch
            {
                LBStrategy.Any => lineTargets > 0,
                LBStrategy.Two => lineTargets > 1,
                LBStrategy.Three => lineTargets > 2,
                _ => false
            })
                QueueGCD(AID.AfflatusPurgationPvP, bestLineTarget, GCDPriority.Max);

            var (roleCondition, roleAction, roleTarget) = strategy.Option(Track.RoleActions).As<RoleActionStrategy>() switch
            {
                RoleActionStrategy.Haelan => (HasStatus(SID.HaelanEquippedPvP) && MP >= 2000 && Player.PendingHPRatio < 0.7f, AID.HaelanPvP, Player),
                RoleActionStrategy.Stoneskin2 => (HasStatus(SID.StoneskinEquippedPvP) && IsReady(AID.StoneskinIIPvP) && (Player.PendingHPRatio < 0.8f || EnemiesTargetingPlayer >= 2), AID.StoneskinIIPvP, Player),
                RoleActionStrategy.Diabrosis => (In25y(bestSeraphStrikeTarget) && HasStatus(SID.DiabrosisEquippedPvP) && IsReady(AID.DiabrosisPvP), AID.DiabrosisPvP, bestSeraphStrikeTarget),
                _ => (false, AID.None, null)
            };
            if (roleCondition)
                QueueGCD(roleAction, roleTarget, GCDPriority.Critical);

            var debuffsUp = Utils.MaxAll(
                StatusDetails(Player, ClassShared.SID.StunPvP, Player.InstanceID, 5).Left,
                StatusDetails(Player, ClassShared.SID.HeavyPvP, Player.InstanceID, 5).Left,
                StatusDetails(Player, ClassShared.SID.BindPvP, Player.InstanceID, 5).Left,
                StatusDetails(Player, ClassShared.SID.SilencePvP, Player.InstanceID, 5).Left,
                StatusDetails(Player, ClassShared.SID.DeepFreezePvP, Player.InstanceID, 5).Left,
                StatusDetails(Player, SID.MiracleOfNaturePvP, Player.InstanceID, 5).Left);

            //self only
            //TODO: add party stuff? 
            if (IsReady(AID.AquaveilPvP) && strategy.Option(Track.Aquaveil).As<AquaveilStrategy>() switch
            {
                AquaveilStrategy.Auto => Player.PendingHPRatio < 1.0f && EnemiesTargetingPlayer >= 2,
                AquaveilStrategy.Two => EnemiesTargetingPlayer >= 2,
                AquaveilStrategy.Three => EnemiesTargetingPlayer >= 3,
                AquaveilStrategy.Four => EnemiesTargetingPlayer >= 4,
                AquaveilStrategy.LessThanFull => Player.PendingHPRatio < 1.0f,
                AquaveilStrategy.LessThan75 => Player.PendingHPRatio < 0.75f,
                AquaveilStrategy.LessThan50 => Player.PendingHPRatio < 0.5f,
                AquaveilStrategy.DebuffOnly => debuffsUp > 0.5f,
                _ => false
            })
                QueueGCD(AID.AquaveilPvP, Player, GCDPriority.VeryHigh + 1);

            var healtarget = strategy.Option(Track.CureTarget).As<CureTargetStrategy>() switch
            {
                CureTargetStrategy.Self => Player,
                CureTargetStrategy.Party => auto ? World.Party.WithoutSlot(excludeNPCs: true).Exclude(Player).Where(a => a.HPMP.CurHP != a.HPMP.MaxHP).OrderBy(a => a.PendingHPRatio).FirstOrDefault() : mainTarget,
                CureTargetStrategy.SelfOrParty => auto ? World.Party.WithoutSlot(excludeNPCs: true).Where(a => a.HPMP.CurHP != a.HPMP.MaxHP).OrderBy(a => a.PendingHPRatio).FirstOrDefault() : mainTarget ?? Player,
                _ => null
            };
            if (DistanceFrom(healtarget, 30f) && (Cooldown(AID.CureIIPvP) < 12.6f || HasStatus(SID.CureIIIReadyPvP)) && strategy.Option(Track.Cure).As<CureStrategy>() switch
            {
                CureStrategy.Eighty => healtarget?.PendingHPRatio < 0.8f && healtarget.HPMP.CurHP != healtarget.HPMP.MaxHP,
                CureStrategy.Seventy => healtarget?.PendingHPRatio < 0.7f && healtarget.HPMP.CurHP != healtarget.HPMP.MaxHP,
                CureStrategy.Sixty => healtarget?.PendingHPRatio < 0.6f && healtarget.HPMP.CurHP != healtarget.HPMP.MaxHP,
                CureStrategy.Fifty => healtarget?.PendingHPRatio < 0.5f && healtarget.HPMP.CurHP != healtarget.HPMP.MaxHP,
                CureStrategy.Fourty => healtarget?.PendingHPRatio < 0.4f && healtarget.HPMP.CurHP != healtarget.HPMP.MaxHP,
                _ => false
            })
                QueueGCD(HasStatus(SID.CureIIIReadyPvP) ? AID.CureIIIPvP : AID.CureIIPvP, healtarget, GCDPriority.VeryHigh);

            if (IsReady(AID.MiracleOfNaturePvP) &&
                In10y(mainTarget) &&
                mainTarget?.NameID == 0 && //doesn't work on NPCs or striking dummies
                mainTarget?.MountId == 0 && //doesn't work on mounted players
                mainTarget?.FindStatus(GNB.SID.RelentlessRushPvP) == null && //doesn't work on Relentless Rush
                mainTarget?.FindStatus(3162) == null && //doesn't work on Honing Dance
                mainTarget?.FindStatus(3039) == null && //don't use on invulnerable DRKs
                mainTarget?.FindStatus(1302) == null && //don't use on invulnerable PLDs
                mainTarget?.FindStatus(1301) == null && mainTarget?.FindStatus(1300) == null && //don't use on any enemies with PLD:Cover
                mainTarget?.FindStatus(1978) == null && //don't use on any tanks with Rampart active
                mainTarget?.FindStatus(ClassShared.SID.GuardPvP) == null && //don't use on any enemies with Guard active
                strategy.Option(Track.MiracleOfNature).As<CommonStrategy>() == CommonStrategy.Allow)
                QueueGCD(AID.MiracleOfNaturePvP, mainTarget, GCDPriority.Average);

            if (IsReady(AID.SeraphStrikePvP) && strategy.Option(Track.SeraphStrike).As<SeraphStrategy>() switch
            {
                SeraphStrategy.Five => In5y(bestSeraphStrikeTarget),
                SeraphStrategy.Ten => In10y(bestSeraphStrikeTarget),
                SeraphStrategy.Fifteen => In15y(bestSeraphStrikeTarget),
                SeraphStrategy.Twenty => In20y(bestSeraphStrikeTarget),
                _ => false
            })
                QueueGCD(AID.SeraphStrikePvP, bestSeraphStrikeTarget, GCDPriority.Average);

            if (In25y(mainTarget))
            {
                if (IsReady(AID.AfflatusMiseryPvP) && strategy.Option(Track.AfflatusMisery).As<CommonStrategy>() == CommonStrategy.Allow)
                    QueueGCD(AID.AfflatusMiseryPvP, bestSplashTarget, GCDPriority.Average);

                QueueGCD(HasStatus(SID.SacredSightPvP) ? AID.GlareIVPvP : AID.GlareIIIPvP, HasStatus(SID.SacredSightPvP) ? bestSplashTarget : mainTarget, GCDPriority.Low);
            }
        }
    }
}
