using BossMod.Data;
using FFXIVClientStructs.FFXIV.Client.Game.Gauge;

namespace BossMod.Autorotation.xan;

public class PhantomAI(RotationModuleManager manager, Actor player) : AIBase<PhantomAI.Strategy>(manager, player)
{
    public struct Strategy
    {
        [Track("炮术师：火炮技能可用时对最佳 AOE 目标使用", Actions = [PhantomID.DarkCannon, PhantomID.HolyCannon, PhantomID.ShockCannon, PhantomID.SilverCannon, PhantomID.PhantomFire])]
        public Track<EnabledByDefault> Cannoneer;

        [Track("猎人：狙击转好就用", Action = PhantomID.PhantomAim)]
        public Track<EnabledByDefault> Ranger;

        [Track("时魔法师：魔彗星可瞬发时尽快使用", Actions = [PhantomID.OccultComet, PhantomID.OccultQuick])]
        public Track<EnabledByDefault> TimeMage;

        [Track("药师：使用苏生", Action = PhantomID.Revive)]
        public Track<RaiseStrategy> Chemist;

        [Track("武士：对最佳 AOE 目标使用居合斩", Action = PhantomID.Iainuki)]
        public Track<EnabledByDefault> Samurai;

        [Track("武士：在增益期间使用扔钱", Action = PhantomID.Zeninage)]
        public Track<DisabledByDefault> Zeninage;

        [Track("吟游诗人：战斗中使用攻击之歌和英雄之歌", Actions = [PhantomID.OffensiveAria, PhantomID.HerosRime])]
        public Track<EnabledByDefault> Bard;

        [Track("武僧：用踢击维持增益，停手时使用架招", Actions = [PhantomID.PhantomKick, PhantomID.Counterstance, PhantomID.OccultCounter])]
        public Track<EnabledByDefault> Monk;

        [Track("武僧：使用魔脉轮", Action = PhantomID.OccultChakra)]
        public Track<ChakraStrategy> Chakra;

        [Track("盗贼：使用偷盗", Action = PhantomID.Steal)]
        public Track<DisabledByDefault> Steal;

        [Track("预言师：使用预言", Actions = [PhantomID.Predict, PhantomID.PhantomJudgment, PhantomID.Cleansing, PhantomID.Blessing, PhantomID.Starfall])]
        public Track<PredictStrategy> Predict;

        [Track("魔法剑士：魔法剑和魔法屏障转好就用", Actions = [PhantomID.SunderingSpellblade, PhantomID.MagicShell, PhantomID.HolySpellblade, PhantomID.BlazingSpellblade])]
        public Track<EnabledByDefault> MysticKnight;

        [Track("剑斗士：使用终结技能", Actions = [PhantomID.Finisher, PhantomID.Defend, PhantomID.LongReach, PhantomID.BladeBlitz])]
        public Track<EnabledByDefault> Gladiator;

        [Track("舞者：使用舞步", Actions = [PhantomID.Dance, PhantomID.PhantomSwordDance, PhantomID.TemptingTango, PhantomID.Jitterbug, PhantomID.MysteryWaltz, PhantomID.Quickstep])]
        public Track<EnabledByDefault> Dancer;

        [Track("龙骑士：使用魔跳跃和龙剑", Actions = [PhantomID.OccultJump, PhantomID.Lance])]
        public Track<EnabledByDefault> Dragoon;

        [Track("忍者：使用风魔手里剑、烟雾弹和忍术", Actions = [PhantomID.FumaShuriken, PhantomID.Smoke, PhantomID.FlameScroll, PhantomID.LightningScroll])]
        public Track<EnabledByDefault> Ninja;

        [Track("白魔法师：使用魔神圣", Action = PhantomID.OccultHoly)]
        public Track<EnabledByDefault> WhiteMage;

        [Track("白魔法师：使用魔复活", Action = PhantomID.OccultRaise)]
        public Track<RaiseStrategy> WHMRaise;

