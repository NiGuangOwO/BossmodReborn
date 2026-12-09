using BossMod.GNB;
using FFXIVClientStructs.FFXIV.Client.Game.Gauge;
using static BossMod.AIHints;

namespace BossMod.Autorotation.akechi;

public sealed class AkechiGNBPvP(RotationModuleManager manager, Actor player) : AkechiTools<AID, TraitID>(manager, player)
{
    public enum Track { Targeting, RoleActions, LimitBreak, TerminalTrigger, Corundum, RoughDivide, Zone, GnashingFang, FatedCircle }
    public enum TargetingStrategy { Auto, FocusTargetsTarget, Manual }
    public enum RoleActionStrategy { Forbid, Rampage, Rampart, FullSwing }
    public enum LBStrategy { Allow, Forbid }
    public enum TriggerStrategy { Five, Four, Three, Two, One, Forbid }
    public enum CorundumStrategy { Auto, Two, Three, Four, Eighty, Seventy, Sixty, Fifty, Fourty, Thirty, Forbid }
    public enum DivideStrategy { Auto, AutoMelee, Forbid }
    public enum ZoneStrategy { Buff, HalfHPP, BuffOrHalfHPP, BuffAndHalfHPP, ASAP, Forbid }
    public enum CommonStrategy { Buff, ASAP, Forbid }

