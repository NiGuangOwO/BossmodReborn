namespace BossMod.Autorotation;

public sealed class ClassSGEUtility(IRotationModuleHost manager, Actor player) : RoleHealerUtility(manager, player)
{
    public enum Track { Kardia = SharedTrack.Count, Physis, Eukrasia, Diagnosis, Prognosis, Druochole, Kerachole, Ixochole, Zoe, Pepsis, Taurochole, Haima, Rhizomata, Holos, Panhaima, Krasis, Pneuma, Philosophia, Icarus }
    public enum KardiaOption { None, Kardia, Soteria }
    public enum DiagnosisOption { None, Use, UseED }
    public enum PrognosisOption { None, Use, UseEP, UseEPEx }
    public enum PhysisOption { None, Use, UseEx }
    public enum ZoeOption { None, Use, UseEx }
    public enum DashStrategy { None, GapClose }

    public static readonly ActionID IDLimitBreak3 = ActionID.MakeSpell(SGE.AID.TechneMakre);

    public static RotationModuleDefinition Definition()
    {
        var res = new RotationModuleDefinition("辅助技能：SGE", "为冷却规划提供辅助技能。仅可用于规划。", "冷却规划辅助", "Akechi", RotationModuleQuality.Ok, BitMask.Build((int)Class.SGE), 100); //How we're planning our skills listed below
        DefineShared(res, IDLimitBreak3); //Shared Healer actions

        res.Define(Track.Kardia).As<KardiaOption>("Kardia", "心关", 200) //Kardia & Soteria
            .AddOption(KardiaOption.None, "禁用自动使用")
            .AddOption(KardiaOption.Kardia, "使用心关", 5, 0, ActionTargets.Self | ActionTargets.Party, 4)
            .AddOption(KardiaOption.Soteria, "使用拯救", 60, 15, ActionTargets.Self, 35)
            .AddAssociatedActions(SGE.AID.Kardia, SGE.AID.Soteria);

        res.Define(Track.Physis).As<PhysisOption>("Physis", "自生", 200) //Physis
            .AddOption(PhysisOption.None, "禁用自动使用")
            .AddOption(PhysisOption.Use, "使用自生", 60, 15, ActionTargets.Self, 20, 59)
            .AddOption(PhysisOption.UseEx, "使用自生II", 60, 15, ActionTargets.Self, 60)
            .AddAssociatedActions(SGE.AID.Physis, SGE.AID.PhysisII);

        DefineSimpleConfig(res, Track.Eukrasia, "Eukrasia", "均衡", 110, SGE.AID.Eukrasia); //Eukrasia (spell only)

        res.Define(Track.Diagnosis).As<DiagnosisOption>("Diagnosis", "诊断", 200) //Diagnosis & EukrasianDiagnosis
            .AddOption(DiagnosisOption.None, "禁用自动使用")
            .AddOption(DiagnosisOption.Use, "使用普通诊断", 0, 0, ActionTargets.Self | ActionTargets.Party, 2)
            .AddOption(DiagnosisOption.UseED, "使用均衡诊断", 0, 30, ActionTargets.Self | ActionTargets.Party, 30)
            .AddAssociatedActions(SGE.AID.Diagnosis, SGE.AID.EukrasianDiagnosis);

        res.Define(Track.Prognosis).As<PrognosisOption>("Prognosis", "预后", 200) //Prognosis & EukrasianPrognosis
            .AddOption(PrognosisOption.None, "禁用自动使用")
            .AddOption(PrognosisOption.Use, "使用普通预后", 0, 0, ActionTargets.Self, 2)
            .AddOption(PrognosisOption.UseEP, "使用均衡预后", 0, 30, ActionTargets.Self, 30, 95)
            .AddOption(PrognosisOption.UseEPEx, "使用均衡预后II", 0, 30, ActionTargets.Self, 96)
            .AddAssociatedActions(SGE.AID.Prognosis, SGE.AID.EukrasianPrognosis, SGE.AID.EukrasianPrognosisII);

        DefineSimpleConfig(res, Track.Druochole, "Druochole", "灵橡清汁", 150, SGE.AID.Druochole); //Druochole
        DefineSimpleConfig(res, Track.Kerachole, "Kerachole", "坚角清汁", 180, SGE.AID.Kerachole, 15); //Kerachole
        DefineSimpleConfig(res, Track.Ixochole, "Ixochole", "寄生清汁", 190, SGE.AID.Ixochole); //Ixochole

        res.Define(Track.Zoe).As<ZoeOption>("Zoe", "活化", 200) //Zoe
            .AddOption(ZoeOption.None, "禁用自动使用")
            .AddOption(ZoeOption.Use, "使用活化", 120, 30, ActionTargets.Self, 56, 87)
            .AddOption(ZoeOption.UseEx, "使用强化后的活化", 90, 30, ActionTargets.Self, 88)
            .AddAssociatedActions(SGE.AID.Zoe);

        DefineSimpleConfig(res, Track.Pepsis, "Pepsis", "消化", 170, SGE.AID.Pepsis); //Pepsis
        DefineSimpleConfig(res, Track.Taurochole, "Taurochole", "白牛清汁", 200, SGE.AID.Taurochole, 15); //Taurchole
        DefineSimpleConfig(res, Track.Haima, "Haima", "输血", 100, SGE.AID.Haima, 15); //Haima
        DefineSimpleConfig(res, Track.Rhizomata, "Rhizomata", "根素", 230, SGE.AID.Rhizomata); //Rhizomata
        DefineSimpleConfig(res, Track.Holos, "Holos", "整体论", 240, SGE.AID.Holos, 20); //Holos
        DefineSimpleConfig(res, Track.Panhaima, "Panhaima", "泛输血", 250, SGE.AID.Panhaima, 15); //Panhaima
        DefineSimpleConfig(res, Track.Krasis, "Krasis", "混合", 210, SGE.AID.Krasis, 10); //Krasis
        DefineSimpleConfig(res, Track.Pneuma, "Pneuma", "魂灵风息", 220, SGE.AID.Pneuma); //Pneuma
        DefineSimpleConfig(res, Track.Philosophia, "Philosophia", "智慧之爱", 260, SGE.AID.Philosophia, 20); //Philosophia

        res.Define(Track.Icarus).As<DashStrategy>("Icarus", "神翼", 20)
            .AddOption(DashStrategy.None, "禁用")
            .AddOption(DashStrategy.GapClose, "超出近战范围时用来接近目标", 45, 0, ActionTargets.Party | ActionTargets.Hostile, 45)
            .AddAssociatedActions(SGE.AID.Icarus);

        return res;
    }