        [Track("白魔法师：自疗（仅 DPS）", Action = PhantomID.OccultWHMCureII)]
        public Track<EnabledByDefault> WHMSelfHeal;

        [Track("黑魔法师：输出", Actions = [PhantomID.OccultFireIII, PhantomID.OccultBlizzardIII, PhantomID.OccultThunderIII, PhantomID.OccultToad, PhantomID.OccultFlare])]
        public Track<EnabledByDefault> BlackMage;

        [Track("召唤师：输出", Actions = [PhantomID.Hellfire, PhantomID.JudgmentBolt, PhantomID.Thunderstorm, PhantomID.Megaflare])]
        public Track<EnabledByDefault> Summoner;

        [Track("青魔法师：输出", Actions = [PhantomID.OccultAero, PhantomID.OccultAquaBreath])]
        public Track<EnabledByDefault> BlueMage;

        [Track("赤魔法师：输出和魔侦测", Actions = [PhantomID.OccultFireII, PhantomID.OccultBlizzardII, PhantomID.OccultLibra, PhantomID.OccultThunderII])]
        public Track<EnabledByDefault> RedMage;

        [Track("赤魔法师：自疗（仅 DPS）", Action = PhantomID.OccultRDMCureII)]
        public Track<EnabledByDefault> RDMSelfHeal;
    }

    public enum RaiseStrategy
    {
        [Option("禁用")]
        Never,
        [Option("脱战时")]
        OutOfCombat,
        [Option("始终")]
        InCombat
    }

    public enum PredictStrategy
    {
        [Option("使用第一个可用的伤害技能，陨石除外")]
        AutoConservative,
        [Option("使用第一个可用的伤害技能，HP 足够时也可使用陨石")]
        AutoGreedy,
        [Option("使用星落")]
        AutoSuperGreedy,
        [Option("使用天之恩典恢复 HP")]
        HealOnly,
        [Option("禁用")]
        Disabled
    }

    enum Prediction
    {
        None,
        Judgment,
        Cleansing,
        Blessing,
        Starfall
    }

    public enum ChakraStrategy
    {
        [Option("HP 或 MP 偏低时")]
        Any,
        [Option("HP 低于 30% 时")]
        HP,
        [Option("MP 低于 30% 时")]
        MP,
        [Option("从不")]
        Disabled
    }

    enum Element
    {
        None,
        Fire = 1,
        Ice = 2,
        Thunder = 4,
        Wind = 8
    }

    public static RotationModuleDefinition Definition()
    {
        return new RotationModuleDefinition("辅助职业 AI", "自动使用常用辅助职业技能", "AI (xan)", "xan", RotationModuleQuality.WIP, new(~0ul), MaxLevel: 100).WithStrategies<Strategy>();
    }

    public static readonly uint[] UndeadMobs = [
        13921, // caoineag
        13922, // crescent ghost
        13923, // crescent geshunpest
        13924, // crescent armor
        13925, // crescent troubadour
        13926, // crescent gourmand
        13927, // crescent dullahan
    ];

    public static readonly uint[] UndesirableStatus = [
        1706, // Evasion Up on Tower Scarab (hallways)
        2556, // Magic Damage Up on Tower Abyss (bridges)
        4539, // Invincibility on Guardian Knight (lockwards)
        // 4458, // Armed to the Teeth on Guardian Weapon, can only be pilfered, not dispelled
    ];

    public static readonly uint[] SlowableMobs = [
        0x35de,
        0x35df,
        0x35e0,
        0x35e1,
        0x35e2,
        0x35e3,
        0x35e4,
        0x35e5,
        0x35e6,
        0x35e9,
        0x35eb,
        0x35ed,
        0x35ef
    ];

    float DesiredRange = float.MaxValue;

    // should be higher than any action used by autorot, but lower than emergency mode action (VeryHigh - 1)
    const float PGCDPriority = ActionQueue.Priority.VeryHigh - 10;

    bool MidCombo;
    bool HaveSwift;

