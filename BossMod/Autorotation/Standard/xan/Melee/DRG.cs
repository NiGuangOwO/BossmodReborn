using BossMod.Data;
using BossMod.DRG;
using FFXIVClientStructs.FFXIV.Client.Game.Gauge;
using static BossMod.AIHints;

namespace BossMod.Autorotation.xan;

public sealed class DRG(RotationModuleManager manager, Actor player) : Attackxan<AID, TraitID, DRG.Strategy>(manager, player, PotionType.Strength)
{
    public struct Strategy : IStrategyCommon
    {
        public Track<Targeting> Targeting;
        public Track<AOEStrategy> AOE;
        [Track(Action = AID.BattleLitany)]
        public Track<OffensiveStrategy> Buffs;

        [Track(UiPriority = -10, Actions = [AID.Jump, AID.HighJump, AID.MirageDive, AID.DragonfireDive, AID.Stardiver])]
        public Track<DiveStrategy> Dive;

        [Track("辅助武士：居合斩转好就用", UiPriority = -10, MinLevel = 100, Action = PhantomID.Iainuki)]
        public Track<EnabledByDefault> Iainuki;

        [Track("辅助武士：团辅期间使用扔钱（需要宝箱）", UiPriority = -10, MinLevel = 100, Action = PhantomID.Zeninage)]
        public Track<EnabledByDefault> Zeninage;

        [Track("猛枪", InternalName = "LC", Action = AID.LanceCharge)]
        public Track<LanceChargeStrategy> LanceCharge;

        [Track("高跳／幻象冲", Actions = [AID.Jump, AID.HighJump, AID.MirageDive])]
        public Track<HJMDStrategy> HJMD;

        [Track("暂停 GCD", Context = StrategyContext.Plan)]
        public Track<DelayStrategy> HoldGCD;

        [Track("锁血目标的输出策略")]
        public Track<FillerStrategy> Filler;

        readonly Targeting IStrategyCommon.Targeting => Targeting.Value;
        readonly AOEStrategy IStrategyCommon.AOE => AOE.Value;
    }

    public enum DiveStrategy
    {
        [Option("按标准循环使用跳跃技")]
        Allow,
        [Option("仅使用不会改变站位的跳跃技")]
        NoMove,
        [Option("仅使用不会停下移动的跳跃技，即幻象冲")]
        NoLock
    }

    public enum LanceChargeStrategy
    {
        [Option("龙枪生效后转好就用")]
        Automatic,
        [Option("禁用", Cooldown = 20)] // so plan UI shows how long it will last if we use it at the end of the window
        Delay,
        [Option("尽快使用", Effect = 20, Cooldown = 60)]
        Force
    }

    public enum HJMDStrategy
    {
        [Option("有增益或猛枪正在冷却时尽快使用", Targets = ActionTargets.Hostile)]
        AfterBuffs,
        [Option("尽快使用高跳，幻象冲留到爆发期", Effect = 15, Cooldown = 30, Targets = ActionTargets.Hostile)]
        HoldMD,
        [Option("两项均禁用")]
        Delay,
        [Option("尽快使用", Effect = 15, Cooldown = 30, Targets = ActionTargets.Hostile)]
        Force
    }

    public enum DelayStrategy
    {
        [Option("保持 GCD 运转")]
        None,
        [Option("暂停 GCD，直至当前规划条目结束", Cooldown = 30)] // so plan UI shows how long the combo timer will last
        Delay
    }

    public enum FillerStrategy
    {
        [Option("使用标准循环")]
        None,
        [Option("只用连击起手（直刺、龙眼雷电、死天枪、龙眼苍穹），让后续第一个非填充 GCD 获得自身增益")]
        ForceTT
    }

    public static RotationModuleDefinition Definition()
    {
        return new RotationModuleDefinition("xan DRG", "龙骑士", "标准循环 (xan)|近战", "xan", RotationModuleQuality.Basic, BitMask.Build(Class.DRG, Class.LNC), 100).WithStrategies<Strategy>();
    }

    public int Eyes;
    public int Focus;
    public float LotD;
    public float PowerSurge;
    public float LanceCharge;
    public float DiveReady;
    public float NastrondReady;
    public float LifeSurge;
    public float DraconianFire;
    public float DragonsFlight;
    public float StarcrossReady;
    public float EnhancedTalon;

    public float TargetDotLeft;

