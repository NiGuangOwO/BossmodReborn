namespace BossMod.Autorotation;

public sealed class ClassBRDUtility(IRotationModuleHost manager, Actor player) : RoleRangedUtility(manager, player)
{
    public enum Track { WardensPaean = SharedTrack.Count, Troubadour, NaturesMinne }
    public enum TroubOption { None, Use87, Use87IfNotActive, Use88, Use88IfNotActive }

    public static readonly ActionID IDLimitBreak3 = ActionID.MakeSpell(BRD.AID.SagittariusArrow);

    public static RotationModuleDefinition Definition()
    {
        var res = new RotationModuleDefinition("辅助技能：BRD", "为冷却规划提供辅助技能。仅可用于规划。", "冷却规划辅助", "veyn", RotationModuleQuality.Excellent, BitMask.Build((int)Class.BRD), 100);
        DefineShared(res, IDLimitBreak3);

        DefineSimpleConfig(res, Track.WardensPaean, "WardensPaean", "光阴神的礼赞凯歌", -10, BRD.AID.WardensPaean, 30);

        res.Define(Track.Troubadour).As<TroubOption>("Troubadour", "行吟", 500)
            .AddOption(TroubOption.None, "禁用自动使用")
            .AddOption(TroubOption.Use87, "使用行吟（120 秒 CD），无视同类的远程团体减伤", 120, 15, ActionTargets.Self, 62, 87)
            .AddOption(TroubOption.Use87IfNotActive, "同类远程团体减伤未生效时使用行吟（120 秒 CD）", 90, 15, ActionTargets.Self, 62, 87)
            .AddOption(TroubOption.Use88, "使用行吟（90 秒 CD），无视同类的远程团体减伤", 90, 15, ActionTargets.Self, 88)
            .AddOption(TroubOption.Use88IfNotActive, "同类远程团体减伤未生效时使用行吟（90 秒 CD）", 90, 15, ActionTargets.Self, 88)
            .AddAssociatedActions(BRD.AID.Troubadour);

        DefineSimpleConfig(res, Track.NaturesMinne, "NaturesMinne", "大地神的抒情恋歌", 400, BRD.AID.NaturesMinne, 15);

        return res;
    }

    public override void Execute(StrategyValues strategy, Actor? primaryTarget, float estimatedAnimLockDelay, bool isMoving)
    {
        ExecuteShared(strategy, IDLimitBreak3, primaryTarget);
        ExecuteSimple(strategy.Option(Track.WardensPaean), BRD.AID.WardensPaean, ResolveTarget(strategy.Option(Track.WardensPaean).Value) ?? primaryTarget ?? Player);
        ExecuteSimple(strategy.Option(Track.NaturesMinne), BRD.AID.NaturesMinne, Player);

        // TODO: for 'if-not-active' strategy, add configurable min-time-left
        // TODO: combine 87/88 options
        var troub = strategy.Option(Track.Troubadour);
        var wantTroub = troub.As<TroubOption>() switch
        {
            TroubOption.Use87 or TroubOption.Use88 => true,
            TroubOption.Use87IfNotActive or TroubOption.Use88IfNotActive => Player.FindStatus(BRD.SID.Troubadour) == null && Player.FindStatus(MCH.SID.Tactician) == null && Player.FindStatus(DNC.SID.ShieldSamba) == null,
            _ => false
        };
        if (wantTroub)
        {
            Hints.ActionsToExecute.Push(ActionID.MakeSpell(BRD.AID.Troubadour), Player, troub.Priority(), troub.Value.ExpireIn);
        }
    }
}