    public override void Execute(in Strategy strategy, Actor? primaryTarget, float estimatedAnimLockDelay, bool isMoving)
    {
        var nextGCD = World.FutureTime(GCD);
        HaveSwift = Player.Statuses.Any(s => InstantCastStatus.Contains(s.ID) && s.ExpireAt > nextGCD);

        if (World.Client.CountdownRemaining > 0)
            return;

        DesiredRange = float.MaxValue;
        MidCombo = CheckMidCombo();

        PCan(strategy, primaryTarget);
        PRanger(strategy, primaryTarget);
        PTime(strategy, primaryTarget);
        PChem(strategy, primaryTarget);
        PSam(strategy, primaryTarget);
        PBard(strategy, primaryTarget);
        PMonk(strategy, primaryTarget);
        PThief(strategy, primaryTarget);
        POrc(strategy, primaryTarget);
        PMyst(strategy, primaryTarget);
        PGlad(strategy, primaryTarget);
        PDnc(strategy, primaryTarget);
        PDrg(strategy, primaryTarget);
        PNin(strategy, primaryTarget);
        PWhm(strategy, primaryTarget);
        PBlm(strategy, primaryTarget);
        PSmn(strategy, primaryTarget);
        PBlu(strategy, primaryTarget);
        PRdm(strategy, primaryTarget);

        if (DesiredRange < float.MaxValue && primaryTarget != null)
            Hints.GoalZones.Add(Hints.GoalSingleTarget(primaryTarget, Player, World.Actors, DesiredRange, 1));
    }

    private void PRdm(Strategy strategy, Actor? primaryTarget)
    {
        if (strategy.RedMage.IsEnabled() && primaryTarget?.IsAlly == false && !MidCombo)
        {
            var castTime = 1.5f * SpellHaste();
            var prio = strategy.RedMage.Priority(PGCDPriority);
            var (weakness, expire) = FindWeakness(primaryTarget);

            if (FindDutyActionSlot(PhantomID.OccultLibra) >= 0 && expire < World.FutureTime(GCD) && !primaryTarget.IsStrikingDummy)
                UseAction(PhantomID.OccultLibra, primaryTarget, ActionQueue.Priority.High);
            else
            {
                UseAction(PhantomID.OccultFireII, primaryTarget, prio + ((weakness & Element.Fire) != 0 ? 1 : 0), castTime);
                UseAction(PhantomID.OccultBlizzardII, primaryTarget, prio + ((weakness & Element.Ice) != 0 ? 1 : 0), castTime);
                UseAction(PhantomID.OccultThunderII, primaryTarget, prio + ((weakness & Element.Fire) != 0 ? 1 : 0), castTime);
            }
        }

        if (strategy.RDMSelfHeal.IsEnabled() && Player.InCombat && !MidCombo && Player.Class.IsDD() && Player.PendingHPRatio < 0.6f && !World.Party.WithoutSlot().Any(p => p.Role == Role.Healer) && Player.HPMP.CurMP >= 1500)
            UseAction(PhantomID.OccultRDMCureII, Player, strategy.RDMSelfHeal.Priority(PGCDPriority), 1.5f * SpellHaste());
    }

    private void PBlu(Strategy strategy, Actor? primaryTarget)
    {
        if (!strategy.BlueMage.IsEnabled() || primaryTarget is not { IsAlly: false } || MidCombo)
            return;

        var prio = strategy.BlueMage.Priority(PGCDPriority);
        var haste = SpellHaste();

        UseAction(PhantomID.OccultAero, primaryTarget, prio, 1.5f * haste);
        UseAction(PhantomID.OccultAeroII, primaryTarget, prio, 1.5f * haste);
        UseAction(PhantomID.OccultAquaBreath, primaryTarget, prio, 1.5f * haste);
    }

