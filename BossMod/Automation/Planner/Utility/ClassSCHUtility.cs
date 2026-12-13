namespace BossMod.Autorotation;

public sealed class ClassSCHUtility(IRotationModuleHost manager, Actor player) : RoleHealerUtility(manager, player)
{
    public enum Track { WhisperingDawn = SharedTrack.Count, Adloquium, Succor, FeyIllumination, Lustrate, SacredSoil, Indomitability, DeploymentTactics, EmergencyTactics, Dissipation, Excogitation, Aetherpact, Recitation, FeyBlessing, Consolation, Protraction, Expedient, Seraphism, Seraph }
    public enum SuccorOption { None, Succor, Concitation }
    public enum SacredSoilOption { None, Use, UseEx }
    public enum DeployOption { None, Use, UseEx }
    public enum AetherpactOption { None, Use, End }
    public enum RecitationOption { None, Use, UseEx }

    public static readonly ActionID IDLimitBreak3 = ActionID.MakeSpell(SCH.AID.AngelFeathers);

    public static RotationModuleDefinition Definition()
    {
        var res = new RotationModuleDefinition("辅助技能：SCH", "为冷却规划提供辅助技能。仅可用于规划。", "冷却规划辅助", "Akechi", RotationModuleQuality.Ok, BitMask.Build((int)Class.SCH), 100);
        DefineShared(res, IDLimitBreak3);

        DefineSimpleConfig(res, Track.WhisperingDawn, "Whispering Dawn", "仙光的低语", 140, SCH.AID.WhisperingDawn, 21);
        DefineSimpleConfig(res, Track.Adloquium, "Adloquium", "鼓舞激励之策", 100, SCH.AID.Adloquium, 30);

        res.Define(Track.Succor).As<SuccorOption>("Succor", "士气高扬之策", 200)
            .AddOption(SuccorOption.None, "禁用自动使用")
            .AddOption(SuccorOption.Succor, "使用士气高扬之策", 2, 30, ActionTargets.Self, 35, 95, ActionQueue.Priority.VeryHigh)
            .AddOption(SuccorOption.Concitation, "使用意气轩昂之策", 2, 30, ActionTargets.Self, 96, defaultPriority: ActionQueue.Priority.VeryHigh)
            .AddAssociatedActions(SCH.AID.Succor, SCH.AID.Concitation);

        DefineSimpleConfig(res, Track.FeyIllumination, "Fey Illumination", "异想的幻光", 240, SCH.AID.FeyIllumination, 20);
        DefineSimpleConfig(res, Track.Lustrate, "Lustrate", "生命活性法", 150, SCH.AID.Lustrate);

        res.Define(Track.SacredSoil).As<SacredSoilOption>("Sacred Soil", "野战治疗阵", 200)
            .AddOption(SacredSoilOption.None, "禁用自动使用")
            .AddOption(SacredSoilOption.Use, "使用野战治疗阵", 30, 15, ActionTargets.Area, 50, 77)
            .AddOption(SacredSoilOption.UseEx, "使用强化后的野战治疗阵", 30, 15, ActionTargets.Area, 78)
            .AddAssociatedActions(SCH.AID.SacredSoil);

        DefineSimpleConfig(res, Track.Indomitability, "Indomitability", "不屈不挠之策", 90, SCH.AID.Indomitability);

        res.Define(Track.DeploymentTactics).As<DeployOption>("DeploymentTactics", "展开战术", 150)
            .AddOption(DeployOption.None, "禁用自动使用")
            .AddOption(DeployOption.Use, "使用展开战术", 120, 0, ActionTargets.Self, 56, 87)
            .AddOption(DeployOption.UseEx, "使用强化后的展开战术", 90, 0, ActionTargets.Self, 88)
            .AddAssociatedActions(SCH.AID.DeploymentTactics);

        DefineSimpleConfig(res, Track.EmergencyTactics, "EmergencyTactics", "应急战术", 100, SCH.AID.EmergencyTactics, 15);
        DefineSimpleConfig(res, Track.Dissipation, "Dissipation", "转化", 290, SCH.AID.Dissipation, 30);
        DefineSimpleConfig(res, Track.Excogitation, "Excogitation", "深谋远虑之策", 100, SCH.AID.Excogitation, 45);

        res.Define(Track.Aetherpact).As<AetherpactOption>("Aetherpact", "以太契约", 300)
            .AddOption(AetherpactOption.None, "禁用自动使用")
            .AddOption(AetherpactOption.Use, "使用以太契约", 0, 0, ActionTargets.Self | ActionTargets.Party, 70)
            .AddOption(AetherpactOption.End, "结束以太契约", 0, 0, ActionTargets.Self | ActionTargets.Party, 70)
            .AddAssociatedActions(SCH.AID.Aetherpact, SCH.AID.DissolveUnion);

        res.Define(Track.Recitation).As<RecitationOption>("Recitation", "秘策", 130)
            .AddOption(RecitationOption.None, "禁用自动使用")
            .AddOption(RecitationOption.Use, "使用秘策", 90, 0, ActionTargets.Self, 74, 97)
            .AddOption(RecitationOption.UseEx, "使用强化后的秘策", 60, 0, ActionTargets.Self, 98)
            .AddAssociatedActions(SCH.AID.Recitation);

        DefineSimpleConfig(res, Track.FeyBlessing, "FeyBlessing", "异想的祥光", 120, SCH.AID.FeyBlessing);
        DefineSimpleConfig(res, Track.Consolation, "Consolation", "慰藉", 80, SCH.AID.Consolation, 30);
        DefineSimpleConfig(res, Track.Protraction, "Protraction", "生命回生法", 110, SCH.AID.Protraction, 10);
        DefineSimpleConfig(res, Track.Expedient, "Expedient", "疾风怒涛之计", 200, SCH.AID.Expedient, 20);
        DefineSimpleConfig(res, Track.Seraphism, "Seraphism", "炽天附体", 300, SCH.AID.Seraphism, 20);
        DefineSimpleConfig(res, Track.Seraph, "Seraph", "炽天召唤", 300, SCH.AID.SummonSeraph, 20);

        return res;
    }

