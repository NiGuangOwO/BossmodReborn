namespace BossMod.Autorotation;

public sealed class ClassPCTUtility(IRotationModuleHost manager, Actor player) : RoleCasterUtility(manager, player)
{
    public enum Track { TemperaCoat = SharedTrack.Count }
    public enum TemperaCoatOption { None, CoatOnly, CoatGrassaASAP, CoatGrassaWhenever }

    public static readonly ActionID IDLimitBreak3 = ActionID.MakeSpell(PCT.AID.ChromaticFantasy);

    public static RotationModuleDefinition Definition()
    {
        var res = new RotationModuleDefinition("辅助技能：PCT", "为冷却规划提供辅助技能。仅可用于规划。", "冷却规划辅助", "Akechi", RotationModuleQuality.Good, BitMask.Build((int)Class.PCT), 100);
        DefineShared(res, IDLimitBreak3);

        res.Define(Track.TemperaCoat).As<TemperaCoatOption>("Tempera Coat", "坦培拉涂层", 600)
            .AddOption(TemperaCoatOption.None, "禁用自动使用")
            .AddOption(TemperaCoatOption.CoatOnly, "只使用坦培拉涂层，即使油性坦培拉涂层可用", 60, 10, ActionTargets.Self, 10)
            .AddOption(TemperaCoatOption.CoatGrassaASAP, "尽快使用坦培拉涂层和油性坦培拉涂层，无视读条和插入时机", 90, 10, ActionTargets.Self, 88)
            .AddOption(TemperaCoatOption.CoatGrassaWhenever, "可插入能力技或未咏唱时使用坦培拉涂层和油性坦培拉涂层", 90, 10, ActionTargets.Self, 88)
            .AddAssociatedActions(PCT.AID.TemperaCoat, PCT.AID.TemperaGrassa);

        return res;
    }

    public override void Execute(StrategyValues strategy, Actor? primaryTarget, float estimatedAnimLockDelay, bool isMoving)
    {
        ExecuteShared(strategy, IDLimitBreak3, primaryTarget);

        var tempera = strategy.Option(Track.TemperaCoat);
        var temperaStrat = tempera.As<TemperaCoatOption>();
        if (temperaStrat != TemperaCoatOption.None)
        {
            var canCoat = ActionUnlocked(ActionID.MakeSpell(PCT.AID.TemperaCoat)) && World.Client.Cooldowns[ActionDefinitions.Instance.Spell(PCT.AID.TemperaCoat)!.MainCooldownGroup].Remaining < 0.6f;
            var hasCoat = StatusDetails(Player, PCT.SID.TemperaCoat, Player.InstanceID).Left > 0.1f;
            var canGrassa = ActionUnlocked(ActionID.MakeSpell(PCT.AID.TemperaGrassa)) && hasCoat;
            var hasGrassa = StatusDetails(Player, PCT.SID.TemperaGrassa, Player.InstanceID).Left > 0.1f;
            if (temperaStrat == TemperaCoatOption.CoatOnly)
            {
                if (canCoat && (!hasCoat || !hasGrassa))
                {
                    Hints.ActionsToExecute.Push(ActionID.MakeSpell(PCT.AID.TemperaCoat), Player, tempera.Priority(), tempera.Value.ExpireIn);
                }
            }
            if (temperaStrat == TemperaCoatOption.CoatGrassaASAP)
            {
                if (canCoat && !hasCoat)
                {
                    Hints.ActionsToExecute.Push(ActionID.MakeSpell(PCT.AID.TemperaCoat), Player, tempera.Priority() + 2000, tempera.Value.ExpireIn); // TODO: revise, this is bad, utility modules should not arbitrarily adjust priorities
                }

                if (canGrassa && !hasGrassa)
                {
                    Hints.ActionsToExecute.Push(ActionID.MakeSpell(PCT.AID.TemperaGrassa), Player, tempera.Priority() + 2000, tempera.Value.ExpireIn); // TODO: revise, this is bad, utility modules should not arbitrarily adjust priorities
                }
            }
            if (temperaStrat == TemperaCoatOption.CoatGrassaWhenever)
            {
                if (canCoat && !hasCoat)
                {
                    Hints.ActionsToExecute.Push(ActionID.MakeSpell(PCT.AID.TemperaCoat), Player, tempera.Priority(), tempera.Value.ExpireIn);
                }

                if (canGrassa && !hasGrassa)
                {
                    Hints.ActionsToExecute.Push(ActionID.MakeSpell(PCT.AID.TemperaGrassa), Player, tempera.Priority(), tempera.Value.ExpireIn);
                }
            }
        }
    }
}