    private void PSmn(Strategy strategy, Actor? primaryTarget)
    {
        if (!strategy.Summoner.IsEnabled() || primaryTarget is not { IsAlly: false } || MidCombo)
            return;

        var prio = strategy.Summoner.Priority(PGCDPriority);
        var (weakness, _) = FindWeakness(primaryTarget);

        UseAction(PhantomID.Hellfire, primaryTarget, prio + ((weakness & Element.Fire) != 0 ? 1 : 0), 4);
        UseAction(PhantomID.JudgmentBolt, primaryTarget, prio + ((weakness & Element.Thunder) != 0 ? 1 : 0), 4);
        UseAction(PhantomID.Thunderstorm, primaryTarget, prio + ((weakness & Element.Wind) != 0 ? 1 : 0), 4);
        UseAction(PhantomID.Megaflare, primaryTarget, prio + 2, 4);
    }

    private void PBlm(Strategy strategy, Actor? primaryTarget)
    {
        if (!strategy.BlackMage.IsEnabled() || primaryTarget is not { IsAlly: false } || MidCombo)
            return;

        var haste = SpellHaste();
        var prio = strategy.BlackMage.Priority(PGCDPriority);
        var (weakness, _) = FindWeakness(primaryTarget);

        UseAction(PhantomID.OccultFireIII, primaryTarget, prio + ((weakness & Element.Fire) != 0 ? 1 : 0), 1.5f * haste);
        UseAction(PhantomID.OccultBlizzardIII, primaryTarget, prio + ((weakness & Element.Ice) != 0 ? 1 : 0), 1.5f * haste);
        UseAction(PhantomID.OccultThunderIII, primaryTarget, prio + ((weakness & Element.Thunder) != 0 ? 1 : 0), 1.5f * haste);
        UseAction(PhantomID.OccultFlare, primaryTarget, prio + 2, 2.3f * haste);
    }

    private void PWhm(Strategy strategy, Actor? primaryTarget)
    {
        if (strategy.WhiteMage.IsEnabled() && !MidCombo && primaryTarget?.IsAlly == false)
            UseAction(PhantomID.OccultHoly, primaryTarget, strategy.WhiteMage.Priority(PGCDPriority), 2.3f * SpellHaste());

        var option = strategy.WHMRaise;
        var canRaise = option.Value switch
        {
            RaiseStrategy.InCombat => true,
            RaiseStrategy.OutOfCombat => !Player.InCombat,
            _ => false
        };

        if (canRaise && !MidCombo && World.Client.DutyActions.Any(d => d.Action.ID == (uint)PhantomID.OccultRaise) && RaiseUtil.FindRaiseTargets(World, RaiseUtil.Targets.Everyone).FirstOrDefault() is { } tar)
            UseAction(PhantomID.OccultRaise, tar, option.Priority(PGCDPriority));

        if (strategy.WHMSelfHeal.IsEnabled() && Player.InCombat && !MidCombo && Player.Class.IsDD() && Player.PendingHPRatio < 0.6f && !World.Party.WithoutSlot().Any(p => p.Role == Role.Healer) && Player.HPMP.CurMP >= 1500)
            UseAction(PhantomID.OccultWHMCureII, Player, strategy.WHMSelfHeal.Priority(PGCDPriority), 1.5f * SpellHaste());
    }

    private void PNin(Strategy strategy, Actor? primaryTarget)
    {
        if (strategy.Ninja.IsEnabled())
        {
            if (primaryTarget?.IsAlly == false)
            {
                UseAction(PhantomID.FumaShuriken, primaryTarget, ActionQueue.Priority.High);
                UseAction(PhantomID.LightningScroll, primaryTarget, ActionQueue.Priority.High);
                UseAction(PhantomID.FlameScroll, primaryTarget, ActionQueue.Priority.High);
            }

            if (Player.InCombat)
            {
                var smokeLeft = Player.FindStatus(PhantomSID.Smoke, World.FutureTime(90))?.ExpireAt ?? default;

                if (smokeLeft < World.FutureTime(5))
                    UseAction(PhantomID.Smoke, Player, ActionQueue.Priority.High);
            }
        }
    }

