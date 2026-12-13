namespace BossMod.Autorotation.Utility;

public sealed class RolePvPUtility(IRotationModuleHost manager, Actor player) : RotationModule(manager, player)
{
    public enum Track { Elixir, Recuperate, Guard, GuardEnd, Purify, Sprint }
    public enum ElixirStrategy { Far, Close, Forbid }
    public enum ThresholdStrategy { Seventy, Fifty, Thirty, Forbid }
    public enum GuardStrategy { Auto, Two, Three, Four, Seventy, Fifty, Thirty, Forbid }
    public enum GuardEndStrategy { Normal, Point25, Point5, One }
    public enum DefensiveStrategy { Allow, Forbid }

    public static RotationModuleDefinition Definition()
    {
        var res = new RotationModuleDefinition("辅助技能：PvP", "PvP 循环模块", "PvP", "Akechi", RotationModuleQuality.Basic, BitMask.Build(
                Class.PLD, Class.WAR, Class.DRK, Class.GNB,
                Class.WHM, Class.SCH, Class.AST, Class.SGE,
                Class.MNK, Class.DRG, Class.NIN, Class.SAM, Class.RPR, Class.VPR,
                Class.BRD, Class.MCH, Class.DNC,
                Class.BLM, Class.SMN, Class.RDM, Class.PCT), 100, 30, PvP: PvPCompatibility.PvPOnly);

        res.Define(Track.Elixir).As<ElixirStrategy>("Elixir", "军用圣灵药", uiPriority: 150)
            .AddOption(ElixirStrategy.Far, "资源偏低且 50 码内没有目标时允许使用军用圣灵药")
            .AddOption(ElixirStrategy.Close, "资源偏低且 30 码内没有目标时允许使用军用圣灵药")
            .AddOption(ElixirStrategy.Forbid, "禁用军用圣灵药")
            .AddAssociatedActions(ClassShared.AID.ElixirPvP);

        res.Define(Track.Recuperate).As<ThresholdStrategy>("Recuperate", "自愈", uiPriority: 150)
            .AddOption(ThresholdStrategy.Seventy, "HP 低于 70% 时自动使用自愈")
            .AddOption(ThresholdStrategy.Fifty, "HP 低于 50% 时自动使用自愈")
            .AddOption(ThresholdStrategy.Thirty, "HP 低于 30% 时自动使用自愈")
            .AddOption(ThresholdStrategy.Forbid, "禁用自愈")
            .AddAssociatedActions(ClassShared.AID.RecuperatePvP);

        res.Define(Track.Guard).As<GuardStrategy>("Guard", "防御", uiPriority: 150)
            .AddOption(GuardStrategy.Auto, "HP 低于 75% 且被至少 2 个目标选中时自动使用防御，HP 低于 33% 时也使用")
            .AddOption(GuardStrategy.Two, "HP 未满且被至少 2 个目标选中时自动使用防御")
            .AddOption(GuardStrategy.Three, "HP 未满且被至少 3 个目标选中时自动使用防御")
            .AddOption(GuardStrategy.Four, "HP 未满且被至少 4 个目标选中时自动使用防御")
            .AddOption(GuardStrategy.Seventy, "HP 低于 70% 时自动使用防御")
            .AddOption(GuardStrategy.Fifty, "HP 低于 50% 时自动使用防御")
            .AddOption(GuardStrategy.Thirty, "HP 低于 30% 时自动使用防御")
            .AddOption(GuardStrategy.Forbid, "禁用防御")
            .AddAssociatedActions(ClassShared.AID.GuardPvP);

        res.Define(Track.GuardEnd).As<GuardEndStrategy>("Guard End", "结束防御", uiPriority: 150)
            .AddOption(GuardEndStrategy.Normal, "保留防御至自然结束")
            .AddOption(GuardEndStrategy.Point25, "提前 0.25 秒结束防御")
            .AddOption(GuardEndStrategy.Point5, "提前 0.5 秒结束防御")
            .AddOption(GuardEndStrategy.One, "提前 1 秒结束防御")
            .AddAssociatedActions(ClassShared.AID.GuardPvP);

        res.Define(Track.Purify).As<DefensiveStrategy>("Purify", "净化", uiPriority: 150)
            .AddOption(DefensiveStrategy.Allow, "身上有可解除的减益时允许使用净化")
            .AddOption(DefensiveStrategy.Forbid, "禁用净化")
            .AddAssociatedActions(ClassShared.AID.PurifyPvP);

        res.Define(Track.Sprint).As<DefensiveStrategy>("Sprint", "疾跑", uiPriority: 150)
            .AddOption(DefensiveStrategy.Allow, "30 码内没有目标时允许疾跑")
            .AddOption(DefensiveStrategy.Forbid, "禁用疾跑")
            .AddAssociatedActions(ClassShared.AID.Sprint);

        return res;
    }

    private bool IsReady(ClassShared.AID aid) => World.Client.Cooldowns[ActionDefinitions.Instance.Spell(aid)!.MainCooldownGroup].Remaining <= 0.2f;
    private int EnemiesTargetingPlayer
    {
        get
        {
            var count = 0;
            foreach (var x in Hints.PotentialTargets)
            {
                if (!x.Actor.IsDeadOrDestroyed && x.Actor.TargetID == Player.InstanceID)
                {
                    ++count;
                }
            }
            return count;
        }
    }