    public int NumAOETargets; // standard combo (10x4 rect)
    public int NumLongAOETargets; // GSK, nastrond (15x4 rect)
    public int NumDiveTargets; // dragonfire, stardiver, etc

    private Enemy? BestAOETarget;
    private Enemy? BestLongAOETarget;
    private Enemy? BestDiveTarget;

    public override void Exec(in Strategy strategy, Enemy? primaryTarget)
    {
        SelectPrimaryTarget(strategy, ref primaryTarget, 3);

        var gauge = World.Client.GetGauge<DragoonGauge>();

        Eyes = gauge.EyeCount;
        Focus = gauge.FirstmindsFocusCount;
        LotD = gauge.LotdTimer * 0.001f;

        PowerSurge = StatusLeft(SID.PowerSurge, 30);
        DiveReady = StatusLeft(SID.DiveReady);
        NastrondReady = StatusLeft(SID.NastrondReady);
        LifeSurge = StatusLeft(SID.LifeSurge, 5);
        LanceCharge = StatusLeft(SID.LanceCharge, 20);
        DraconianFire = StatusLeft(SID.DraconianFire);
        DragonsFlight = StatusLeft(SID.DragonsFlight);
        StarcrossReady = StatusLeft(SID.StarcrossReady);
        EnhancedTalon = StatusLeft(SID.EnhancedPiercingTalon);
        TargetDotLeft = Math.Max(
            StatusDetails(primaryTarget, SID.ChaosThrust, Player.InstanceID).Left,
            StatusDetails(primaryTarget, SID.ChaoticSpring, Player.InstanceID).Left
        );

        (BestAOETarget, NumAOETargets) = SelectTarget(strategy, primaryTarget, 10, (primary, other) => TargetInAOERect(other, Player.Position, Player.DirectionTo(primary), 10, 2));
        (BestLongAOETarget, NumLongAOETargets) = SelectTarget(strategy, primaryTarget, 15, (primary, other) => TargetInAOERect(other, Player.Position, Player.DirectionTo(primary), 15, 2));
        (BestDiveTarget, NumDiveTargets) = SelectTarget(strategy, primaryTarget, 20, IsSplashTarget);

        var pos = GetPositional(strategy, primaryTarget);
        UpdatePositionals(primaryTarget, ref pos);

        var gcdDelay = strategy.HoldGCD.Value == DelayStrategy.Delay ? strategy.HoldGCD.ExpireIn : 0;

        if (CountdownRemaining > 0)
        {
            if (Player.DistanceToHitbox(primaryTarget) <= 3)
            {
                if (CountdownRemaining < GetApplicationDelay(AID.TrueThrust))
                    PushGCD(AID.TrueThrust, primaryTarget);
            }
            else if (CountdownRemaining < 0.7f)
                PushGCD(AID.WingedGlide, primaryTarget);

            return;
        }

        if (primaryTarget != null)
            GoalZoneCombined(strategy, 3, Hints.GoalAOERect(primaryTarget.Actor, 10, 2), AID.DoomSpike, minAoe: 3, maximumActionRange: 20);

        if (LotD > GCD && PowerSurge > GCD && LanceCharge > GCD && strategy.Zeninage.IsEnabled() && DutyActionGCDReady(PhantomID.Zeninage) && DraconianFire <= GCD)
            PushGCD((AID)(uint)PhantomID.Zeninage, primaryTarget, priority: 100);

        if (strategy.Iainuki.IsEnabled() && DutyActionGCDReady(PhantomID.Iainuki) && DutyActionReadyIn(PhantomID.Zeninage) > GCD && DraconianFire <= GCD)
            PushGCD((AID)(uint)PhantomID.Iainuki, primaryTarget, priority: 90);

        var spam1 = strategy.Filler.Value == FillerStrategy.ForceTT && primaryTarget?.Priority == Enemy.PriorityPointless;

        if (NumAOETargets > 2)
        {
            switch (ComboLastMove)
            {
                case AID.SonicThrust:
                    PushGCD(AID.CoerthanTorment, BestAOETarget, delay: gcdDelay, setRotation: true);
                    break;
                case AID.DoomSpike:
                case AID.DraconianFury:
                    PushGCD(AID.SonicThrust, BestAOETarget, delay: gcdDelay, setRotation: true);
                    break;
            }

            // lol
            if (!Unlocked(AID.SonicThrust) && PowerSurge <= GCD)
            {
                if (ComboLastMove == AID.TrueThrust)
                    PushGCD(AID.Disembowel, primaryTarget, delay: gcdDelay);

                PushGCD(AID.TrueThrust, primaryTarget, delay: gcdDelay);
            }

            PushGCD(DraconianFire > GCD ? AID.DraconianFury : AID.DoomSpike, BestAOETarget, spam1 ? 100 : 2, delay: gcdDelay, setRotation: true);
        }
        else
        {
            switch (ComboLastMove)
            {
                case AID.WheelingThrust:
                case AID.FangAndClaw:
                    PushGCD(AID.Drakesbane, primaryTarget, delay: gcdDelay);
                    break;
                case AID.ChaosThrust:
                case AID.ChaoticSpring:
                    PushGCD(AID.WheelingThrust, primaryTarget, delay: gcdDelay);
                    break;
                case AID.FullThrust:
                case AID.HeavensThrust:
                    PushGCD(AID.FangAndClaw, primaryTarget, delay: gcdDelay);
                    break;
                case AID.Disembowel:
                case AID.SpiralBlow:
                    PushGCD(BestActionUnlocked(AID.ChaoticSpring, AID.ChaosThrust), primaryTarget, delay: gcdDelay);
                    break;
                case AID.VorpalThrust:
                case AID.LanceBarrage:
                    PushGCD(BestActionUnlocked(AID.HeavensThrust, AID.FullThrust), primaryTarget, delay: gcdDelay);
                    break;
                case AID.TrueThrust:
                case AID.RaidenThrust:
                    if (PowerSurge < 10)
                        PushGCD(BestActionUnlocked(AID.SpiralBlow, AID.Disembowel), primaryTarget, delay: gcdDelay);
                    PushGCD(BestActionUnlocked(AID.LanceBarrage, AID.VorpalThrust), primaryTarget, delay: gcdDelay);
                    break;
            }
        }

        PushGCD(DraconianFire > GCD ? AID.RaidenThrust : AID.TrueThrust, primaryTarget, spam1 ? 100 : 2, delay: gcdDelay);
        if (EnhancedTalon > GCD)
            PushGCD(AID.PiercingTalon, primaryTarget, delay: gcdDelay);

        OGCD(strategy, primaryTarget);
    }