    private void PDrg(Strategy strategy, Actor? primaryTarget)
    {
        if (strategy.Dragoon.IsEnabled() && primaryTarget?.IsAlly == false)
        {
            if (!MidCombo)
                UseAction(PhantomID.OccultJump, primaryTarget, PGCDPriority);
            UseAction(PhantomID.Lance, primaryTarget, ActionQueue.Priority.High);
        }
    }

    private void PDnc(Strategy strategy, Actor? primaryTarget)
    {
        if (strategy.Dancer.IsEnabled())
        {
            if (SelfStatusLeft(PhantomSID.Quickstep) < 5)
                UseAction(PhantomID.Quickstep, Player, ActionQueue.Priority.High);

            if (primaryTarget?.IsAlly == false)
            {
                UseAction(PhantomID.Dance, Player, ActionQueue.Priority.High);

                if (Player.FindStatus(PhantomSID.PoisedToSwordDance) != null)
                    UseAction(PhantomID.PhantomSwordDance, primaryTarget, PGCDPriority);
                if (Player.FindStatus(PhantomSID.TemptedToTango) != null)
                    UseAction(PhantomID.TemptingTango, primaryTarget, PGCDPriority);
                if (Player.FindStatus(PhantomSID.Jitterbugged) != null)
                    UseAction(PhantomID.Jitterbug, primaryTarget, PGCDPriority);
                if (Player.FindStatus(PhantomSID.WillingToWaltz) != null)
                    UseAction(PhantomID.MysteryWaltz, primaryTarget, PGCDPriority);
            }
        }
    }

    private void PGlad(Strategy strategy, Actor? primaryTarget)
    {
        if (!strategy.Gladiator.IsEnabled())
            return;

        if (Hints.PredictedDamage.Any(p => p.Players[0] && p.Activation < World.FutureTime(4)) || EnemiesAutoingMe.Any())
            UseAction(PhantomID.Defend, Player, ActionQueue.Priority.High);

        if (primaryTarget?.IsAlly == false)
        {
            var prio = strategy.Gladiator.Priority(PGCDPriority);

            UseAction(PhantomID.Finisher, primaryTarget, prio);
            UseAction(PhantomID.LongReach, primaryTarget, prio);
            if (primaryTarget.Position.InCircle(Player.Position, Player.HitboxRadius + primaryTarget.HitboxRadius + 8))
                UseAction(PhantomID.BladeBlitz, Player, prio);
        }
    }

    private void PMyst(Strategy strategy, Actor? primaryTarget)
    {
        if (!strategy.MysticKnight.IsEnabled())
            return;

        if (primaryTarget?.IsAlly == false)
        {
            var prio = strategy.MysticKnight.Priority(PGCDPriority);

            if (primaryTarget.FindStatus(PhantomSID.BlazingBane, DateTime.MaxValue) == null)
                UseAction(PhantomID.BlazingSpellblade, primaryTarget, prio);

            UseAction(PhantomID.HolySpellblade, primaryTarget, prio);
            UseAction(PhantomID.SunderingSpellblade, primaryTarget, prio);
        }

        // shell has permanent uptime (60s duration, 60s cooldown)
        UseAction(PhantomID.MagicShell, Player, ActionQueue.Priority.High);
    }

    private void POrc(Strategy strategy, Actor? primaryTarget)
    {
        var predictOpt = strategy.Predict;
        if (predictOpt == PredictStrategy.Disabled)
            return;

        var (pred, flags) = GetPrediction();

        var haveTarget = Player.InCombat && predictOpt.Value switch
        {
            PredictStrategy.AutoConservative or PredictStrategy.AutoGreedy or PredictStrategy.AutoSuperGreedy => primaryTarget?.IsAlly == false,
            PredictStrategy.HealOnly => true,
            _ => false
        };

        if (pred == Prediction.None && haveTarget)
            UseAction(PhantomID.Predict, Player, PGCDPriority);

        var isHeal = pred == Prediction.Blessing;
        var isDmg = pred is Prediction.Cleansing or Prediction.Judgment or Prediction.Starfall;
        var isSafe = pred != Prediction.Starfall;
        var isLastPrediction = flags == 0xF;

        var canUse = predictOpt.Value switch
        {
            PredictStrategy.AutoConservative => isDmg && isSafe,
            PredictStrategy.AutoGreedy => isDmg && (isSafe || EnoughHP),
            PredictStrategy.AutoSuperGreedy => !isSafe,
            PredictStrategy.HealOnly => isHeal,
            _ => false
        };

        if (canUse && haveTarget || isLastPrediction)
            UseAction(GetID(pred), Player, predictOpt.Priority(ActionQueue.Priority.High));
    }

