namespace BossMod.Autorotation;

public sealed class ClassASTUtility(IRotationModuleHost manager, Actor player) : RoleHealerUtility(manager, player)
{
    public enum Track { Helios = SharedTrack.Count, Lightspeed, BeneficII, EssentialDignity, AspectedBenefic, AspectedHelios, Synastry, CollectiveUnconscious, CelestialOpposition, EarthlyStar, CelestialIntersection, Horoscope, NeutralSect, Exaltation, Macrocosmos, SunSign }
    public enum StarOption { None, Use, End }
    public enum HoroscopeOption { None, Use, End }
    public enum MacrocosmosOption { None, Use, End }
    public enum HeliosOption { None, Use, UseEx }

    public static readonly ActionID IDLimitBreak3 = ActionID.MakeSpell(AST.AID.AstralStasis);

    public static RotationModuleDefinition Definition()
    {
        var res = new RotationModuleDefinition("辅助技能：AST", "为冷却规划提供辅助技能。仅可用于规划。", "冷却规划辅助", "Akechi", RotationModuleQuality.Ok, BitMask.Build((int)Class.AST), 100);
        DefineShared(res, IDLimitBreak3);

        DefineSimpleConfig(res, Track.Helios, "Helios", "阳星", 140, AST.AID.Helios);
        DefineSimpleConfig(res, Track.Lightspeed, "Lightspeed", "光速", 140, AST.AID.Lightspeed, 15); //Self oGCD, 60s CD (120s total), 2 charges, 15s effect duration
        DefineSimpleConfig(res, Track.BeneficII, "BeneficII", "福星", 100, AST.AID.BeneficII); //ST GCD heal
        DefineSimpleConfig(res, Track.EssentialDignity, "EssentialDignity", "先天禀赋", 140, AST.AID.EssentialDignity); //ST oGCD heal, 40s CD (120s Total), 3 charges
        DefineSimpleConfig(res, Track.AspectedBenefic, "AspectedBenefic", "吉星相位", 100, AST.AID.AspectedBenefic, 15); //ST GCD regen, 15s effect duration

        res.Define(Track.AspectedHelios).As<HeliosOption>("AspectedHelios", "阳星相位", 130) //AoE 15s GCD heal/regen, 15s effect duration
            .AddOption(HeliosOption.None, "禁用自动使用")
            .AddOption(HeliosOption.Use, "使用阳星相位", 1, 15, ActionTargets.Self, 40, 95)
            .AddOption(HeliosOption.UseEx, "使用阳星合相", 1, 15, ActionTargets.Self, 96)
            .AddAssociatedActions(AST.AID.AspectedHelios, AST.AID.HeliosConjunction);

        DefineSimpleConfig(res, Track.Synastry, "Synastry", "星位合图", 200, AST.AID.Synastry, 20); //ST oGCD "kardia"-like heal, 120s CD, 20s effect duration
        DefineSimpleConfig(res, Track.CollectiveUnconscious, "CollectiveUnconscious", "命运之轮", 100, AST.AID.CollectiveUnconscious, 5); //AoE oGCD mit/regen, 60s CD, 5s mitigation / 15s regen effect durations
        DefineSimpleConfig(res, Track.CelestialOpposition, "CelestialOpposition", "天星冲日", 100, AST.AID.CelestialOpposition, 15); //AoE oGCD heal/regen, 60s CD, 15s effect duration

        res.Define(Track.EarthlyStar).As<StarOption>("EarthlyStar", "地星", 200) //AoE GCD heal, 60s CD, 10s + 10s effect duration
            .AddOption(StarOption.None, "禁用自动使用")
            .AddOption(StarOption.Use, "使用地星", 60, 20, ActionTargets.Area, 62)
            .AddOption(StarOption.End, "使用星体爆轰", 0, 1, ActionTargets.Self, 62)
            .AddAssociatedActions(AST.AID.EarthlyStar, AST.AID.StellarDetonation);

        DefineSimpleConfig(res, Track.CelestialIntersection, "CelestialIntersection", "天星交错", 100, AST.AID.CelestialIntersection, 30); //ST oGCD heal/shield, 30s CD (60s Total), 2 charges

        res.Define(Track.Horoscope).As<HoroscopeOption>("Horoscope", "天宫图", 130) //Conditional AoE heal, 60s CD, 30s effect duration
            .AddOption(HoroscopeOption.None, "禁用自动使用")
            .AddOption(HoroscopeOption.Use, "使用天宫图", 60, 10, ActionTargets.Self, 76)
            .AddOption(HoroscopeOption.End, "发动天宫图的治疗效果", 0, 1, ActionTargets.Self, 76)
            .AddAssociatedActions(AST.AID.Horoscope, AST.AID.HoroscopeEnd);

        DefineSimpleConfig(res, Track.NeutralSect, "NeutralSect", "中间学派", 250, AST.AID.NeutralSect, 20); //Self oGCD buffs, 120s CD, 20s heal+ / 30s buffed Aspected casts effect duration
        DefineSimpleConfig(res, Track.Exaltation, "Exaltation", "擢升", 100, AST.AID.Exaltation, 8); //ST oGCD mit, 60s CD, 8s effect duration

        res.Define(Track.Macrocosmos).As<MacrocosmosOption>("Macrocosmos", "大宇宙", 300) //AoE GCD heal (after damage taken), 180s CD, 15s effect duration
            .AddOption(MacrocosmosOption.None, "禁用自动使用")
            .AddOption(MacrocosmosOption.Use, "使用大宇宙", 180, 15, ActionTargets.Self, 90, defaultPriority: ActionQueue.Priority.ManualGCD - 1)
            .AddOption(MacrocosmosOption.End, "使用小宇宙", 0, 1, ActionTargets.Self, 90)
            .AddAssociatedActions(AST.AID.Macrocosmos, AST.AID.MicrocosmosEnd);

        DefineSimpleConfig(res, Track.SunSign, "SunSign", "太阳星座", 290, AST.AID.SunSign, 15); //AoE oGCD mit (only can use when under NeutralSect), 15s effect duration

        return res;
    }

