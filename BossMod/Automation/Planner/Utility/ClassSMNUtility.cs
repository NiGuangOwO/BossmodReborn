namespace BossMod.Autorotation;

public sealed class ClassSMNUtility(IRotationModuleHost manager, Actor player) : RoleCasterUtility(manager, player)
{
    public enum Track { RadiantAegis = SharedTrack.Count }
    public enum AegisStrategy { None, Use }

    public static readonly ActionID IDLimitBreak3 = ActionID.MakeSpell(SMN.AID.Teraflare);

    public static RotationModuleDefinition Definition()
    {
        var res = new RotationModuleDefinition("辅助技能：SMN", "为冷却规划提供辅助技能。仅可用于规划。", "冷却规划辅助", "Akechi", RotationModuleQuality.Good, BitMask.Build((int)Class.SMN), 100);
        DefineShared(res, IDLimitBreak3);

        res.Define(Track.RadiantAegis).As<AegisStrategy>("Radiant Aegis", "守护之光", 20)
            .AddOption(AegisStrategy.None, "禁用")
            .AddOption(AegisStrategy.Use, "使用守护之光", 60, 30, ActionTargets.Self, 2);

        //TODO: Rekindle here or inside own module?

        return res;
    }

    public override void Execute(StrategyValues strategy, Actor? primaryTarget, float estimatedAnimLockDelay, bool isMoving)
    {
        ExecuteShared(strategy, IDLimitBreak3, primaryTarget);

        var radi = strategy.Option(Track.RadiantAegis);
        var hasAegis = StatusDetails(Player, SMN.SID.RadiantAegis, Player.InstanceID, 30).Left > 0.1f;
        if (radi.As<AegisStrategy>() != AegisStrategy.None && !hasAegis)
        {
            Hints.ActionsToExecute.Push(ActionID.MakeSpell(SMN.AID.RadiantAegis), Player, radi.Priority(), radi.Value.ExpireIn);
        }
    }
}