    private bool TargetsNearby(float range)
    {
        foreach (var h in Hints.PotentialTargets)
        {
            if (!h.Actor.IsDeadOrDestroyed && h.Actor.DistanceToHitbox(Player) <= range)
            {
                return true;
            }
        }
        return false;
    }

    public override void Execute(StrategyValues strategy, Actor? primaryTarget, float estimatedAnimLockDelay, bool isMoving)
    {
        var inGuard = strategy.Option(Track.GuardEnd).As<GuardEndStrategy>() switch
        {
            GuardEndStrategy.Normal => Player.FindStatus(ClassShared.SID.GuardPvP) != null,
            GuardEndStrategy.Point25 => SelfStatusLeft(ClassShared.SID.GuardPvP) > 0.25f,
            GuardEndStrategy.Point5 => SelfStatusLeft(ClassShared.SID.GuardPvP) > 0.5f,
            GuardEndStrategy.One => SelfStatusLeft(ClassShared.SID.GuardPvP) > 1f,
            _ => false
        };
        if (Player.IsDeadOrDestroyed || Player.MountId != 0 || inGuard)
        {
            return;
        }

        if (IsReady(ClassShared.AID.GuardPvP) && strategy.Option(Track.Guard).As<GuardStrategy>() switch
        {
            GuardStrategy.Auto => Player.PendingHPRatio is < 0.75f and not 0.0f && EnemiesTargetingPlayer >= 2 || Player.PendingHPRatio is < 0.33f and not 0.0f,
            GuardStrategy.Two => EnemiesTargetingPlayer >= 2 && Player.PendingHPRatio is < 1.0f and not 0.0f,
            GuardStrategy.Three => EnemiesTargetingPlayer >= 3 && Player.PendingHPRatio is < 1.0f and not 0.0f,
            GuardStrategy.Four => EnemiesTargetingPlayer >= 4 && Player.PendingHPRatio is < 1.0f and not 0.0f,
            GuardStrategy.Seventy => Player.PendingHPRatio is < 0.7f and not 0.0f,
            GuardStrategy.Fifty => Player.PendingHPRatio is < 0.5f and not 0.0f,
            GuardStrategy.Thirty => Player.PendingHPRatio is < 0.3f and not 0.0f,
            _ => false
        })
        {
            Hints.ActionsToExecute.Push(ActionID.MakeSpell(ClassShared.AID.GuardPvP), Player, (int)ActionQueue.Priority.VeryHigh + 2);
        }

        if (Player.HPMP.CurMP >= 2500 && strategy.Option(Track.Recuperate).As<ThresholdStrategy>() switch
        {
            ThresholdStrategy.Seventy => Player.PendingHPRatio is < 0.7f and not 0.0f,
            ThresholdStrategy.Fifty => Player.PendingHPRatio is < 0.5f and not 0.0f,
            ThresholdStrategy.Thirty => Player.PendingHPRatio is < 0.3f and not 0.0f,
            _ => false
        })
        {
            Hints.ActionsToExecute.Push(ActionID.MakeSpell(ClassShared.AID.RecuperatePvP), Player, (int)ActionQueue.Priority.VeryHigh + 1);
        }

        if (IsReady(ClassShared.AID.PurifyPvP) &&
            strategy.Option(Track.Purify).As<DefensiveStrategy>() == DefensiveStrategy.Allow &&
            (Player.FindStatus(ClassShared.SID.StunPvP) != null ||
            Player.FindStatus(ClassShared.SID.HeavyPvP) != null ||
            Player.FindStatus(ClassShared.SID.BindPvP) != null ||
            Player.FindStatus(ClassShared.SID.SilencePvP) != null ||
            Player.FindStatus(ClassShared.SID.DeepFreezePvP) != null ||
            Player.FindStatus(WHM.SID.MiracleOfNaturePvP) != null))
        {
            Hints.ActionsToExecute.Push(ActionID.MakeSpell(ClassShared.AID.PurifyPvP), Player, (int)ActionQueue.Priority.VeryHigh);
        }

        if (IsReady(ClassShared.AID.SprintPvP) && Player.MountId == 0 && Player.FindStatus(ClassShared.SID.SprintPvP) == null &&
            !TargetsNearby(32) && strategy.Option(Track.Sprint).As<DefensiveStrategy>() == DefensiveStrategy.Allow)
        {
            Hints.ActionsToExecute.Push(ActionID.MakeSpell(ClassShared.AID.SprintPvP), Player, (int)ActionQueue.Priority.High);
        }

        if ((Player.HPMP.CurHP != Player.HPMP.MaxHP || Player.HPMP.CurMP != Player.HPMP.MaxMP) && strategy.Option(Track.Elixir).As<ElixirStrategy>() switch
        {
            ElixirStrategy.Close => !TargetsNearby(32),
            ElixirStrategy.Far => !TargetsNearby(52),
            _ => false
        })
        {
            Hints.ActionsToExecute.Push(ActionID.MakeSpell(ClassShared.AID.ElixirPvP), Player, (int)ActionQueue.Priority.High);
        }
    }
}