    public override void Execute(StrategyValues strategy, Actor? primaryTarget, float estimatedAnimLockDelay, bool isMoving) //How we're executing our skills listed below
    {
        ExecuteShared(strategy, IDLimitBreak3, primaryTarget);
        ExecuteSimple(strategy.Option(Track.Eukrasia), SGE.AID.Eukrasia, Player);
        ExecuteSimple(strategy.Option(Track.Druochole), SGE.AID.Druochole, primaryTarget ?? Player);
        ExecuteSimple(strategy.Option(Track.Kerachole), SGE.AID.Kerachole, Player);
        ExecuteSimple(strategy.Option(Track.Ixochole), SGE.AID.Ixochole, Player);
        ExecuteSimple(strategy.Option(Track.Pepsis), SGE.AID.Pepsis, Player);
        ExecuteSimple(strategy.Option(Track.Taurochole), SGE.AID.Taurochole, primaryTarget ?? Player);
        ExecuteSimple(strategy.Option(Track.Haima), SGE.AID.Haima, primaryTarget ?? Player);
        ExecuteSimple(strategy.Option(Track.Rhizomata), SGE.AID.Rhizomata, Player);
        ExecuteSimple(strategy.Option(Track.Holos), SGE.AID.Holos, Player);
        ExecuteSimple(strategy.Option(Track.Panhaima), SGE.AID.Panhaima, Player);
        ExecuteSimple(strategy.Option(Track.Krasis), SGE.AID.Krasis, Player);
        ExecuteSimple(strategy.Option(Track.Philosophia), SGE.AID.Philosophia, Player);

        if (World.Client.Cooldowns[ActionDefinitions.Instance.Spell(SGE.AID.Pneuma)!.MainCooldownGroup].Remaining < 0.6f)
        {
            ExecuteSimple(strategy.Option(Track.Pneuma), SGE.AID.Pneuma, primaryTarget);
        }

        //Kardia full execution
        var kardia = strategy.Option(Track.Kardia);
        var kardiaStrat = kardia.As<KardiaOption>();
        if (kardiaStrat != KardiaOption.None)
        {
            var kardiaTarget = ResolveTarget(kardia.Value) ?? primaryTarget ?? Player;
            var hasKardia = kardiaTarget.FindStatus(SGE.SID.Kardia) != null;
            if (kardiaStrat == KardiaOption.Kardia && !hasKardia)
            {
                Hints.ActionsToExecute.Push(ActionID.MakeSpell(SGE.AID.Kardia), kardiaTarget, kardia.Priority(), kardia.Value.ExpireIn);
            }

            if (kardiaStrat == KardiaOption.Soteria)
            {
                Hints.ActionsToExecute.Push(ActionID.MakeSpell(SGE.AID.Soteria), Player, kardia.Priority(), kardia.Value.ExpireIn);
            }
        }

        //Diagnosis full execution
        var hasEukrasia = Player.FindStatus(SGE.SID.Eukrasia) != null;
        var ed = strategy.Option(Track.Diagnosis);
        var edStrat = ed.As<DiagnosisOption>();
        if (edStrat != DiagnosisOption.None)
        {
            if (edStrat == DiagnosisOption.Use)
            {
                Hints.ActionsToExecute.Push(ActionID.MakeSpell(SGE.AID.Diagnosis), primaryTarget, ed.Priority(), ed.Value.ExpireIn, castTime: ActionDefinitions.Instance.Spell(SGE.AID.Diagnosis)!.CastTime);
            }
            if (edStrat == DiagnosisOption.UseED)
            {
                if (!hasEukrasia)
                {
                    Hints.ActionsToExecute.Push(ActionID.MakeSpell(SGE.AID.Eukrasia), Player, ed.Priority(), ed.Value.ExpireIn);
                }

                if (hasEukrasia)
                {
                    Hints.ActionsToExecute.Push(ActionID.MakeSpell(SGE.AID.EukrasianDiagnosis), ResolveTarget(ed.Value) ?? primaryTarget ?? Player, ed.Priority(), ed.Value.ExpireIn);
                }
            }
        }

        //Prognosis full execution
        var shieldUp = StatusDetails(Player, SCH.SID.Galvanize, Player.InstanceID).Left > 0.1f || StatusDetails(Player, SGE.SID.EukrasianPrognosis, Player.InstanceID).Left > 0.1f;
        var ep = strategy.Option(Track.Prognosis);
        var epStrat = ep.As<PrognosisOption>();
        if (epStrat != PrognosisOption.None)
        {
            if (epStrat == PrognosisOption.Use)
            {
                Hints.ActionsToExecute.Push(ActionID.MakeSpell(SGE.AID.Prognosis), Player, ep.Priority(), ep.Value.ExpireIn, castTime: ActionDefinitions.Instance.Spell(SGE.AID.Prognosis)!.CastTime);
            }
            if (epStrat is PrognosisOption.UseEP or PrognosisOption.UseEPEx)
            {
                if (!hasEukrasia)
                {
                    Hints.ActionsToExecute.Push(ActionID.MakeSpell(SGE.AID.Eukrasia), Player, ep.Priority(), ep.Value.ExpireIn);
                }

                if (hasEukrasia && !shieldUp)
                {
                    Hints.ActionsToExecute.Push(ActionID.MakeSpell(SGE.AID.EukrasianPrognosis), Player, ep.Priority(), ep.Value.ExpireIn);
                }
            }
        }

        //Physis execution
        var physis = strategy.Option(Track.Physis);
        if (physis.As<PhysisOption>() != PhysisOption.None)
        {
            Hints.ActionsToExecute.Push(ActionID.MakeSpell(SGE.AID.Physis), Player, physis.Priority(), physis.Value.ExpireIn);
        }

        //Zoe execution
        var zoe = strategy.Option(Track.Zoe);
        if (zoe.As<ZoeOption>() != ZoeOption.None)
        {
            Hints.ActionsToExecute.Push(ActionID.MakeSpell(SGE.AID.Zoe), Player, zoe.Priority(), zoe.Value.ExpireIn);
        }

        //Icarus execution
        var dash = strategy.Option(Track.Icarus);
        var dashStrategy = strategy.Option(Track.Icarus).As<DashStrategy>();
        var dashTarget = ResolveTarget(dash.Value) ?? primaryTarget; //Smart-Targeting
        var distance = Player.DistanceToHitbox(dashTarget);
        var shouldDash = dashStrategy switch
        {
            DashStrategy.None => false,
            DashStrategy.GapClose => distance is > 3f and <= 20f,
            _ => false,
        };
        if (shouldDash)
        {
            Hints.ActionsToExecute.Push(ActionID.MakeSpell(SGE.AID.Icarus), dashTarget, dash.Priority(), dash.Value.ExpireIn);
        }
    }
}
