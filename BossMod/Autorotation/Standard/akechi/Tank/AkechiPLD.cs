using BossMod.PLD;
using FFXIVClientStructs.FFXIV.Client.Game.Gauge;
using static BossMod.AIHints;

namespace BossMod.Autorotation.akechi;

public sealed class AkechiPLD(RotationModuleManager manager, Actor player) : AkechiTools<AID, TraitID>(manager, player)
{
    public enum Track { AOE = SharedTrack.Count, Atonement, BladeCombo, FightOrFlight, Requiescat, GoringBlade, Holy, Dash, Ranged, SpiritsWithin, CircleOfScorn, BladeOfHonor }
    public enum AOEStrategy { AutoFinish, ForceSTFinish, ForceAOEFinish, AutoBreak, ForceSTBreak, ForceAOEBreak }
    public enum AtonementStrategy { Automatic, Delay }
    public enum BladeComboStrategy { Automatic, Delay }
    public enum GoringBladeStrategy { Automatic, Late, Force, Delay }
    public enum HolyStrategy { Automatic, Early, Late, VeryLate, OnlySpirit, OnlyCircle, ForceSpirit, ForceCircle, Delay }
    public enum DashStrategy { Automatic, GapClose, GapClose5, GapClose10, GapCloseOpener, Opener, OvercapSafe, OvercapUnsafe, Force, Delay }
    public enum BuffsStrategy { Automatic, Together, Force, ForceWeave, Delay }
    public enum RangedStrategy { Automatic, OpenerRangedCast, OpenerCast, RangedCast, RangedCastStationary, OpenerRanged, Opener, Ranged, Force, Forbid }

