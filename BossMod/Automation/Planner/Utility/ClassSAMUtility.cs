namespace BossMod.Autorotation;

public sealed class ClassSAMUtility(IRotationModuleHost manager, Actor player) : RoleMeleeUtility(manager, player)
{
    public enum Track { ThirdEye = SharedTrack.Count }
    public enum EyeOption { None, ThirdEye, Tengentsu }

    public static readonly ActionID IDLimitBreak3 = ActionID.MakeSpell(SAM.AID.DoomOfTheLiving);

    public static RotationModuleDefinition Definition()
    {
        var res = new RotationModuleDefinition("辅助技能：SAM", "为冷却规划提供辅助技能。仅可用于规划。", "冷却规划辅助", "xan, Akechi", RotationModuleQuality.Good, BitMask.Build((int)Class.SAM), 100);
        DefineShared(res, IDLimitBreak3);

        res.Define(Track.ThirdEye).As<EyeOption>("ThirdEye", "心眼", 600)
            .AddOption(EyeOption.None, "禁用自动使用")
            .AddOption(EyeOption.ThirdEye, "使用心眼", 15, 4, ActionTargets.Self, 6, 81)
            .AddOption(EyeOption.Tengentsu, "使用天眼通", 15, 4, ActionTargets.Self, 82)
            .AddAssociatedActions(SAM.AID.ThirdEye, SAM.AID.Tengentsu);

        return res;
    }

    public override void Execute(StrategyValues strategy, Actor? primaryTarget, float estimatedAnimLockDelay, bool isMoving)
    {
        ExecuteShared(strategy, IDLimitBreak3, primaryTarget);

        var eye = strategy.Option(Track.ThirdEye);
        var eyeAction = eye.As<EyeOption>() switch
        {
            EyeOption.ThirdEye => SAM.AID.ThirdEye,
            EyeOption.Tengentsu => SAM.AID.Tengentsu,
            _ => default
        };
        if (eyeAction != default)
        {
            Hints.ActionsToExecute.Push(ActionID.MakeSpell(eyeAction), Player, eye.Priority(), eye.Value.ExpireIn);
        }
    }
}