    void PCan(in Strategy strategy, Actor? primaryTarget)
    {
        if (!strategy.Cannoneer.IsEnabled() || MidCombo)
            return;

        var prio = strategy.Cannoneer.Priority(PGCDPriority);

        var bestTarget = primaryTarget?.IsAlly == false ? primaryTarget : null;
        var bestCount = bestTarget == null ? 0 : Hints.NumPriorityTargetsInAOECircle(bestTarget.Position, 5);
        var targets = Hints.PriorityTargetsSpan;
        var len = targets.Length;
        for (var i = 0; i < len; ++i)
        {
            var tar = targets[i];
            if (tar.Actor == bestTarget || Player.DistanceToHitbox(tar.Actor) > 30f)
            {
                continue;
            }
            var cnt = Hints.NumPriorityTargetsInAOECircle(tar.Actor.Position, 5f);
            if (cnt > bestCount)
            {
                bestTarget = tar.Actor;
                bestCount = cnt;
            }
        }

        if (bestTarget != null && bestCount > 0)
        {
            var isUndead = UndeadMobs.Contains(bestTarget.NameID);

            UseAction(PhantomID.SilverCannon, bestTarget, prio); // shares CD with holy
            UseAction(PhantomID.ShockCannon, bestTarget, prio); // shares CD with dark

            // use after silver for the extra damage from silver debuff
            UseAction(PhantomID.PhantomFire, bestTarget, prio);

            UseAction(PhantomID.HolyCannon, bestTarget, isUndead ? prio + 1 : prio);
            UseAction(PhantomID.DarkCannon, bestTarget, prio);
        }
    }

    void PRanger(in Strategy strategy, Actor? primaryTarget)
    {
        if (strategy.Ranger.IsEnabled() && primaryTarget?.IsAlly == false && Player.InCombat)
        {
            var prio = strategy.Ranger.Priority(ActionQueue.Priority.Low);

            UseAction(PhantomID.PhantomAim, Player, prio);
        }
    }

    void PTime(in Strategy strategy, Actor? primaryTarget)
    {
        if (strategy.TimeMage.IsEnabled() && primaryTarget?.IsAlly == false)
        {
            var prio = strategy.TimeMage.Priority(PGCDPriority);

            var nextGCD = World.FutureTime(GCD);
            var haveSwift = Player.Statuses.Any(s => InstantCastStatus.Contains(s.ID) && s.ExpireAt > nextGCD);
            if (haveSwift)
                UseAction(PhantomID.OccultComet, primaryTarget, prio);

            UseAction(PhantomID.OccultQuick, Player, prio);
        }
    }

    void PChem(in Strategy strategy, Actor? primaryTarget)
    {
        var option = strategy.Chemist;
        var canRaise = option.Value switch
        {
            RaiseStrategy.InCombat => true,
            RaiseStrategy.OutOfCombat => !Player.InCombat,
            _ => false
        };

        // check that we have Revive to avoid pointlessly scanning the object table again
        if (canRaise && !MidCombo && World.Client.DutyActions.Any(d => d.Action.ID == (uint)PhantomID.Revive) && RaiseUtil.FindRaiseTargets(World, RaiseUtil.Targets.Everyone).FirstOrDefault() is { } tar)
            UseAction(PhantomID.Revive, tar, option.Priority(PGCDPriority));
    }