    public static RotationModuleDefinition Definition()
    {
        var res = new RotationModuleDefinition("Akechi PLD", "标准循环模块", "标准循环 (Akechi)|坦克", "Akechi", RotationModuleQuality.Good, BitMask.Build((int)Class.GLA, (int)Class.PLD), 100);

        res.DefineTargeting();
        res.DefineHold();
        res.DefinePotion(ActionDefinitions.IDPotionStr);

        res.Define(Track.AOE).As<AOEStrategy>("ST/AOE", "单体与 AOE 循环", 300)
            .AddOption(AOEStrategy.AutoFinish, "根据附近目标自动选择最佳循环，尽可能打完当前连击")
            .AddOption(AOEStrategy.ForceSTFinish, "无视目标数量，强制使用单体循环，尽可能打完当前连击")
            .AddOption(AOEStrategy.ForceAOEFinish, "无视目标数量，强制使用 AOE 循环，尽可能打完当前连击")
            .AddOption(AOEStrategy.AutoBreak, "根据附近目标自动选择最佳循环，必要时打断当前连击")
            .AddOption(AOEStrategy.ForceSTBreak, "无视目标数量，强制使用单体循环，必要时打断当前连击")
            .AddOption(AOEStrategy.ForceAOEBreak, "无视目标数量，强制使用 AOE 循环，必要时打断当前连击")
            .AddAssociatedActions(AID.FastBlade, AID.RiotBlade, AID.RageOfHalone, AID.RoyalAuthority, AID.Prominence, AID.TotalEclipse);

        res.Define(Track.Atonement).As<AtonementStrategy>("Atones", "赎罪剑连击", 155)
            .AddOption(AtonementStrategy.Automatic, "自动打完赎罪剑连击，战逃反应即将开始时暂缓；战逃反应已禁用时照常使用")
            .AddOption(AtonementStrategy.Delay, "禁用赎罪剑连击", 0, 0, ActionTargets.None, 60)
            .AddAssociatedActions(AID.Atonement, AID.Supplication, AID.Sepulchre);

        res.Define(Track.BladeCombo).As<BladeComboStrategy>("Blades", "悔罪与圣剑连击", 160)
            .AddOption(BladeComboStrategy.Automatic, "自动打完整套圣剑连击，无法使用圣剑时选择最合适的神圣魔法")
            .AddOption(BladeComboStrategy.Delay, "禁用悔罪和圣剑连击", 0, 0, ActionTargets.None, 80)
            .AddAssociatedActions(AID.Confiteor, AID.BladeOfFaith, AID.BladeOfTruth, AID.BladeOfValor);

        res.Define(Track.FightOrFlight).As<BuffsStrategy>("FoF", "战逃反应", 170)
            .AddOption(BuffsStrategy.Automatic, "自动使用战逃反应，转好就用")
            .AddOption(BuffsStrategy.Together, "将战逃反应和安魂祈祷一起使用，时间错开时尝试延后战逃反应", 60, 20, ActionTargets.Self, 2)
            .AddOption(BuffsStrategy.Force, "战逃反应可用时强制使用", 60, 20, ActionTargets.Self, 2)
            .AddOption(BuffsStrategy.ForceWeave, "战逃反应可用时在下一次可插能力技时强制使用", 60, 20, ActionTargets.Self, 2)
            .AddOption(BuffsStrategy.Delay, "禁用战逃反应", 0, 0, ActionTargets.None, 2)
            .AddAssociatedActions(AID.FightOrFlight);

        res.Define(Track.Requiescat).As<BuffsStrategy>("Req.", "安魂祈祷", 165)
            .AddOption(BuffsStrategy.Automatic, "自动使用安魂祈祷，转好就用")
            .AddOption(BuffsStrategy.Together, "将安魂祈祷和战逃反应一起使用，时间错开时尝试延后安魂祈祷", 60, 20, ActionTargets.Self, 68)
            .AddOption(BuffsStrategy.Force, "安魂祈祷可用时强制使用", 60, 20, ActionTargets.Self, 68)
            .AddOption(BuffsStrategy.ForceWeave, "安魂祈祷可用时在下一次可插能力技时强制使用", 60, 20, ActionTargets.Self, 68)
            .AddOption(BuffsStrategy.Delay, "禁用安魂祈祷", 0, 0, ActionTargets.None, 68)
            .AddAssociatedActions(AID.Requiescat, AID.Imperator);

        res.Define(Track.GoringBlade).As<GoringBladeStrategy>("GB", "沥血剑", 135)
            .AddOption(GoringBladeStrategy.Automatic, "在爆发期尽快使用沥血剑")
            .AddOption(GoringBladeStrategy.Late, "爆发期用完安魂祈祷层数后使用沥血剑，触发即将到期时提前使用", 0, 0, ActionTargets.Hostile, 68)
            .AddOption(GoringBladeStrategy.Force, "沥血剑可用时强制使用", 0, 0, ActionTargets.Hostile, 54)
            .AddOption(GoringBladeStrategy.Delay, "禁用沥血剑", 0, 0, ActionTargets.None, 54)
            .AddAssociatedActions(AID.GoringBlade);

        res.Define(Track.Holy).As<HolyStrategy>("Holy", "圣灵／圣环", 150)
            .AddOption(HolyStrategy.Automatic, "根据目标选择最合适的神圣魔法")
            .AddOption(HolyStrategy.Early, "尽快使用最合适的神圣魔法", 0, 0, ActionTargets.Hostile, 68)
            .AddOption(HolyStrategy.Late, "赎罪剑连击完成后或无其他技能可用时，选择最合适的神圣魔法", 0, 0, ActionTargets.Hostile, 68)
            .AddOption(HolyStrategy.VeryLate, "尽可能晚地使用最合适的神圣魔法，留到下次赎罪剑之前", 0, 0, ActionTargets.Hostile, 68)
            .AddOption(HolyStrategy.OnlySpirit, "神圣魔法只选圣灵", 0, 0, ActionTargets.Hostile, 64)
            .AddOption(HolyStrategy.OnlyCircle, "神圣魔法只选圣环", 0, 0, ActionTargets.Hostile, 72)
            .AddOption(HolyStrategy.ForceSpirit, "圣灵可用时强制使用，无视强化状态", 0, 0, ActionTargets.Hostile, 64)
            .AddOption(HolyStrategy.ForceCircle, "圣环可用时强制使用，无视强化状态", 0, 0, ActionTargets.Hostile, 72)
            .AddOption(HolyStrategy.Delay, "禁用所有神圣魔法", 0, 0, ActionTargets.None, 64)
            .AddAssociatedActions(AID.HolySpirit, AID.HolyCircle);

        res.Define(Track.Dash).As<DashStrategy>("Dash", "调停", 95)
            .AddOption(DashStrategy.Automatic, "仅静止且在近战范围内时，在爆发期用完两层调停")
            .AddOption(DashStrategy.GapClose, "超出近战范围时自动使用调停接近目标", 30, 0, ActionTargets.Hostile, 66)
            .AddOption(DashStrategy.GapClose5, "距离超过 5 码时自动使用调停接近目标", 30, 0, ActionTargets.Hostile, 66)
            .AddOption(DashStrategy.GapClose10, "距离超过 10 码时自动使用调停接近目标", 30, 0, ActionTargets.Hostile, 66)
            .AddOption(DashStrategy.GapCloseOpener, "开战时若超出近战范围，自动用调停接近目标", 30, 0, ActionTargets.Hostile, 66)
            .AddOption(DashStrategy.Opener, "开战时自动使用调停，无视距离", 30, 0, ActionTargets.Hostile, 66)
            .AddOption(DashStrategy.OvercapSafe, "充能即将溢出时自动使用调停，仅限静止且在近战范围内", 30, 0, ActionTargets.Hostile, 66)
            .AddOption(DashStrategy.OvercapUnsafe, "充能即将溢出时强制使用调停，无视其他条件（可能有风险）", 30, 0, ActionTargets.Hostile, 66)
            .AddOption(DashStrategy.Force, "强制使用调停", 30, 0, ActionTargets.Hostile, 66)
            .AddOption(DashStrategy.Delay, "禁用调停", 0, 0, ActionTargets.None, 66)
            .AddAssociatedActions(AID.Intervene);

        res.Define(Track.Ranged).As<RangedStrategy>("Ranged", "远程攻击选项", 100)
            .AddOption(RangedStrategy.Automatic, "超出近战范围时优先使用圣灵，无法使用时改用投盾")
            .AddOption(RangedStrategy.OpenerRangedCast, "开战时若超出近战范围，自动使用圣灵，可回退为投盾", 0, 0, ActionTargets.Hostile, 64)
            .AddOption(RangedStrategy.OpenerCast, "开战时自动使用圣灵，无视距离，可回退为投盾", 0, 0, ActionTargets.Hostile, 64)
            .AddOption(RangedStrategy.RangedCast, "超出近战范围时自动用圣灵远程攻击，可回退为投盾", 0, 0, ActionTargets.Hostile, 64)
            .AddOption(RangedStrategy.RangedCastStationary, "静止且超出近战范围时自动用圣灵远程攻击，可回退为投盾", 0, 0, ActionTargets.Hostile, 64)
            .AddOption(RangedStrategy.OpenerRanged, "开战时若超出近战范围，自动使用投盾", 0, 0, ActionTargets.Hostile, 15)
            .AddOption(RangedStrategy.Opener, "开战时自动使用投盾，无视距离", 0, 0, ActionTargets.Hostile, 15)
            .AddOption(RangedStrategy.Ranged, "超出近战范围时自动使用投盾远程攻击", 0, 0, ActionTargets.Hostile, 15)
            .AddOption(RangedStrategy.Force, "强制使用投盾", 0, 0, ActionTargets.Hostile, 15)
            .AddOption(RangedStrategy.Forbid, "禁用远程攻击", 0, 0, ActionTargets.Hostile, 15)
            .AddAssociatedActions(AID.ShieldLob, AID.HolySpirit);

        res.DefineOGCD(Track.SpiritsWithin, AID.SpiritsWithin, "SW", "深奥之灵", 145, 30, 0, ActionTargets.Hostile, 30).AddAssociatedActions(AID.SpiritsWithin, AID.Expiacion);
        res.DefineOGCD(Track.CircleOfScorn, AID.CircleOfScorn, "CoS", "厄运流转", 140, 30, 15, ActionTargets.Self, 50).AddAssociatedActions(AID.CircleOfScorn);
        res.DefineOGCD(Track.BladeOfHonor, AID.BladeOfHonor, "BoH", "荣耀之剑", 130, 0, 0, ActionTargets.Hostile, 100).AddAssociatedActions(AID.BladeOfHonor);

        return res;
    }

