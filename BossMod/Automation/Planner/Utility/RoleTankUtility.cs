namespace BossMod.Autorotation;

// base class that simplifies implementation of tank utility modules, contains shared track definitions
public abstract class RoleTankUtility(IRotationModuleHost manager, Actor player) : GenericUtility(manager, player)
{
    public enum SharedTrack { Sprint, LB, Rampart, LowBlow, Provoke, Interject, Reprisal, Shirk, ArmsLength, Stance, Count }
    public enum ReprisalOption { None, Use, UseEx }
    public enum StanceOption { None, Apply, Remove }

    protected static void DefineShared(RotationModuleDefinition def, ActionID lb3, ActionID stanceApply, ActionID stanceRemove)
    {
        DefineSimpleConfig(def, SharedTrack.Sprint, "Sprint", "冲刺", 100, ClassShared.AID.Sprint, 10);

        DefineLimitBreak(def, SharedTrack.LB, ActionTargets.Self, 10, 15, 8)
            .AddAssociatedActions(ClassShared.AID.ShieldWall, ClassShared.AID.Stronghold)
            .AddAssociatedAction(lb3);

        DefineSimpleConfig(def, SharedTrack.Rampart, "Rampart", "铁壁", 500, ClassShared.AID.Rampart, 20);
        DefineSimpleConfig(def, SharedTrack.LowBlow, "LowBlow", "下踢", -100, ClassShared.AID.LowBlow, 5);
        DefineSimpleConfig(def, SharedTrack.Provoke, "Provoke", "挑衅", 200, ClassShared.AID.Provoke);
        DefineSimpleConfig(def, SharedTrack.Interject, "Interject", "插言", -50, ClassShared.AID.Interject);

        // TODO: combine standard/ex options
        // TODO: add 'if-not-active' strategy with configurable min-time-left
        def.Define(SharedTrack.Reprisal).As<ReprisalOption>("Reprisal", "雪仇", 250)
            .AddOption(ReprisalOption.None, "禁用自动使用")
            .AddOption(ReprisalOption.Use, "使用雪仇（10 秒）", 60, 10, ActionTargets.Self, 22, 97)
            .AddOption(ReprisalOption.UseEx, "使用雪仇（15 秒）", 60, 15, ActionTargets.Self, 98)
            .AddAssociatedActions(ClassShared.AID.Reprisal);

        DefineSimpleConfig(def, SharedTrack.Shirk, "Shirk", "退避", 150, ClassShared.AID.Shirk);
        DefineSimpleConfig(def, SharedTrack.ArmsLength, "ArmsLength", "亲疏自行", 300, ClassShared.AID.ArmsLength, 6); // note: secondary effect 15s

        def.Define(SharedTrack.Stance).As<StanceOption>("Stance", "盾姿", 5)
            .AddOption(StanceOption.None, "保持当前盾姿状态")
            .AddOption(StanceOption.Apply, "盾姿未开启时启用", 2)
            .AddOption(StanceOption.Remove, "已开启盾姿时关闭", 1)
            .AddAssociatedAction(stanceApply)
            .AddAssociatedAction(stanceRemove);
    }

    protected void ExecuteShared(StrategyValues strategy, ActionID lb3, ActionID stanceApply, ActionID stanceRemove, uint stanceStatus, Actor? primaryTarget)
    {
        ExecuteSimple(strategy.Option(SharedTrack.Sprint), ClassShared.AID.Sprint, Player);
        ExecuteSimple(strategy.Option(SharedTrack.Rampart), ClassShared.AID.Rampart, Player);
        ExecuteSimple(strategy.Option(SharedTrack.LowBlow), ClassShared.AID.LowBlow, primaryTarget);
        ExecuteSimple(strategy.Option(SharedTrack.Provoke), ClassShared.AID.Provoke, primaryTarget);
        ExecuteSimple(strategy.Option(SharedTrack.Interject), ClassShared.AID.Interject, primaryTarget);
        ExecuteSimple(strategy.Option(SharedTrack.Shirk), ClassShared.AID.Shirk, CoTank());
        ExecuteSimple(strategy.Option(SharedTrack.ArmsLength), ClassShared.AID.ArmsLength, Player);

        var stance = strategy.Option(SharedTrack.Stance);
        var stanceOption = stance.As<StanceOption>();
        if (stanceOption != StanceOption.None)
        {
            var haveStance = Player.FindStatus(stanceStatus) != null;
            var wantStance = stanceOption == StanceOption.Apply;
            if (haveStance != wantStance)
            {
                Hints.ActionsToExecute.Push(wantStance ? stanceApply : stanceRemove, Player, stance.Priority(), stance.Value.ExpireIn);
            }
        }

        var reprisal = strategy.Option(SharedTrack.Reprisal);
        if (reprisal.As<ReprisalOption>() != ReprisalOption.None)
        {
            Hints.ActionsToExecute.Push(ActionID.MakeSpell(ClassShared.AID.Reprisal), Player, reprisal.Priority(), reprisal.Value.ExpireIn);
        }

        var lb = strategy.Option(SharedTrack.LB);
        var lbLevel = LBLevelToExecute(lb.As<LBOption>());
        if (lbLevel > 0)
        {
            Hints.ActionsToExecute.Push(lbLevel == 3 ? lb3 : ActionID.MakeSpell(lbLevel == 2 ? ClassShared.AID.Stronghold : ClassShared.AID.ShieldWall), Player, lb.Priority(), lb.Value.ExpireIn);
        }
    }

    protected Actor? CoTank()
    {
        foreach (var a in World.Party.WithoutSlot())
        {
            if (a != Player && a.Role == Role.Tank)
            {
                return a;
            }
        }
        return null;
    }
}