    void PSam(in Strategy strategy, Actor? primaryTarget)
    {
        if (strategy.Zeninage.IsEnabled() && primaryTarget?.IsAlly == false && !MidCombo && (Bossmods.RaidCooldowns.DamageBuffLeft(Player, primaryTarget) > GCD || Bossmods.RaidCooldowns.NextDamageBuffIn2() == null))
            UseAction(PhantomID.Zeninage, primaryTarget, strategy.Zeninage.Priority(PGCDPriority));

        if (strategy.Samurai.IsEnabled() && primaryTarget?.IsAlly == false && !MidCombo)
        {
            var prio = strategy.Samurai.Priority(PGCDPriority);
            if (UseAction(PhantomID.Iainuki, primaryTarget, prio, 0.8f))
                Hints.GoalZones.Add(Hints.GoalAOECone(primaryTarget, 8, 60.Degrees()));
        }
    }

    private void PBard(Strategy strategy, Actor? primaryTarget)
    {
        if (strategy.Bard.IsEnabled() && primaryTarget?.IsAlly == false && Player.InCombat)
        {
            var ariaLeft = SelfStatusDetails(PhantomSID.OffensiveAria, 70).Left;
            var rimeLeft = SelfStatusDetails(PhantomSID.HerosRime, 20).Left;
            var prio = strategy.Bard.Priority(ActionQueue.Priority.Low);

            UseAction(PhantomID.HerosRime, Player, prio);

            if (ariaLeft < 10 && rimeLeft < World.Client.AnimationLock)
                UseAction(PhantomID.OffensiveAria, Player, prio);
        }
    }

    private void PMonk(Strategy strategy, Actor? primaryTarget)
    {
        if (strategy.Monk.IsEnabled() && Player.InCombat)
        {
            var prio = strategy.Monk.Priority(ActionQueue.Priority.Low);

            var counterLeft = SelfStatusDetails(PhantomSID.Counterstance, 60).Left;
            if (counterLeft <= 30 && Hints.PriorityTargetsSpan.Length == 0)
                UseAction(PhantomID.Counterstance, Player, prio);

            if (primaryTarget?.IsAlly == false)
            {
                if (UseAction(PhantomID.PhantomKick, primaryTarget, prio))
                    Hints.GoalZones.Add(Hints.GoalAOERect(primaryTarget, 15, 3));

                if (World.Client.ProcTimers[2] > World.Client.AnimationLock && UseAction(PhantomID.OccultCounter, primaryTarget, prio))
                    Hints.GoalZones.Add(Hints.GoalAOECone(primaryTarget, 6, 60.Degrees()));
            }
        }

        var chakraOpt = strategy.Chakra;
        if (chakraOpt.Value != ChakraStrategy.Disabled && Player.InCombat)
        {
            var lowHP = Player.HPMP.CurHP < Player.HPMP.MaxHP * 0.3f;
            var lowMP = Player.HPMP.CurMP < Player.HPMP.MaxMP * 0.3f;

            var useOk = chakraOpt.Value switch
            {
                ChakraStrategy.Any => lowHP || lowMP,
                ChakraStrategy.HP => lowHP,
                ChakraStrategy.MP => lowMP,
                _ => false
            };

            if (useOk)
                UseAction(PhantomID.OccultChakra, Player, chakraOpt.Priority(ActionQueue.Priority.Low));
        }
    }

    private void PThief(Strategy strategy, Actor? primaryTarget)
    {
        var stealOpt = strategy.Steal;
        if (stealOpt.Value.IsEnabled() && primaryTarget?.IsAlly == false)
            UseAction(PhantomID.Steal, primaryTarget, stealOpt.Priority(ActionQueue.Priority.Medium));
    }

    private bool EnoughHP => Player.HPMP.MaxHP * 0.9f < Player.HPMP.CurHP + Player.HPMP.Shield;