    private bool Opener;

    private PaladinGauge Gauge => World.Client.GetGauge<PaladinGauge>();
    private int BladeComboStep => Gauge.ConfiteorComboStep;
    private float FOFstatus => Status(SID.FightOrFlight, 30);
    private float FOFcd => Cooldown(AID.FightOrFlight);
    private float REQstatus => Status(SID.Requiescat, 30);
    private float GBstatus => Status(SID.GoringBladeReady, 30);
    private float DMstatus => Status(SID.DivineMight, 30);
    private float ATOstatus => Status(SID.AtonementReady, 30);
    private float SUPstatus => Status(SID.SupplicationReady, 30);
    private float SEPstatus => Status(SID.SepulchreReady, 30);
    private float CONFstatus => Status(SID.ConfiteorReady, 30);
    private float INTcd => Cooldown(AID.Intervene);
    private AID BestSpirits => Unlocked(AID.Expiacion) ? AID.Expiacion : AID.SpiritsWithin;
    private AID BestRequiescat => Unlocked(AID.Imperator) ? AID.Imperator : AID.Requiescat;
    private AID BestHolyCircle => Unlocked(AID.HolyCircle) ? AID.HolyCircle : AID.HolySpirit;
    private AID BestEnder => Unlocked(AID.RoyalAuthority) ? AID.RoyalAuthority : Unlocked(AID.RageOfHalone) ? AID.RageOfHalone : AID.FastBlade;