    // TODO: revise, this should be much simpler
    public override void Execute(StrategyValues strategy, Actor? primaryTarget, float estimatedAnimLockDelay, bool isMoving)
    {
        ExecuteShared(strategy, IDLimitBreak3, primaryTarget);
        ExecuteSimple(strategy.Option(Track.Lightspeed), AST.AID.Lightspeed, Player);
        ExecuteSimple(strategy.Option(Track.BeneficII), AST.AID.BeneficII, Player, 1.5f); // TODO[cast-time]: adjustment (swiftcast etc)
        ExecuteSimple(strategy.Option(Track.EssentialDignity), AST.AID.EssentialDignity, Player);
        ExecuteSimple(strategy.Option(Track.AspectedBenefic), AST.AID.AspectedBenefic, Player);
        ExecuteSimple(strategy.Option(Track.Synastry), AST.AID.Synastry, Player);
        ExecuteSimple(strategy.Option(Track.CollectiveUnconscious), AST.AID.CollectiveUnconscious, Player);
        ExecuteSimple(strategy.Option(Track.CelestialOpposition), AST.AID.CelestialOpposition, Player);
        ExecuteSimple(strategy.Option(Track.CelestialIntersection), AST.AID.CelestialIntersection, Player);
        ExecuteSimple(strategy.Option(Track.NeutralSect), AST.AID.NeutralSect, Player);
        ExecuteSimple(strategy.Option(Track.Exaltation), AST.AID.Exaltation, Player);
        ExecuteSimple(strategy.Option(Track.SunSign), AST.AID.SunSign, Player);

        var star = strategy.Option(Track.EarthlyStar);
        var starAction = star.As<StarOption>() switch
        {
            StarOption.Use => AST.AID.EarthlyStar,
            StarOption.End => AST.AID.StellarDetonation,
            _ => default
        };
        if (starAction != default)
        {
            Hints.ActionsToExecute.Push(ActionID.MakeSpell(starAction), null, star.Priority(), star.Value.ExpireIn, targetPos: ResolveTargetLocation(star.Value).ToVec3(Player.PosRot.Y));
        }

        //Aspected Helios full execution
        var heliosUp = StatusDetails(Player, AST.SID.AspectedHelios, Player.InstanceID).Left > 0.1f || StatusDetails(Player, AST.SID.HeliosConjunction, Player.InstanceID).Left > 0.1f;
        var helios = strategy.Option(Track.AspectedHelios);
        var heliosAction = helios.As<HeliosOption>() switch
        {
            HeliosOption.Use => AST.AID.AspectedHelios,
            HeliosOption.UseEx => AST.AID.HeliosConjunction,
            _ => default
        };
        if (heliosAction != default && !heliosUp)
        {
            Hints.ActionsToExecute.Push(ActionID.MakeSpell(heliosAction), Player, helios.Priority(), helios.Value.ExpireIn);
        }

        //Horoscope full execution
        var horo = strategy.Option(Track.Horoscope);
        var horoStrat = horo.As<HoroscopeOption>() switch
        {
            HoroscopeOption.Use => Player.FindStatus(AST.SID.Horoscope) == null,
            HoroscopeOption.End => Player.FindStatus(AST.SID.Horoscope) != null,
            _ => default
        };
        var horoAction = horo.As<HoroscopeOption>() switch
        {
            HoroscopeOption.Use => AST.AID.Horoscope,
            HoroscopeOption.End => AST.AID.HoroscopeEnd,
            _ => default
        };
        if (horoStrat != default && horoAction != default)
        {
            Hints.ActionsToExecute.Push(ActionID.MakeSpell(horoAction), Player, horo.Priority(), horo.Value.ExpireIn);
        }

        var cosmos = strategy.Option(Track.Macrocosmos);
        var cosmosStrat = cosmos.As<MacrocosmosOption>() switch
        {
            MacrocosmosOption.Use => Player.FindStatus(AST.SID.Macrocosmos) == null,
            MacrocosmosOption.End => Player.FindStatus(AST.SID.Macrocosmos) != null,
            _ => default
        };
        var cosmosAction = cosmos.As<MacrocosmosOption>() switch
        {
            MacrocosmosOption.Use => AST.AID.Macrocosmos,
            MacrocosmosOption.End => AST.AID.MicrocosmosEnd,
            _ => default
        };
        if (cosmosStrat != default)
        {
            Hints.ActionsToExecute.Push(ActionID.MakeSpell(cosmosAction), primaryTarget, cosmos.Priority(), cosmos.Value.ExpireIn);
        }
    }
}