    private void OGCD(in Strategy strategy, Enemy? primaryTarget)
    {
        var moveOk = MoveOk(strategy);

        if (StrategyOk(strategy.LanceCharge.Cast<OffensiveStrategy>(), primaryTarget))
            PushOGCD(AID.LanceCharge, Player);

        if (StrategyOk(strategy.Buffs, primaryTarget, extraCondition: LanceCharge > AnimLock))
            PushOGCD(AID.BattleLitany, Player);

        if (NastrondReady == 0 && LanceCharge > AnimLock)
            PushOGCD(AID.Geirskogul, BestLongAOETarget, setRotation: NumLongAOETargets > 1);

        HJMD(strategy, primaryTarget);

        if (NextPositionalImminent && !NextPositionalCorrect)
            Hints.ActionsToExecute.Push(ActionID.MakeSpell(AID.TrueNorth), Player, ActionQueue.Priority.Low - 20, delay: GCD - 0.8f);

        // ok to use WT outside of buffs, otherwise we might overcap and waste one
        if (ShouldWT(strategy))
            PushOGCD(AID.WyrmwindThrust, BestLongAOETarget, setRotation: NumLongAOETargets > 1);

        if (LanceCharge > GCD && ShouldLifeSurge())
            PushOGCD(AID.LifeSurge, Player);

        if (moveOk && LanceCharge > AnimLock)
            PushOGCD(AID.DragonfireDive, BestDiveTarget);

        if (NastrondReady > 0)
            PushOGCD(AID.Nastrond, BestLongAOETarget, setRotation: NumLongAOETargets > 1);

        if (LotD > AnimLock && moveOk)
        {
            // stardiver: 1.5 + delay
            // regular GCD: 0.6 + delay
            // some conditions like DD haste (and maybe bozja?) can reduce GCD to 2.1s or lower, making stardiver weave impossible
            if (GCDLength > 2.1f + 2 * AnimationLockDelay)
                PushOGCD(AID.Stardiver, BestDiveTarget);
            else if (GCD > 0)
                PushGCD(AID.Stardiver, BestDiveTarget, 3);
        }

        if (StarcrossReady > 0)
            PushOGCD(AID.Starcross, BestDiveTarget);

        if (DragonsFlight > 0)
            PushOGCD(AID.RiseOfTheDragon, BestDiveTarget);
    }