    private AID NextSTCombo(bool wantFinish = true) => LastComboAction switch
    {
        AID.RiotBlade => wantFinish && Unlocked(BestEnder) ? BestEnder : AID.FastBlade,
        AID.FastBlade => Unlocked(AID.RiotBlade) ? AID.RiotBlade : AID.FastBlade,
        AID.TotalEclipse => wantFinish && Unlocked(AID.Prominence) ? AID.Prominence : AID.FastBlade,
        _ => AID.FastBlade
    };
    private AID NextAOECombo(bool wantFinish) => LastComboAction switch
    {
        AID.TotalEclipse => wantFinish && Unlocked(AID.Prominence) ? AID.Prominence : AID.TotalEclipse,
        AID.RiotBlade => wantFinish && Unlocked(BestEnder) ? BestEnder : AID.TotalEclipse,
        AID.FastBlade => Unlocked(AID.RiotBlade) ? AID.RiotBlade : AID.TotalEclipse,
        _ => AID.TotalEclipse
    };
    private (bool, OGCDPriority) ShouldBuffUp(BuffsStrategy strategy, Actor? target, bool ready, bool together)
    {
        if (!ready)
            return (false, OGCDPriority.None);

        var minimal = InCombat(target) && MP >= 4000 && (Unlocked(AID.Imperator) ? In25y(target) : In3y(target));
        return strategy switch
        {
            BuffsStrategy.Automatic => (minimal && Opener, OGCDPriority.High),
            BuffsStrategy.Together => (minimal && together, OGCDPriority.High),
            BuffsStrategy.Force => (true, OGCDPriority.Forced),
            _ => (false, OGCDPriority.None)
        };
    }
    private bool ShouldUsePotion(StrategyValues strategy) => strategy.Potion() switch
    {
        PotionStrategy.AlignWithBuffs => Player.InCombat && FOFcd <= 4f,
        PotionStrategy.AlignWithRaidBuffs => Player.InCombat && (RaidBuffsIn <= 5000 || RaidBuffsLeft > 0),
        PotionStrategy.Immediate => true,
        _ => false
    };

