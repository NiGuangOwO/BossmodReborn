using BossMod.Autorotation.xan;
using BossMod.SAM;

namespace BossMod.Autorotation.Standard.xan.Utility;

public class ThirdEye(RotationModuleManager manager, Actor player) : Attackxan<AID, TraitID, ThirdEye.Strategy>(manager, player)
{
    public struct Strategy
    {
        [Track(Actions = [AID.ThirdEye, AID.Tengentsu])]
        public Track<ThirdEyeStrategy> ThirdEye;
    }

    public enum ThirdEyeStrategy
    {
        [Option("在预计伤害来临前约 3 秒使用", Cooldown = 15, Effect = 4)]
        Automatic,
        [Option("在预计伤害来临前 4 秒使用", Cooldown = 15, Effect = 4)]
        AutoMax,
        [Option("禁用")]
        Delay
    }

    public static RotationModuleDefinition Definition()
    {
        return new RotationModuleDefinition("自动开启心眼", "受到伤害前使用心眼", "辅助功能（xan）", "xan", RotationModuleQuality.Excellent, BitMask.Build(Class.SAM), 100, 6).WithStrategies<Strategy>();
    }

    public override void Exec(in Strategy strategy, AIHints.Enemy? primaryTarget)
    {
        if (Player.FindStatus(SID.Meditate) != null)
            return;

        var advance = strategy.ThirdEye.Value switch
        {
            ThirdEyeStrategy.Automatic => 3,
            ThirdEyeStrategy.AutoMax => 4,
            _ => 0
        };

        if (advance > 0 && Hints.PredictedDamage.Any(x => x.Players[0] && x.Activation < World.FutureTime(advance)))
            PushOGCD(AID.ThirdEye, Player, -100);

        if (Hints.PotentialTargets.Any(t => t.Actor.TargetID == Player.InstanceID && t.Actor.CastInfo == null && t.Actor.DistanceToHitbox(Player) < 6))
            PushOGCD(AID.ThirdEye, Player, -100);
    }
}