    public static RotationModuleDefinition Definition()
    {
        var res = new RotationModuleDefinition("Akechi GNB (PvP)", "PvP 循环模块", "PvP", "Akechi", RotationModuleQuality.Basic, BitMask.Build((int)Class.GNB), 100, 30, PvP: PvPCompatibility.PvPOnly);
        res.Define(Track.Targeting).As<TargetingStrategy>("Targeting", "目标选择", 300)
            .AddOption(TargetingStrategy.Auto, "自动选择最佳目标")
            .AddOption(TargetingStrategy.FocusTargetsTarget, "优先选择焦点目标的目标。焦点为空或是敌方时自动选择最佳目标")
            .AddOption(TargetingStrategy.Manual, "手动选择目标");

        res.Define(Track.RoleActions).As<RoleActionStrategy>("Role Actions", "职能技能", 300)
            .AddOption(RoleActionStrategy.Forbid, "禁用所有职能技能")
            .AddOption(RoleActionStrategy.Rampage, "暴怒可用且附近有目标时使用")
            .AddOption(RoleActionStrategy.Rampart, "铁壁可用时使用")
            .AddOption(RoleActionStrategy.FullSwing, "全力挥打可用时使用")
            .AddAssociatedActions(AID.RampagePvP, AID.RampartPvP, AID.FullSwingPvP);

        res.Define(Track.LimitBreak).As<LBStrategy>("Limit Break", "LB", 300)
            .AddOption(LBStrategy.Allow, "附近有敌人时自动使用 LB 连续剑")
            .AddOption(LBStrategy.Forbid, "禁用 LB 连续剑");

        res.Define(Track.TerminalTrigger).As<TriggerStrategy>("Terminal Trigger", "终结击", 300)
            .AddOption(TriggerStrategy.Five, "目标有 5 层连续剑伤时使用")
            .AddOption(TriggerStrategy.Four, "目标至少有 4 层连续剑伤时使用")
            .AddOption(TriggerStrategy.Three, "目标至少有 3 层连续剑伤时使用")
            .AddOption(TriggerStrategy.Two, "目标至少有 2 层连续剑伤时使用")
            .AddOption(TriggerStrategy.One, "目标至少有 1 层连续剑伤时使用")
            .AddOption(TriggerStrategy.Forbid, "持续时间结束时自动触发终结击")
            .AddAssociatedActions(AID.TerminalTriggerPvP);

        res.Define(Track.Corundum).As<CorundumStrategy>("Heart of Corundum", "刚玉之心", 300)
            .AddOption(CorundumStrategy.Auto, "HP 低于 80% 或被至少 2 个敌人选中时自动使用")
            .AddOption(CorundumStrategy.Two, "HP 未满且被至少 2 个敌人选中时使用")
            .AddOption(CorundumStrategy.Three, "HP 未满且被至少 3 个敌人选中时使用")
            .AddOption(CorundumStrategy.Four, "HP 未满且被至少 4 个敌人选中时使用")
            .AddOption(CorundumStrategy.Eighty, "HP 不高于 80% 时使用")
            .AddOption(CorundumStrategy.Seventy, "HP 不高于 70% 时使用")
            .AddOption(CorundumStrategy.Sixty, "HP 不高于 60% 时使用")
            .AddOption(CorundumStrategy.Fifty, "HP 不高于 50% 时使用")
            .AddOption(CorundumStrategy.Fourty, "HP 不高于 40% 时使用")
            .AddOption(CorundumStrategy.Thirty, "HP 不高于 30% 时使用")
            .AddOption(CorundumStrategy.Forbid, "禁用刚玉之心")
            .AddAssociatedActions(AID.HeartOfCorundumPvP);

        res.Define(Track.RoughDivide).As<DivideStrategy>("Rough Divide", "粗分斩", 300)
            .AddOption(DivideStrategy.Auto, "无情未生效时自动使用")
            .AddOption(DivideStrategy.AutoMelee, "仅在近战范围内且无情未生效时使用")
            .AddOption(DivideStrategy.Forbid, "禁用粗分斩")
            .AddAssociatedActions(AID.RoughDividePvP);

        res.Define(Track.Zone).As<ZoneStrategy>("Blasting Zone", "爆破领域", 300)
            .AddOption(ZoneStrategy.Buff, "仅在无情期间使用，无视目标 HP 百分比")
            .AddOption(ZoneStrategy.HalfHPP, "目标 HP 低于 50% 时使用，无视无情是否生效")
            .AddOption(ZoneStrategy.BuffOrHalfHPP, "无情生效或目标 HP 低于 50% 时使用")
            .AddOption(ZoneStrategy.BuffAndHalfHPP, "无情生效且目标 HP 低于 50% 时使用")
            .AddOption(ZoneStrategy.ASAP, "尽快使用，无视无情和目标 HP 百分比")
            .AddOption(ZoneStrategy.Forbid, "禁用爆破领域")
            .AddAssociatedActions(AID.BlastingZonePvP);

        res.Define(Track.GnashingFang).As<CommonStrategy>("Gnashing Fang", "烈牙", 300)
            .AddOption(CommonStrategy.Buff, "在无情期间尽快使用")
            .AddOption(CommonStrategy.ASAP, "尽快使用，无视无情是否生效")
            .AddOption(CommonStrategy.Forbid, "禁用烈牙")
            .AddAssociatedActions(AID.GnashingFangPvP);

        res.Define(Track.FatedCircle).As<CommonStrategy>("Fated Circle", "命运之环", 300)
            .AddOption(CommonStrategy.Buff, "在无情期间尽快使用")
            .AddOption(CommonStrategy.ASAP, "尽快使用，无视无情是否生效")
            .AddOption(CommonStrategy.Forbid, "禁用命运之环")
            .AddAssociatedActions(AID.FatedCirclePvP);

        return res;
    }

    private void ExecuteCommons(AID action, StrategyValues.OptionRef track, Actor? primaryTarget)
    {
        if (ActionReady(action) && track.As<CommonStrategy>() switch
        {
            CommonStrategy.Buff => HasStatus(SID.NoMercy),
            CommonStrategy.ASAP => true,
            _ => false
        })
            QueueGCD(action, primaryTarget, GCDPriority.High);
    }