    public override void Execution(StrategyValues strategy, Enemy? primaryTarget)
    {
        Opener = CombatTimer <= 10 ? LastComboAction == AID.RoyalAuthority : ComboTimer > 10;
        var bladesTarget = GetBestTarget(primaryTarget, 25, IsSplashTarget).Best?.Actor;
        var mainTarget = primaryTarget?.Actor;

        if (strategy.HoldEverything())
            return;

        GetNextTarget(strategy, ref primaryTarget, 3);
        GoalZoneCombined(strategy, 3, Hints.GoalAOECircle(5), AID.TotalEclipse, 3, maximumActionRange: 20);

        var aoe = strategy.Option(Track.AOE);
        var aoeStrat = aoe.As<AOEStrategy>();
        var forceAOE = aoeStrat is AOEStrategy.ForceAOEFinish or AOEStrategy.ForceAOEBreak;
        var wantAOE = TargetsInAOECircle(5f, 3) || forceAOE;
        var stTarget = SingleTargetChoice(mainTarget, aoe);
        var autoTarget = wantAOE ? Player : stTarget;
        var (aoeAction, aoeTarget) = aoeStrat switch
        {
            AOEStrategy.AutoFinish => (wantAOE ? NextAOECombo(true) : NextSTCombo(true), autoTarget),
            AOEStrategy.AutoBreak => (wantAOE ? NextAOECombo(false) : NextSTCombo(false), autoTarget),
            AOEStrategy.ForceSTFinish => (NextSTCombo(true), stTarget),
            AOEStrategy.ForceSTBreak => (NextSTCombo(false), stTarget),
            AOEStrategy.ForceAOEFinish => (NextAOECombo(true), Player),
            AOEStrategy.ForceAOEBreak => (NextAOECombo(false), Player),
            _ => (AID.None, null)
        };
        if (aoeTarget != null && (wantAOE ? In5y(stTarget) : In3y(stTarget)))
            QueueGCD(aoeAction, aoeTarget, GCDPriority.Low);

        var fof = strategy.Option(Track.FightOrFlight);
        var fofStrat = fof.As<BuffsStrategy>();
        if (!strategy.HoldAbilities())
        {
            if (!strategy.HoldCDs())
            {
                if (!strategy.HoldBuffs())
                {
                    var (fofCondition, fofPrio) = ShouldBuffUp(fofStrat, mainTarget, ActionReady(AID.FightOrFlight), Cooldown(BestRequiescat) < 1f);
                    if (fofCondition)
                        QueueOGCD(AID.FightOrFlight, Player, fofPrio + 1);

                    var req = strategy.Option(Track.Requiescat);
                    var reqStrat = req.As<BuffsStrategy>();
                    var reqTarget = Unlocked(AID.Imperator) ? AOETargetChoice(mainTarget, bladesTarget, req, strategy) : SingleTargetChoice(mainTarget, req);
                    var (reqCondition, reqPrio) = ShouldBuffUp(reqStrat, reqTarget, ActionReady(BestRequiescat), FOFcd > 55f);
                    if (reqCondition)
                        QueueOGCD(BestRequiescat, reqTarget, reqPrio);
                }

                var cos = strategy.Option(Track.CircleOfScorn);
                var cosStrat = cos.As<OGCDStrategy>();
                if (ShouldUseOGCD(cosStrat, mainTarget, ActionReady(AID.CircleOfScorn), In5y(mainTarget) && FOFcd > 12.5f))
                    QueueOGCD(AID.CircleOfScorn, Player, OGCDPrio(cosStrat, OGCDPriority.Average + 1));

                var sw = strategy.Option(Track.SpiritsWithin);
                var swStrat = sw.As<OGCDStrategy>();
                var swTarget = Unlocked(AID.Expiacion) ? AOETargetChoice(mainTarget, GetBestTarget(primaryTarget, 3, IsSplashTarget).Best?.Actor, sw, strategy) : SingleTargetChoice(mainTarget, sw);
                if (ShouldUseOGCD(swStrat, swTarget, ActionReady(BestSpirits), In3y(swTarget) && FOFcd > 12.5f))
                    QueueOGCD(BestSpirits, swTarget, OGCDPrio(swStrat, OGCDPriority.Average));

                var dash = strategy.Option(Track.Dash);
                var dashStrat = dash.As<DashStrategy>();
                var dashTarget = SingleTargetChoice(mainTarget, dash);
                var dashMinimum = dashTarget != null && INTcd < 30.6f;
                var (dashCondition, dashPrio) = dashStrat switch
                {
                    DashStrategy.Automatic => (!IsMoving && In3y(dashTarget) && HasStatus(SID.FightOrFlight), OGCDPriority.Low),
                    DashStrategy.Force => (true, OGCDPriority.Forced),
                    DashStrategy.GapClose => (!In3y(dashTarget), OGCDPriority.Low),
                    DashStrategy.GapClose5 => (!In5y(dashTarget), OGCDPriority.Low),
                    DashStrategy.GapClose10 => (!In10y(dashTarget), OGCDPriority.Low),
                    DashStrategy.GapCloseOpener => (IsFirstGCD && !In3y(dashTarget), OGCDPriority.Max),
                    DashStrategy.Opener => (IsFirstGCD, OGCDPriority.Max),
                    DashStrategy.OvercapSafe => (!IsMoving && In3y(dashTarget) && INTcd <= GCD, OGCDPriority.Max),
                    DashStrategy.OvercapUnsafe => (INTcd <= GCD, OGCDPriority.Max),
                    _ => (false, OGCDPriority.None)
                };
                if (dashMinimum && dashCondition)
                    QueueOGCD(AID.Intervene, dashTarget, dashPrio);
            }

            var boh = strategy.Option(Track.BladeOfHonor);
            var bohStrat = boh.As<OGCDStrategy>();
            var bohTarget = AOETargetChoice(mainTarget, bladesTarget, boh, strategy);
            if (ShouldUseOGCD(bohStrat, bohTarget, HasStatus(SID.BladeOfHonorReady)))
                QueueOGCD(AID.BladeOfHonor, bohTarget, OGCDPrio(bohStrat, OGCDPriority.Low));

            var gb = strategy.Option(Track.GoringBlade);
            var gbStrat = gb.As<GoringBladeStrategy>();
            var gbTarget = SingleTargetChoice(mainTarget, gb);
            var gbMinimum = gbTarget != null && In3y(gbTarget) && GBstatus > GCD;
            var (gbCondition, gbPrio) = gbStrat switch
            {
                GoringBladeStrategy.Automatic => (true, GCDPriority.High + 1),
                GoringBladeStrategy.Late => (REQstatus <= GCD && GBstatus is < 25f and not 0f, GCDPriority.High - 1),
                GoringBladeStrategy.Force => (true, GCDPriority.Forced),
                _ => (false, GCDPriority.None)
            };
            if (gbMinimum && gbCondition)
                QueueGCD(AID.GoringBlade, gbTarget, gbPrio);

            if (ShouldUsePotion(strategy))
                Hints.ActionsToExecute.Push(ActionDefinitions.IDPotionStr, Player, ActionQueue.Priority.High - 1);
        }
        var boftv = strategy.Option(Track.BladeCombo);
        var boftvStrat = boftv.As<BladeComboStrategy>();
        var boftvTarget = AOETargetChoice(mainTarget, bladesTarget, boftv, strategy);
        var boftvAction = BladeComboStep switch
        {
            3 => AID.BladeOfValor,
            2 => AID.BladeOfTruth,
            1 when Unlocked(AID.BladeOfFaith) => AID.BladeOfFaith,
            _ => CONFstatus > GCD ? AID.Confiteor : wantAOE ? BestHolyCircle : AID.HolySpirit
        };
        if (boftvStrat == BladeComboStrategy.Automatic && boftvTarget != null && In25y(boftvTarget) && REQstatus > GCD && BladeComboStep is 0 or 1 or 2 or 3 && MP >= 1000)
            QueueGCD(boftvAction, boftvTarget, GCDPriority.High);

        var buffActive = DMstatus > GCD || ATOstatus > GCD || SUPstatus > GCD || SEPstatus > GCD;
        var buffClose = DMstatus is < 3 and not 0 || ATOstatus is < 3 and not 0 || SUPstatus is < 3 and not 0 || SEPstatus is < 3 and not 0;
        var dmacSkipHold = (LastComboAction is AID.RiotBlade && FOFcd > GCD) || (buffActive && buffClose);
        var dmacHold = fofStrat != BuffsStrategy.Delay && !strategy.HoldBuffs() && buffActive && !dmacSkipHold &&
            ((LastComboAction is AID.RoyalAuthority ? !CanFitSkSGCD(FOFcd, 2) : LastComboAction is AID.FastBlade ? !CanFitSkSGCD(FOFcd, 1) : LastComboAction is AID.RiotBlade && !CanFitSkSGCD(FOFcd)) || dmacSkipHold);

        var atone = strategy.Option(Track.Atonement);
        var atoneTarget = SingleTargetChoice(mainTarget, atone);
        if (atone.As<AtonementStrategy>() == AtonementStrategy.Automatic && atoneTarget != null && In3y(atoneTarget) && !dmacHold && (ATOstatus > GCD || SUPstatus > GCD || SEPstatus > GCD))
            QueueGCD(SEPstatus > GCD ? AID.Sepulchre : SUPstatus > GCD ? AID.Supplication : AID.Atonement, atoneTarget, GCDPriority.Average);

        var dmh = strategy.Option(Track.Holy);
        var dmhStrat = dmh.As<HolyStrategy>();
        var useAOE = wantAOE || dmhStrat is HolyStrategy.OnlyCircle or HolyStrategy.ForceCircle;
        var dmhSingleTarget = SingleTargetChoice(mainTarget, dmh);
        var dmhTarget = useAOE ? Player : dmhSingleTarget;
        var hsReady = Unlocked(AID.HolySpirit) && MP >= 1000 && In25y(dmhSingleTarget);
        var hcReady = Unlocked(AID.HolyCircle) && MP >= 1000 && In5y(dmhSingleTarget);
        var dmhReady = dmhTarget != null && !dmacHold && DMstatus > GCD;
        var dmhsMinimum = dmhReady && hsReady;
        var dmhcMinimum = Unlocked(AID.HolyCircle) ? (dmhReady && hcReady) : dmhsMinimum;
        var dmhFirst = (fofStrat != BuffsStrategy.Delay && FOFstatus is > 0 and <= 2.5f && SUPstatus <= GCD && SEPstatus <= GCD) || DMstatus is > 0 and <= 2.5f;
        var bestCondition = useAOE ? dmhcMinimum : dmhsMinimum;
        var bestAction = useAOE ? BestHolyCircle : AID.HolySpirit;
        var bestPrio = dmhFirst ? GCDPriority.Average + 1 : GCDPriority.Average - 1;
        var (dmhCondition, dmhAction, dmhPrio) = dmhStrat switch
        {
            HolyStrategy.Automatic => (bestCondition, bestAction, bestPrio),
            HolyStrategy.Early => (bestCondition, bestAction, GCDPriority.Average + 1),
            HolyStrategy.Late => (bestCondition, bestAction, GCDPriority.Average - 1),
            HolyStrategy.VeryLate => (bestCondition && (LastComboAction is AID.RiotBlade or AID.TotalEclipse || DMstatus is > 0 and <= 3), bestAction, GCDPriority.Average + 1),
            HolyStrategy.OnlySpirit => (dmhsMinimum, AID.HolySpirit, bestPrio),
            HolyStrategy.OnlyCircle => (dmhcMinimum, AID.HolyCircle, bestPrio),
            HolyStrategy.ForceSpirit => (hsReady, AID.HolySpirit, GCDPriority.Low + 2),
            HolyStrategy.ForceCircle => (hcReady, AID.HolyCircle, GCDPriority.Low + 2),
            _ => (false, AID.None, GCDPriority.None)
        };
        if (dmhCondition)
            QueueGCD(dmhAction, dmhTarget, dmhPrio);

        var r = strategy.Option(Track.Ranged);
        var rStrat = r.As<RangedStrategy>();
        var rTarget = SingleTargetChoice(mainTarget, r);
        var away = wantAOE ? !In5y(rTarget) : !In3y(rTarget);
        var (rCondition, rAction, rPriority) = rStrat switch
        {
            RangedStrategy.Automatic => (rTarget != null && away, (IsMoving && DMstatus <= GCD) || (Unlocked(AID.HolySpirit) && MP < 1000) || !Unlocked(AID.HolySpirit) ? AID.ShieldLob : AID.HolySpirit, GCDPriority.Low + 1),
            RangedStrategy.OpenerRangedCast => (IsFirstGCD && away && !IsMoving, hsReady ? AID.HolySpirit : AID.ShieldLob, GCDPriority.Low + 1),
            RangedStrategy.OpenerCast => (IsFirstGCD && !IsMoving, hsReady ? AID.HolySpirit : AID.ShieldLob, GCDPriority.Low + 1),
            RangedStrategy.RangedCast => (away, hsReady ? AID.HolySpirit : AID.ShieldLob, GCDPriority.Low + 1),
            RangedStrategy.RangedCastStationary => (away && !IsMoving, hsReady ? AID.HolySpirit : AID.ShieldLob, GCDPriority.Low + 1),
            RangedStrategy.OpenerRanged => (IsFirstGCD && away, AID.ShieldLob, GCDPriority.Low + 1),
            RangedStrategy.Opener => (IsFirstGCD, AID.ShieldLob, GCDPriority.Low + 1),
            RangedStrategy.Ranged => (away, AID.ShieldLob, GCDPriority.Low + 1),
            RangedStrategy.Force => (true, AID.ShieldLob, GCDPriority.Low + 1),
            _ => (false, AID.None, GCDPriority.None)
        };
        if (rCondition)
            QueueGCD(rAction, rTarget, rPriority);
    }
}