    private (Prediction pred, int flags) GetPrediction()
    {
        var deadline = World.Client.AnimationLock;

        foreach (var sid in Player.Statuses)
        {
            if (sid.ExpireAt < World.FutureTime(deadline))
                continue;

            switch ((PhantomSID)sid.ID)
            {
                case PhantomSID.PredictionOfJudgment:
                    return (Prediction.Judgment, sid.Extra);
                case PhantomSID.PredictionOfCleansing:
                    return (Prediction.Cleansing, sid.Extra);
                case PhantomSID.PredictionOfBlessing:
                    return (Prediction.Blessing, sid.Extra);
                case PhantomSID.PredictionOfStarfall:
                    return (Prediction.Starfall, sid.Extra);
            }
        }

        return default;
    }

    private PhantomID GetID(Prediction p) => p switch
    {
        Prediction.Judgment => PhantomID.PhantomJudgment,
        Prediction.Cleansing => PhantomID.Cleansing,
        Prediction.Blessing => PhantomID.Blessing,
        Prediction.Starfall => PhantomID.Starfall,
        _ => PhantomID.None
    };

    public static readonly uint[] InstantCastStatus = [
        (uint)ClassShared.SID.Swiftcast,
        (uint)BossMod.RDM.SID.Dualcast,
        (uint)BossMod.BLM.SID.Triplecast,
        (uint)BossMod.PLD.SID.Requiescat,
        (uint)PhantomSID.OccultQuick
    ];

    bool IsTransformedAction(PhantomID p) => p is PhantomID.PhantomJudgment or PhantomID.Cleansing or PhantomID.Blessing or PhantomID.Starfall or PhantomID.PhantomSwordDance or PhantomID.TemptingTango or PhantomID.Jitterbug or PhantomID.MysteryWaltz;

    // returns true if the action is ready to be used, so we can add movement hints for e.g. maximizing aoe targets
    private bool UseAction(PhantomID pid, Actor target, float prio, float castTime = 0)
    {
        var action = ActionID.MakeSpell(pid);
        var cd = IsTransformedAction(pid) ? 0 : DutyActionCD(action);

        if (HaveSwift && pid is not (PhantomID.Hellfire or PhantomID.JudgmentBolt or PhantomID.EarthenWall or PhantomID.Thunderstorm or PhantomID.Megaflare))
            castTime = 0;

        if (cd < GCD + 0.05f)
        {
            if (ActionDefinitions.Instance[action] is { } def && def.Range > 0)
                DesiredRange = Math.Min(DesiredRange, def.Range);

            Hints.ActionsToExecute.Push(action, target, prio, castTime: castTime);
            return true;
        }
        return false;
    }

    public static readonly uint[] BreakableComboStatus = [
        (uint)BossMod.NIN.SID.Mudra,
        (uint)BossMod.NIN.SID.TenChiJin,
        (uint)BossMod.NIN.SID.RaijuReady,
        //(uint)BossMod.RDM.SID.Dualcast,
        (uint)BossMod.DRG.SID.DraconianFire,
        (uint)BossMod.RPR.SID.SoulReaver,
        (uint)BossMod.RPR.SID.Executioner
    ];

    private bool CheckMidCombo()
    {
        if (Player.Statuses.Any(s => BreakableComboStatus.Contains(s.ID)))
            return true;

        // 3 = verflare/holy
        // >0 = melee combo
        if (Player.Class == Class.RDM && World.Client.GetGauge<RedMageGauge>().ManaStacks > 0)
            return true;

        return false;
    }

    private float SpellHaste() => ActionSpeed.GCDRounded(World.Client.PlayerStats.SpellSpeed, World.Client.PlayerStats.Haste, Player.Level) / 2.5f;

    private static (Element, DateTime) FindWeakness(Actor target)
    {
        var weakness = Element.None;
        DateTime? expires = null;

        foreach (var status in target.Statuses)
        {
            var element = status.ID switch
            {
                5322 => Element.Fire,
                5323 => Element.Ice,
                5324 => Element.Thunder,
                5325 => Element.Wind,
                _ => default
            };
            if (element != default)
            {
                weakness |= element;
                if (expires == null || status.ExpireAt < expires)
                    expires = status.ExpireAt;
            }
        }

        return (weakness, expires ?? DateTime.MinValue);
    }
}
