namespace BossMod.Autorotation.MiscAI;

[PresetModule]
public sealed class NormalMovement(IRotationModuleHost manager, Actor player) : PresetModule(manager, player)
{
    public enum Track { Destination, Range, Cast, SpecialModes, ForbiddenZoneCushion, DelayMovement, SeparateDodgeDelay, DodgeDelayMovement }
    public enum DestinationStrategy { None, Pathfind, Explicit }
    public enum RangeStrategy { Any, MaxRange, GreedGCDExplicit, GreedLastMomentExplicit, GreedAutomatic, Drag }
    public enum CastStrategy { Leeway, Explicit, Greedy, FinishMove, DropMove, FinishInstants, DropInstants }
    public enum ForbiddenZoneCushionStrategy { None, Small, Medium, Large }
    public enum SpecialModesStrategy { Automatic, Ignore }
    public enum DelayMovementStrategy { None, Short, Long }
    public enum SeparateDodgeDelayStrategy { Disabled, Enabled }

    public const float GreedTolerance = 0.15f;
    public const float MeleeRange = 2.6f;
    public const float CasterRange = 25f;

    public static RotationModuleDefinition Definition()
    {
        var res = new RotationModuleDefinition("自动移动", "按寻路结果或指定坐标自动移动角色。", "AI", "veyn", RotationModuleQuality.Good, new(~0ul), 1000, 1, RotationModuleOrder.Movement, CanUseWhileRoleplaying: true, PvP: PvPCompatibility.Any);
        res.Define(Track.Destination).As<DestinationStrategy>("Destination", "目的地", 30)
            .AddOption(DestinationStrategy.None, "禁止自动移动")
            .AddOption(DestinationStrategy.Pathfind, "使用标准寻路选择最佳站位")
            .AddOption(DestinationStrategy.Explicit, "移动至指定位置", supportedTargets: ActionTargets.Area);

        // note that these options used to be melee-specific - internal names are kept unchanged for convenience
        res.Define(Track.Range).As<RangeStrategy>("Range", "距离", 20)
            .AddOption(RangeStrategy.Any, "直达目的地")
            .AddOption(RangeStrategy.MaxRange, "与最靠近目的地的目标保持最大有效攻击距离", supportedTargets: ActionTargets.Hostile)
            .AddOption(RangeStrategy.GreedGCDExplicit, "留在有效距离内直到最后一个 GCD，确保在规划条目结束前抵达", supportedTargets: ActionTargets.Hostile)
            .AddOption(RangeStrategy.GreedLastMomentExplicit, "尽可能留在有效距离内，确保在规划条目结束前抵达", supportedTargets: ActionTargets.Hostile)
            .AddOption(RangeStrategy.GreedAutomatic, "尽可能留在有效攻击范围，确保在机制判定前抵达安全区", supportedTargets: ActionTargets.Hostile)
            .AddOption(RangeStrategy.Drag, "拖动", supportedTargets: ActionTargets.Hostile);

        res.Define(Track.Cast).As<CastStrategy>("Cast", "咏唱", 10)
            .AddOption(CastStrategy.Leeway, "时间足够到达安全区时继续滑步咏唱")
            .AddOption(CastStrategy.Explicit, "能在规划条目结束前抵达时继续滑步咏唱")
            .AddOption(CastStrategy.Greedy, "始终继续咏唱，即使可能被 AOE 命中")
            .AddOption(CastStrategy.FinishMove, "读条结束立即移动，途中使用瞬发技能")
            .AddOption(CastStrategy.DropMove, "立即移动，必要时打断读条，途中使用瞬发技能")
            .AddOption(CastStrategy.FinishInstants, "仅完成当前咏唱，之后停止咏唱")
            .AddOption(CastStrategy.DropInstants, "禁止咏唱，必要时打断当前咏唱");
        res.Define(Track.SpecialModes).As<SpecialModesStrategy>("SpecialModes", "特殊机制", -1)
            .AddOption(SpecialModesStrategy.Automatic, "自动应对击退、高热等特殊机制")
            .AddOption(SpecialModesStrategy.Ignore, "无视击退、高热等特殊机制");
        res.Define(Track.ForbiddenZoneCushion).As<ForbiddenZoneCushionStrategy>("ForbiddenZoneCushion", "躲避余量", 25)
            .AddOption(ForbiddenZoneCushionStrategy.None, "寻路时不留安全余量")
            .AddOption(ForbiddenZoneCushionStrategy.Small, "尽量与危险区域保持 0.5 码")
            .AddOption(ForbiddenZoneCushionStrategy.Medium, "尽量与危险区域保持 1.5 码")
            .AddOption(ForbiddenZoneCushionStrategy.Large, "尽量与危险区域保持 3 码");
        res.Define(Track.DelayMovement).As<DelayMovementStrategy>("DelayMovement", "延后移动", 9)
            .AddOption(DelayMovementStrategy.None, "立即移动")
            .AddOption(DelayMovementStrategy.Short, "延后 0.5 秒移动")
            .AddOption(DelayMovementStrategy.Long, "延后 1 秒移动");
        res.Define(Track.SeparateDodgeDelay).As<SeparateDodgeDelayStrategy>("SeparateDodgeDelay", "单独设置躲避延迟", 8, renderer: typeof(DefaultOffRenderer))
            .AddOption(SeparateDodgeDelayStrategy.Disabled)
            .AddOption(SeparateDodgeDelayStrategy.Enabled);
        res.Define(Track.DodgeDelayMovement).As<DelayMovementStrategy>("DodgeDelayMovement", "躲避延迟", 7)
            .AddOption(DelayMovementStrategy.None, "立即开始躲避")
            .AddOption(DelayMovementStrategy.Short, "延后0.5秒开始躲避")
            .AddOption(DelayMovementStrategy.Long, "延后1秒开始躲避")
            .VisibleWhen(Track.SeparateDodgeDelay, (int)SeparateDodgeDelayStrategy.Enabled);
        return res;
    }

    public override void Execute(StrategyValues strategy, Actor? primaryTarget, float estimatedAnimLockDelay, bool isMoving) { }
}
