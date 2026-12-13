namespace BossMod.Autorotation;

public sealed class ClassMNKUtility(IRotationModuleHost manager, Actor player) : RoleMeleeUtility(manager, player)
{
    public enum Track { Mantra = SharedTrack.Count, RiddleOfEarth, Thunderclap }
    public enum DashStrategy { None, GapClose, GapCloseHold1, GapCloseHold2 }

    public static readonly ActionID IDLimitBreak3 = ActionID.MakeSpell(MNK.AID.FinalHeaven);

    public static RotationModuleDefinition Definition()
    {
        var res = new RotationModuleDefinition("辅助技能：MNK", "为冷却规划提供辅助技能。仅可用于规划。", "冷却规划辅助", "xan", RotationModuleQuality.Excellent, BitMask.Build((int)Class.MNK), 100);
        DefineShared(res, IDLimitBreak3);

        DefineSimpleConfig(res, Track.Mantra, "Mantra", "真言", 100, MNK.AID.Mantra, 15);
        DefineSimpleConfig(res, Track.RiddleOfEarth, "RiddleOfEarth", "金刚极意", 150, MNK.AID.RiddleOfEarth, 10); // note: secondary effect is 15s hot

        res.Define(Track.Thunderclap).As<DashStrategy>("Thunderclap", "突进", 20)
            .AddOption(DashStrategy.None, "禁用")
            .AddOption(DashStrategy.GapClose, "超出近战范围时用于接近，必要时用光充能", 30, 0, ActionTargets.Party | ActionTargets.Hostile, 35)
            .AddOption(DashStrategy.GapCloseHold1, "超出近战范围时用于接近，保留 1 层充能供手动使用", 30, 0, ActionTargets.Party | ActionTargets.Hostile, 35)
            .AddOption(DashStrategy.GapCloseHold2, "超出近战范围时用于接近，保留 2 层充能供手动使用", 30, 0, ActionTargets.Party | ActionTargets.Hostile, 84)
            .AddAssociatedActions(MNK.AID.Thunderclap);

        return res;
    }

    public override void Execute(StrategyValues strategy, Actor? primaryTarget, float estimatedAnimLockDelay, bool isMoving)
    {
        ExecuteShared(strategy, IDLimitBreak3, primaryTarget);
        ExecuteSimple(strategy.Option(Track.Mantra), MNK.AID.Mantra, Player);
        ExecuteSimple(strategy.Option(Track.RiddleOfEarth), MNK.AID.RiddleOfEarth, Player);

        var dash = strategy.Option(Track.Thunderclap);
        var dashStrategy = strategy.Option(Track.Thunderclap).As<DashStrategy>();
        var dashTarget = ResolveTarget(dash.Value) ?? primaryTarget; //Smart-Targeting
        var distance = Player.DistanceToHitbox(dashTarget);
        var cd = World.Client.Cooldowns[ActionDefinitions.Instance.Spell(MNK.AID.Thunderclap)!.MainCooldownGroup].Remaining;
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
            Hints.ActionsToExecute.Push(ActionID.MakeSpell(MNK.AID.Thunderclap), dashTarget, dash.Priority(), dash.Value.ExpireIn);
        }
    }
}