    // TODO: revise, this should be much simpler
    public override void Execute(StrategyValues strategy, Actor? primaryTarget, float estimatedAnimLockDelay, bool isMoving)
    {
        ExecuteShared(strategy, IDLimitBreak3, primaryTarget);
        ExecuteSimple(strategy.Option(Track.WhisperingDawn), SCH.AID.WhisperingDawn, Player);
        ExecuteSimple(strategy.Option(Track.Adloquium), SCH.AID.Adloquium, Player, 2); // TODO[cast-time]: adjustment (swiftcast etc)
        ExecuteSimple(strategy.Option(Track.FeyIllumination), SCH.AID.FeyIllumination, Player);
        ExecuteSimple(strategy.Option(Track.Indomitability), SCH.AID.Indomitability, Player);
        ExecuteSimple(strategy.Option(Track.EmergencyTactics), SCH.AID.EmergencyTactics, Player);
        ExecuteSimple(strategy.Option(Track.Dissipation), SCH.AID.Dissipation, primaryTarget);
        ExecuteSimple(strategy.Option(Track.Excogitation), SCH.AID.Excogitation, Player);
        ExecuteSimple(strategy.Option(Track.FeyBlessing), SCH.AID.FeyBlessing, Player);
        ExecuteSimple(strategy.Option(Track.Consolation), SCH.AID.Consolation, Player);
        ExecuteSimple(strategy.Option(Track.Protraction), SCH.AID.Protraction, Player);
        ExecuteSimple(strategy.Option(Track.Expedient), SCH.AID.Expedient, Player);
        ExecuteSimple(strategy.Option(Track.Seraphism), SCH.AID.Seraphism, Player);
        ExecuteSimple(strategy.Option(Track.Seraph), SCH.AID.SummonSeraph, Player);

        var shieldUp = StatusDetails(Player, SCH.SID.Galvanize, Player.InstanceID).Left > 0.1f || StatusDetails(Player, SGE.SID.EukrasianPrognosis, Player.InstanceID).Left > 0.1f;
        var succ = strategy.Option(Track.Succor);
        var succAction = succ.As<SuccorOption>() switch
        {
            SuccorOption.Succor => SCH.AID.Succor,
            SuccorOption.Concitation => SCH.AID.Concitation,
            _ => default
        };
        if (succAction != default && !shieldUp)
        {
            Hints.ActionsToExecute.Push(ActionID.MakeSpell(succAction), Player, succ.Priority(), succ.Value.ExpireIn, castTime: 2); // TODO[cast-time]: adjustment (swiftcast etc)
        }

        var soil = strategy.Option(Track.SacredSoil);
        var soilAction = soil.As<SacredSoilOption>() switch
        {
            SacredSoilOption.Use or SacredSoilOption.UseEx => SCH.AID.SacredSoil,
            _ => default
        };
        if (soilAction != default)
        {
            Hints.ActionsToExecute.Push(ActionID.MakeSpell(soilAction), null, soil.Priority(), soil.Value.ExpireIn, targetPos: ResolveTargetLocation(soil.Value).ToVec3(Player.PosRot.Y));
        }

        var deploy = strategy.Option(Track.DeploymentTactics);
        if (deploy.As<DeployOption>() != DeployOption.None)
        {
            Hints.ActionsToExecute.Push(ActionID.MakeSpell(SCH.AID.DeploymentTactics), Player, deploy.Priority(), deploy.Value.ExpireIn);
        }

        var pact = strategy.Option(Track.Aetherpact);
        var pactStrat = pact.As<AetherpactOption>();
        var pactTarget = ResolveTarget(pact.Value) ?? primaryTarget ?? Player;
        var juicing = pactTarget.FindStatus(SCH.SID.FeyUnion) != null;
        if (pactStrat != AetherpactOption.None)
        {
            if (pactStrat == AetherpactOption.Use && !juicing)
            {
                Hints.ActionsToExecute.Push(ActionID.MakeSpell(SCH.AID.Aetherpact), pactTarget, pact.Priority(), pact.Value.ExpireIn);
            }

            if (pactStrat == AetherpactOption.End && juicing)
            {
                Hints.ActionsToExecute.Push(ActionID.MakeSpell(SCH.AID.DissolveUnion), pactTarget, pact.Priority(), pact.Value.ExpireIn);
            }
        }

        var recit = strategy.Option(Track.Recitation);
        if (recit.As<RecitationOption>() != RecitationOption.None)
        {
            Hints.ActionsToExecute.Push(ActionID.MakeSpell(SCH.AID.Recitation), Player, recit.Priority(), recit.Value.ExpireIn);
        }
    }
}