    public override void Execution(StrategyValues strategy, Enemy? primaryTarget)
    {
        if (Player.IsDeadOrDestroyed || Player.MountId != 0 || Player.FindStatus(ClassShared.SID.GuardPvP) != null)
            return;

        var strat = strategy.Option(Track.Targeting).As<TargetingStrategy>();
        var auto = strat == TargetingStrategy.Auto;
        var focus = strat == TargetingStrategy.FocusTargetsTarget;
        var mainTarget = primaryTarget?.Actor;
        var gauge = World.Client.GetGauge<GunbreakerGauge>();
        var GunStep = gauge.AmmoComboStep;
        var hasNM = HasStatus(SID.NoMercyPvP);
        var targetsOk = Hints.NumPriorityTargetsInAOECircle(Player.Position, 6) > 0;
        var rangeOk = Player.DistanceToHitbox(mainTarget) <= 5.99f;

        if (auto)
        {
            GetPvPTarget(5, false);
        }
        if (focus)
        {
            GetPvPTarget(5, true);
        }

        if (ActionReady(AID.HeartOfCorundumPvP) && strategy.Option(Track.Corundum).As<CorundumStrategy>() switch
        {
            CorundumStrategy.Auto => (Player.PendingHPRatio is <= 0.8f and not 0.0f && EnemiesTargetingPlayer >= 2) || Player.PendingHPRatio is < 0.5f and not 0.0f,
            CorundumStrategy.Two => Player.PendingHPRatio is < 1.0f and not 0.0f && EnemiesTargetingPlayer >= 2,
            CorundumStrategy.Three => Player.PendingHPRatio is < 1.0f and not 0.0f && EnemiesTargetingPlayer >= 3,
            CorundumStrategy.Four => Player.PendingHPRatio is < 1.0f and not 0.0f && EnemiesTargetingPlayer >= 4,
            CorundumStrategy.Eighty => Player.PendingHPRatio is <= 0.8f and not 0.0f,
            CorundumStrategy.Seventy => Player.PendingHPRatio is <= 0.7f and not 0.0f,
            CorundumStrategy.Sixty => Player.PendingHPRatio is <= 0.6f and not 0.0f,
            CorundumStrategy.Fifty => Player.PendingHPRatio is <= 0.5f and not 0.0f,
            CorundumStrategy.Fourty => Player.PendingHPRatio is <= 0.4f and not 0.0f,
            CorundumStrategy.Thirty => Player.PendingHPRatio is <= 0.3f and not 0.0f,
            _ => false
        })
            QueueGCD(AID.HeartOfCorundumPvP, Player, GCDPriority.Max);

        var (roleCondition, roleAction, roleTarget) = strategy.Option(Track.RoleActions).As<RoleActionStrategy>() switch
        {
            RoleActionStrategy.Rampage => (HasStatus(SID.RampageEquippedPvP) && ActionReady(AID.RampagePvP) && Hints.AnyPriorityTarget(h => h.Actor.IsDeadOrDestroyed && !h.Actor.IsFriendlyNPC && !h.Actor.IsAlly && h.Actor.DistanceToHitbox(Player) <= 10) && In10y(mainTarget), AID.RampagePvP, Player),
            RoleActionStrategy.Rampart => (HasStatus(SID.RampartEquippedPvP) && ActionReady(AID.RampartPvP) && ((Player.PendingHPRatio is < 1.0f and not 0.0f && EnemiesTargetingPlayer >= 2) || Player.PendingHPRatio is < 0.5f and not 0.0f), AID.RampartPvP, Player),
            RoleActionStrategy.FullSwing => (HasStatus(SID.FullSwingEquippedPvP) && ActionReady(AID.FullSwingPvP) && In5y(mainTarget), AID.FullSwingPvP, mainTarget),
            _ => (false, AID.None, null)
        };
        if (roleCondition)
            QueueGCD(roleAction, roleTarget, GCDPriority.VeryHigh + 1);

        if (World.Party.LimitBreakLevel >= 1 && rangeOk && targetsOk && strategy.Option(Track.LimitBreak).As<LBStrategy>() == LBStrategy.Allow)
            QueueGCD(AID.RelentlessRushPvP, Player, GCDPriority.VeryHigh + 1);

        var stacks = Stacks(SID.RelentlessShrapnelPvP, on: mainTarget);
        if (HasStatus(SID.RelentlessRushPvP) && rangeOk && targetsOk && strategy.Option(Track.TerminalTrigger).As<TriggerStrategy>() switch
        {
            TriggerStrategy.Five => stacks >= 5,
            TriggerStrategy.Four => stacks >= 4,
            TriggerStrategy.Three => stacks >= 3,
            TriggerStrategy.Two => stacks >= 2,
            TriggerStrategy.One => stacks >= 1,
            _ => false
        })
            QueueGCD(AID.TerminalTriggerPvP, Player, GCDPriority.VeryHigh);

        if (Cooldown(AID.RoughDividePvP) < 14.6f && strategy.Option(Track.RoughDivide).As<DivideStrategy>() switch
        {
            DivideStrategy.Auto => !hasNM,
            DivideStrategy.AutoMelee => !hasNM && In5y(mainTarget),
            _ => false
        })
            QueueOGCD(AID.RoughDividePvP, mainTarget, Cooldown(AID.RoughDividePvP) < 0.6f ? OGCDPriority.High + 2001 : OGCDPriority.High);

        if (In5y(mainTarget) && HasLOS(mainTarget))
        {
            ExecuteCommons(AID.GnashingFangPvP, strategy.Option(Track.GnashingFang), mainTarget);
            ExecuteCommons(AID.FatedCirclePvP, strategy.Option(Track.GnashingFang), mainTarget);

            if (ActionReady(AID.BlastingZonePvP) && strategy.Option(Track.Zone).As<ZoneStrategy>() switch
            {
                ZoneStrategy.Buff => hasNM,
                ZoneStrategy.HalfHPP => mainTarget?.PendingHPRatio < 0.5f,
                ZoneStrategy.BuffOrHalfHPP => hasNM || mainTarget?.PendingHPRatio < 0.5f,
                ZoneStrategy.BuffAndHalfHPP => hasNM && mainTarget?.PendingHPRatio < 0.5f,
                ZoneStrategy.ASAP => true,
                _ => false
            })
                QueueOGCD(AID.BlastingZonePvP, mainTarget, OGCDPriority.High - 1);

            var (gunCondition, gunAction, gunPriority) = gauge.AmmoComboStep switch
            {
                0 => (GunStep == 0, ComboLastMove switch
                {
                    AID.SolidBarrelPvP => AID.BurstStrikePvP,
                    AID.BrutalShellPvP => AID.SolidBarrelPvP,
                    AID.KeenEdgePvP => AID.BrutalShellPvP,
                    _ => AID.KeenEdgePvP,
                }, GCDPriority.Low),
                1 => (GunStep == 1, AID.SavageClawPvP, GCDPriority.BelowAverage),
                2 => (GunStep == 2, AID.WickedTalonPvP, GCDPriority.BelowAverage),
                _ => (false, AID.None, GCDPriority.None)
            };
            if (gunCondition)
                QueueGCD(gunAction, mainTarget, gunPriority);

            foreach (var (status, action) in new[]
            {
                (SID.ReadyToRazePvP,  AID.FatedBrandPvP),
                (SID.ReadyToBlastPvP, AID.HypervelocityPvP),
                (SID.ReadyToRipPvP,   AID.JugularRipPvP),
                (SID.ReadyToTearPvP,  AID.AbdomenTearPvP),
                (SID.ReadyToGougePvP, AID.EyeGougePvP),
            })
            {
                if (HasStatus(status))
                    QueueOGCD(action, mainTarget, ChangePriority(highPrio: (int)OGCDPriority.High, convert: true));
            }
        }
    }
}
