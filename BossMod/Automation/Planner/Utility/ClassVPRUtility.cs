namespace BossMod.Autorotation;

public sealed class ClassVPRUtility(IRotationModuleHost manager, Actor player) : RoleMeleeUtility(manager, player)
{
    public enum Track { Slither = SharedTrack.Count }
    public enum DashStrategy { None, GapClose, GapCloseHold1, GapCloseHold2 }

    public static readonly ActionID IDLimitBreak3 = ActionID.MakeSpell(VPR.AID.WorldSwallower);

    public static RotationModuleDefinition Definition()
    {
        var res = new RotationModuleDefinition("辅助技能：VPR", "为冷却规划提供辅助技能。仅可用于规划。", "冷却规划辅助", "Akechi", RotationModuleQuality.Excellent, BitMask.Build((int)Class.VPR), 100);
        DefineShared(res, IDLimitBreak3);

        res.Define(Track.Slither).As<DashStrategy>("Slither", "蛇行", 20)
            .AddOption(DashStrategy.None, "禁用")
            .AddOption(DashStrategy.GapClose, "超出近战范围时用于接近，必要时用光充能", 30, 0, ActionTargets.Party | ActionTargets.Hostile, 35)
            .AddOption(DashStrategy.GapCloseHold1, "超出近战范围时用于接近，保留 1 层充能供手动使用", 30, 0, ActionTargets.Party | ActionTargets.Hostile, 35)
            .AddOption(DashStrategy.GapCloseHold2, "超出近战范围时用于接近，保留 2 层充能供手动使用", 30, 0, ActionTargets.Party | ActionTargets.Hostile, 84)
            .AddAssociatedActions(VPR.AID.Slither);

        return res;
    }

    public override void Execute(StrategyValues strategy, Actor? primaryTarget, float estimatedAnimLockDelay, bool isMoving)
    {
        ExecuteShared(strategy, IDLimitBreak3, primaryTarget);

        var dash = strategy.Option(Track.Slither);
        var dashStrategy = strategy.Option(Track.Slither).As<DashStrategy>();
        var dashTarget = ResolveTarget(dash.Value) ?? primaryTarget; //Smart-Targeting
        var distance = Player.DistanceToHitbox(dashTarget);
        var cd = World.Client.Cooldowns[ActionDefinitions.Instance.Spell(VPR.AID.Slither)!.MainCooldownGroup].Remaining;
        var shouldDash = dashStrategy switch
        {
            DashStrategy.None => false,
            DashStrategy.GapClose => distance is > 3f and <= 20f,
            DashStrategy.GapCloseHold1 => distance is > 3f and <= 20f && cd <= 30.6f,
            DashStrategy.GapCloseHold2 => distance is > 3f and <= 20f && cd <= 0.6f,
            _ => false,
        };
        if (shouldDash)
        {
            Hints.ActionsToExecute.Push(ActionID.MakeSpell(VPR.AID.Slither), dashTarget, dash.Priority(), dash.Value.ExpireIn);
        }
    }
}
