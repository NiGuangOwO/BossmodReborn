namespace BossMod.Autorotation;

public sealed class ClassWARUtility(IRotationModuleHost manager, Actor player) : RoleTankUtility(manager, player)
{
    public enum Track { Thrill = SharedTrack.Count, Vengeance, Holmgang, Bloodwhetting, Equilibrium, ShakeItOff }
    public enum BWOption { None, Bloodwhetting, RawIntuition, NascentFlash }
    public enum VengOption { None, Vengeance, Damnation }

    public static readonly ActionID IDLimitBreak3 = ActionID.MakeSpell(WAR.AID.LandWaker);
    public static readonly ActionID IDStanceApply = ActionID.MakeSpell(WAR.AID.Defiance);
    public static readonly ActionID IDStanceRemove = ActionID.MakeSpell(WAR.AID.ReleaseDefiance);

    public static RotationModuleDefinition Definition()
    {
        var res = new RotationModuleDefinition("辅助技能：WAR", "为冷却规划提供辅助技能。仅可用于规划。", "冷却规划辅助", "veyn", RotationModuleQuality.Good, BitMask.Build((int)Class.WAR), 100);
        DefineShared(res, IDLimitBreak3, IDStanceApply, IDStanceRemove);

        DefineSimpleConfig(res, Track.Thrill, "ThrillOfBattle", "战栗", 450, WAR.AID.ThrillOfBattle, 10);

        res.Define(Track.Vengeance).As<VengOption>("Vengeance", "复仇", 550)
            .AddOption(VengOption.None, "禁用自动使用")
            .AddOption(VengOption.Vengeance, "使用复仇", 120, 15, ActionTargets.Self, 38, 91)
            .AddOption(VengOption.Damnation, "使用戮罪", 120, 15, ActionTargets.Self, 92)
            .AddAssociatedActions(WAR.AID.Vengeance, WAR.AID.Damnation);

        DefineSimpleConfig(res, Track.Holmgang, "Holmgang", "死斗", 400, WAR.AID.Holmgang, 10);

        res.Define(Track.Bloodwhetting).As<BWOption>("BW", "原初的血气", uiPriority: 350)
            .AddOption(BWOption.None, "禁用自动使用")
            .AddOption(BWOption.Bloodwhetting, "使用原初的血气", 25, 4, ActionTargets.Self, 82) // note: secondary effect duration 8
            .AddOption(BWOption.RawIntuition, "使用原初的直觉", 25, 6, ActionTargets.Self, 56, 81)
            .AddOption(BWOption.NascentFlash, "使用原初的勇猛", 25, 4, ActionTargets.Party, 76) // note: secondary effect duration 8
            .AddAssociatedActions(WAR.AID.Bloodwhetting, WAR.AID.RawIntuition, WAR.AID.NascentFlash);

        DefineSimpleConfig(res, Track.Equilibrium, "Equilibrium", "泰然自若", 320, WAR.AID.Equilibrium); // note: secondary effect (hot) duration 6
        DefineSimpleConfig(res, Track.ShakeItOff, "ShakeItOff", "摆脱", 220, WAR.AID.ShakeItOff, 30); // note: secondary effect duration 15

        return res;
    }

    public override void Execute(StrategyValues strategy, Actor? primaryTarget, float estimatedAnimLockDelay, bool isMoving)
    {
        ExecuteShared(strategy, IDLimitBreak3, IDStanceApply, IDStanceRemove, (uint)WAR.SID.Defiance, primaryTarget);
        ExecuteSimple(strategy.Option(Track.Thrill), WAR.AID.ThrillOfBattle, Player);
        ExecuteSimple(strategy.Option(Track.Holmgang), WAR.AID.Holmgang, Player);
        ExecuteSimple(strategy.Option(Track.Equilibrium), WAR.AID.Equilibrium, Player);
        ExecuteSimple(strategy.Option(Track.ShakeItOff), WAR.AID.ShakeItOff, Player);

        var veng = strategy.Option(Track.Vengeance);
        var vengAction = veng.As<VengOption>() switch
        {
            VengOption.Vengeance => WAR.AID.Vengeance,
            VengOption.Damnation => WAR.AID.Damnation,
            _ => default
        };
        if (vengAction != default)
        {
            Hints.ActionsToExecute.Push(ActionID.MakeSpell(vengAction), Player, veng.Priority(), veng.Value.ExpireIn);
        }

        var bw = strategy.Option(Track.Bloodwhetting);
        var bwAction = bw.As<BWOption>() switch
        {
            BWOption.Bloodwhetting => WAR.AID.Bloodwhetting,
            BWOption.RawIntuition => WAR.AID.RawIntuition,
            BWOption.NascentFlash => WAR.AID.NascentFlash,
            _ => default
        };
        if (bwAction != default)
        {
            Hints.ActionsToExecute.Push(ActionID.MakeSpell(bwAction), bwAction == WAR.AID.NascentFlash ? ResolveTarget(bw.Value) ?? CoTank() : Player, bw.Priority(), bw.Value.ExpireIn);
        }
    }
}