    private bool StrategyOk(OffensiveStrategy t, Enemy? primaryTarget, bool extraCondition = true) => t switch
    {
        OffensiveStrategy.Force => true,
        OffensiveStrategy.Automatic => primaryTarget?.Priority >= 0 && Player.InCombat && PowerSurge > GCD && extraCondition,
        _ => false
    };

    private void HJMD(Strategy strategy, Enemy? primaryTarget)
    {
        var target = ResolveEnemy(strategy.HJMD) ?? primaryTarget;

        if (target == null)
            return;

        var haveTarget = target.Priority >= 0;

        var opt = strategy.HJMD.Value;

        var hjOk = DiveReady == 0 && PosLockOk(strategy) && opt switch
        {
            HJMDStrategy.AfterBuffs => OnCooldown(AID.LanceCharge) && haveTarget,
            HJMDStrategy.HoldMD or HJMDStrategy.Force => true,
            _ => false
        };

        var mdOk = DiveReady > AnimLock && opt switch
        {
            HJMDStrategy.Force => true,
            HJMDStrategy.AfterBuffs => PowerSurge > AnimLock,
            HJMDStrategy.HoldMD => LanceCharge > AnimLock || DiveReady < GCD + 0.6f + AnimationLockDelay,
            _ => false
        };

        if (hjOk)
            PushOGCD(AID.Jump, target);
        if (mdOk)
            PushOGCD(AID.MirageDive, target);
    }

    private bool ShouldLifeSurge()
    {
        if (LifeSurge > 0)
            return false;

        return NextGCD switch
        {
            // highest potency at max level (full thrust is still highest potency before it gets upgraded)
            AID.CoerthanTorment or AID.Drakesbane or AID.HeavensThrust or AID.FullThrust => true,

            // highest potency before Full Thrust is unlocked at 26
            AID.VorpalThrust => !Unlocked(AID.FullThrust),

            // fallbacks for AOE rotation
            AID.SonicThrust => !Unlocked(AID.CoerthanTorment),
            AID.DoomSpike => !Unlocked(AID.SonicThrust),
            _ => false,
        };
    }

    private bool ShouldWT(Strategy strategy)
        => Focus == 2 && (LotD > AnimLock || NextGCD is AID.RaidenThrust or AID.DraconianFury);

    private bool MoveOk(Strategy strategy) => strategy.Dive == DiveStrategy.Allow;
    private bool PosLockOk(Strategy strategy) => strategy.Dive != DiveStrategy.NoLock;

    private (Positional, bool) GetPositional(in Strategy strategy, Enemy? primaryTarget)
    {
        // no positional
        if (NumAOETargets > 2 && Unlocked(AID.DoomSpike) || !Unlocked(AID.ChaosThrust) || primaryTarget == null)
            return (Positional.Any, false);

        if (!Unlocked(AID.FangAndClaw))
            return (Positional.Rear, ComboLastMove == AID.Disembowel);

        (Positional, bool) predictNext(int gcdsBeforeTrueThrust)
        {
            var buffsUp = CanFitGCD(TargetDotLeft, gcdsBeforeTrueThrust + 3) && CanFitGCD(PowerSurge, gcdsBeforeTrueThrust + 2);
            return (buffsUp ? Positional.Flank : Positional.Rear, false);
        }

        return ComboLastMove switch
        {
            AID.ChaosThrust => Unlocked(AID.WheelingThrust) ? (Positional.Rear, true) : predictNext(0),
            AID.ChaoticSpring => (Positional.Rear, true), // wheeling thrust is unlocked
            AID.Disembowel or AID.SpiralBlow => (Positional.Rear, true),
            AID.TrueThrust or AID.RaidenThrust => predictNext(-1),
            AID.VorpalThrust or AID.LanceBarrage => (Positional.Flank, false),
            AID.HeavensThrust or AID.FullThrust => (Positional.Flank, true),
            AID.WheelingThrust or AID.FangAndClaw => predictNext(Unlocked(AID.Drakesbane) ? 1 : 0),
            // last action is AOE, or nothing, or drakesbane - loop reset
            _ => predictNext(0)
        };
    }
}
