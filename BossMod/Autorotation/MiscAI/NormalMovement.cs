using BossMod.Autorotation.xan;
using BossMod.Pathfinding;

namespace BossMod.Autorotation.MiscAI;

public sealed class NormalMovement : RotationModule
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

    public static NormalMovement? Instance;

    public NormalMovement(RotationModuleManager manager, Actor player) : base(manager, player)
    {
        Instance = this;
    }

    public override void Dispose()
    {
        Instance = null;
        base.Dispose();
    }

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

    private readonly NavigationDecision.Context _navCtx = new();

    public const float MeleeRange = 2.6f; // Note: melee range is always hitbox radius + 2.6 for auto attacks, doesn't matter if skills have 3 range...
    public const float CasterRange = 25f;

    private readonly AI.CastSettleHold _castHold = new();
    private Task<NavigationDecision> _decisionTask = Task.FromResult(default(NavigationDecision));
    private NavigationDecision _lastDecision;

    private DateTime? TimeToMove;
    private bool? _delayMovementIsDodge;

    private static float DelaySeconds(DelayMovementStrategy strategy) => strategy switch
    {
        DelayMovementStrategy.Short => 0.5f,
        DelayMovementStrategy.Long => 1.0f,
        _ => 0f
    };

    private NavigationDecision GetDecision(float speed, float cushionSize)
    {
        if (_decisionTask.IsCompletedSuccessfully)
            _lastDecision = _decisionTask.Result;

        if (_decisionTask.IsCompleted)
        {
            if (_decisionTask.Exception is { } exception)
                Service.Log($"exception during pathfind: {exception}");

            _decisionTask = Task.Run(() => NavigationDecision.Build(_navCtx, World.CurrentTime, Hints, Player, speed, forbiddenZoneCushion: cushionSize));
        }

        return _lastDecision;
    }

    public override void Execute(StrategyValues strategy, Actor? primaryTarget, float estimatedAnimLockDelay, bool isMoving)
    {
        if (AI.AIManager.Instance?.Beh != null) // prevent both AI movement modes from being active at the same time
        {
            return;
        }

        // do nothing if we're already being moved by some other module (i.e. quest battle pathfinding)
        if (Hints.ForcedMovement != null)
            return;

        // use the live client cast state: worldstate CastInfo can lag behind a cast that an external plugin (e.g. RSR) has just started, letting us start a move that interrupts it
        // worldstate is kept as a fallback for casts the action manager doesn't track (e.g. interactions)
        var amex = ActionManagerEx.Instance;
        var liveCast = amex != null && amex.MoveMightInterruptCast && amex.CastTimeRemaining > 0f;
        var worldCast = Player.CastInfo is { EventHappened: false } ci ? ci : null;
        var castInProgress = liveCast || worldCast != null;
        var castRemaining = Math.Max(liveCast ? amex!.CastTimeRemaining : 0f, worldCast != null ? (float)worldCast.RemainingTime : 0f);

        UpdateMovement(strategy, primaryTarget, castInProgress, castRemaining);

        var moving = Hints.ForcedMovement != null;
        if (_castHold.Update(World.CurrentTime, moving, moving && castInProgress, out var holdStarted))
        {
            if (holdStarted)
            {
                Service.Log($"[NormalMovement] Movement will interrupt cast: maxCastTime={Hints.MaxCastTime:f2}, castRemaining={castRemaining:f2}, dist={Hints.ForcedMovement!.Value.Length():f2} -> holding casts");
            }
            Hints.HoldCasts = true;
            Hints.MaxCastTime = 0f;
        }
    }

    private void UpdateMovement(StrategyValues strategy, Actor? primaryTarget, bool castInProgress, float castRemaining)
    {
        // lots of assumptions made in this module are broken by being in flight (or diving)
        // e.g. being inside an obstacle is fine, AOEs may not reach the player depending on vertical distance, etc
        if (World.Client.Flying)
            return;

        // if the player on a ranged job pulls a dungeon boss from outside (e.g. Mistwake B1), pathfinder won't force it to move inside the arena, since their position isn't in the pathfinding map
        // TODO: what should the generic solution be? do we need multiple sets of bounds?
        // forcing the player to move directly toward the arena center works fine in this basic case, but would be terrible for other content
        //   - hunt marks can be hundreds of units away
        //   - araid/foray bosses are often located on an isolated platform with a clientpath leading to it, so VBM would just run directly forward into the abyss
        if (Bossmods.ActiveModule is { Info.Category: BossModuleInfo.Category.Dungeon or BossModuleInfo.Category.VariantCriterion, StateMachine.ActivePhase: not null } module && !module.Arena.InBounds(Player.Position))
        {
            Hints.ForcedMovement = Player.DirectionTo(module.Arena.Center).ToVec3();
            return;
        }

        var castOpt = strategy.Option(Track.Cast);
        var castStrategy = castOpt.As<CastStrategy>();
        if (castStrategy is CastStrategy.FinishInstants or CastStrategy.DropInstants)
        {
            Hints.MaxCastTime = 0;
            Hints.ForceCancelCastOther |= castStrategy == CastStrategy.DropInstants;
        }

        var allowSpecialModes = strategy.Option(Track.SpecialModes).As<SpecialModesStrategy>() == SpecialModesStrategy.Automatic;
        if (allowSpecialModes)
        {
            if (Player.PendingKnockbacks.Count > 0)
                return; // do not move if there are any unresolved knockbacks - the positions are taken at resolve time, so we might fuck things up

            if (Hints.ImminentSpecialMode.mode == AIHints.SpecialMode.Pyretic && Hints.ImminentSpecialMode.activation <= World.FutureTime(1d))
            {
                //Service.Log("[CancelCast] ForceCancelCastMechanic set true due to Pyretic Special Mode");
                Hints.ForceCancelCastMechanic = true; // this is only useful if autopyretic tweak is disabled
                return; // pyretic is imminent, do not move
            }

            if (Hints.ImminentSpecialMode.mode == AIHints.SpecialMode.NoMovement && Hints.ImminentSpecialMode.activation <= World.FutureTime(1d))
                return;

            if (Hints.ImminentSpecialMode.mode == AIHints.SpecialMode.Freezing && Hints.ImminentSpecialMode.activation <= World.FutureTime(0.5d) && Player.PosRot == Player.PrevPosRot)
                Hints.WantJump = true;
        }

        if (Hints.InteractWithTarget != null)
        {
            // strongly prefer moving towards interact target
            Hints.GoalZones.Add(AIHints.GoalProximity(Hints.InteractWithTarget.Position, 5f, 100f));
        }

        // fallback so that we can automatically start some quest battles xddd (the RP rotation is a component on the module, which isn't active until we pull, so no goal zone)
        if (Hints.GoalZones.Count == 0 && primaryTarget is { IsAlly: false, IsDead: false } && RotationModuleManager.HasTransformationStatus(Player))
        {
            Hints.GoalZones.Add(Hints.GoalSingleTarget(primaryTarget, Player, World.Actors, 3f));
        }

        if (Hints.FindEnemy(primaryTarget) is { } enemy && enemy.Actor.TargetID == Player.InstanceID)
        {
            if (enemy.CanMove && (enemy.DesiredPosition is { } || strategy.Option(Track.Range).As<RangeStrategy>() == RangeStrategy.Drag))
            {
                var center = Bossmods.LoadedModules.Count != 0 ? Bossmods.LoadedModules[0].Arena.Center : new WPos(100f, 100f);
                Hints.GoalZones.Add(Hints.PullTargetToLocation(enemy.Actor, enemy.DesiredPosition ?? center, Player, GCD, 0.5f));
            }

            if (enemy.DesiredRotation is { } rot)
            {
                var goal = enemy.Actor.Position + rot.ToDirection() * enemy.Actor.HitboxRadius;
                var sh = new SDPrecisePosition(goal, new(0f, 1f), Hints.PathfindMapBounds.MapResolution, Player.Position, 0.1f);
                Hints.GoalZones.Add(p => sh.Distance(p) >= 0f ? 0.5f : 0f);
            }
        }

        var speed = World.Client.MoveSpeed;
        var destinationOpt = strategy.Option(Track.Destination);
        var destinationStrategy = destinationOpt.As<DestinationStrategy>();
        var cushionStrategy = strategy.Option(Track.ForbiddenZoneCushion).As<ForbiddenZoneCushionStrategy>();
        var cushionSize = cushionStrategy switch
        {
            ForbiddenZoneCushionStrategy.Small => 0.5f,
            ForbiddenZoneCushionStrategy.Medium => 1.5f,
            ForbiddenZoneCushionStrategy.Large => 3.0f,
            _ => 0f
        };
        var movementDelay = DelaySeconds(strategy.Option(Track.DelayMovement).As<DelayMovementStrategy>());
        var separateDodgeDelay = strategy.Option(Track.SeparateDodgeDelay).As<SeparateDodgeDelayStrategy>() == SeparateDodgeDelayStrategy.Enabled;
        var dodgeDelay = DelaySeconds(strategy.Option(Track.DodgeDelayMovement).As<DelayMovementStrategy>());
        NavigationDecision navi = default;
        var resetStats = true;
        switch (destinationStrategy)
        {
            case DestinationStrategy.Pathfind:
                navi = GetDecision(speed, cushionSize);
                resetStats = false;
                var isDodge = navi.LeewaySeconds < float.MaxValue;
                var delay = separateDodgeDelay
                    ? (isDodge ? dodgeDelay : movementDelay)
                    : movementDelay;
                if (separateDodgeDelay && _delayMovementIsDodge != isDodge)
                {
                    _delayMovementIsDodge = isDodge;
                    TimeToMove = delay > 0 ? World.FutureTime(delay) : null;
                }
                else if (delay > 0)
                    TimeToMove ??= World.FutureTime(delay);
                else
                    TimeToMove = null;
                break;
            case DestinationStrategy.Explicit:
                navi = new() { Destination = ResolveTargetLocation(destinationOpt.Value), TimeToGoal = destinationOpt.Value.ExpireIn };
                break;
        }

        if (resetStats)
        {
            _lastDecision = default;
        }

        if (World.CurrentCFCID == 844u && Player.FindStatus(2973u) != null) // spinning in alzadaal, expand if needed for other content
        {
            if (Hints.SpinDirection == null && navi.Destination is { } wp)
            {
                Hints.SpinDirection = Player.DirectionTo(wp).ToAngle();
                return;
            }
        }

        if (navi.Destination == null)
        {
            TimeToMove = null;
            _delayMovementIsDodge = null;
            return; // nothing to do
        }

        if (World.CurrentTime < TimeToMove)
            return; // delaying movement

        var rangeOpt = strategy.Option(Track.Range);
        var rangeStrategy = rangeOpt.As<RangeStrategy>();
        if (rangeStrategy != RangeStrategy.Any && Player.InCombat)
        {
            var rangeReference = ResolveTarget(rangeOpt.Value) ?? primaryTarget;
            if (rangeReference != null)
            {
                // TODO: instead of hardcoding, is it possible to reuse goal zones for this purpose?
                // it would allow greeding AOE actions as well, but requires modification to NavigationDecision to avoid duplicating work
                var effectiveRange = Player.Role is Role.Tank or Role.Melee ? MeleeRange : CasterRange;
                var toDestination = navi.Destination.Value - rangeReference.Position;
                var maxRange = Player.HitboxRadius + rangeReference.HitboxRadius + effectiveRange - GreedTolerance;
                var range = toDestination.Length();
                if (range > maxRange)
                {
                    var uptimePosition = rangeReference.Position + maxRange / range * toDestination;
                    var uptimeToDestinationTime = (range - maxRange) / speed;
                    switch (rangeStrategy)
                    {
                        case RangeStrategy.MaxRange:
                            navi.Destination = uptimePosition;
                            navi.LeewaySeconds -= uptimeToDestinationTime; // assume we'll want to reach destination later, so leeway has to be reduced
                            break;
                        case RangeStrategy.GreedGCDExplicit:
                        case RangeStrategy.GreedLastMomentExplicit:
                            navi.LeewaySeconds = destinationOpt.Value.ExpireIn - uptimeToDestinationTime;
                            if (navi.LeewaySeconds > (rangeStrategy == RangeStrategy.GreedGCDExplicit ? GCD : 0))
                                navi.Destination = uptimePosition;
                            break;

                        // TODO: don't use a _navCtx that's being modified in a background thread; we should hold onto two of them and swap them when the task completes
                        case RangeStrategy.GreedAutomatic:
                            var uptimeCell = _navCtx.Map.GridToIndex(_navCtx.Map.WorldToGrid(uptimePosition));
                            var curCell = _navCtx.ThetaStar.StartNodeIndex;
                            if (navi.LeewaySeconds > 0)
                            {
                                if (_navCtx.Map.PixelMaxG.BoundSafeAt(uptimeCell) >= _navCtx.Map.PixelMaxG.BoundSafeAt(curCell))
                                    navi.Destination = uptimePosition;
                                else if (Player.DistanceToHitbox(primaryTarget) <= maxRange)
                                    navi.Destination = Player.Position;
                            }
                            break;
                    }
                }
                // else: destination is already in our effective range, nothing to adjust here
            }
        }

        var dir = navi.Destination.Value - Player.Position;
        var distSq = dir.LengthSq();
        if (distSq <= 0.01f)
        {
            // we're already very close to destination
            // TODO: what should we do if forced-movement is already set to something?.. not sure who could set it, some other module?..
            Hints.ForcedMovement = default;
            return;
        }

        // we want to move somewhere, check whether we're allowed to
        if (allowSpecialModes && Hints.ImminentSpecialMode.mode == AIHints.SpecialMode.Misdirection && Hints.ImminentSpecialMode.activation <= World.CurrentTime)
        {
            // special case for misdirection
            // assume it's always fine to drop casts during misdirection (add new option to the specialmode track if it's ever not the case, i guess...)
            // we have only two options really - either move to the current forced direction, or wait (and this direction will change) - so see whether moving now brings us closer to the destination
            // if our destination is not the last one (turn != 0), we can only move if it will move us *further* from second-next point - otherwise we're moving towards the wall
            // the tolerance angle can be inferred from following consideration: in the worst case our movement should keep us at the same distance to destination (or it can move us closer)
            // so let's consider isosceles triangle with legs equal to distance to target, and base equal to distance we move over a period of time - the base angle is then our threshold
            // this means that cos(threshold) = speed * dt / 2 / distance
            // assuming we wanna move at least for a second, speed is standard 6, threshold of 60 degrees would be fine for distances >= 6
            // for micro adjusts, if we move for 1 frame (1/60s), threshold of 60 degrees would be fine for distance 0.1, which is our typical threshold
            var threshold = 30f.Degrees();
            var allowMovement = World.Client.ForcedMovementDirection.AlmostEqual(Angle.FromDirection(dir), threshold.Rad);
            if (allowMovement && destinationStrategy == DestinationStrategy.Pathfind)
            {
                // if we have a map, we can try to see if current direction has long enough unobstructed path
                // TODO: maybe just check a single closest grid cell that we would intersect if we go forward?..
                allowMovement = CalculateUnobstructedPathLength(World.Client.ForcedMovementDirection) >= Math.Min(4, distSq);
            }
            Hints.ForcedMovement = allowMovement ? World.Client.ForcedMovementDirection.ToDirection().ToVec3() : default;

            //var halfThreshold = Hints.MisdirectionThreshold; // even much smaller threshold seems to work fine in practice (TODO: reconsider...)
            //var idealDir = Angle.FromDirection(dir);
            //if (destinationStrategy == DestinationStrategy.Pathfind)
            //{
            //    var lenL = CalculateUnobstructedPathLength(idealDir + halfThreshold);
            //    var lenR = CalculateUnobstructedPathLength(idealDir - halfThreshold);
            //    if (lenL < 4)
            //        idealDir -= halfThreshold;
            //    if (lenR < 4)
            //        idealDir += halfThreshold;
            //}
            //var withinThreshold = World.Client.ForcedMovementDirection.AlmostEqual(idealDir, halfThreshold.Rad);
            //Hints.ForcedMovement = withinThreshold ? World.Client.ForcedMovementDirection.ToDirection().ToVec3(Player.PosRot.Y) : default;
        }
        else
        {
            // fine to move if we won't interrupt cast (or are explicitly allowed to)
            // note: do NOT unconditionally allow movement just because the cast barely started - that would defeat
            // leeway/slidecasting entirely, since almost every cast starts with some non-urgent repositioning pending.
            // the dedicated CastStrategy.Leeway handling below already forces movement (and cancels the cast) when
            // there genuinely isn't enough leeway left to both finish the cast and reach the destination in time.
            var allowMovement = !castInProgress || castStrategy is CastStrategy.DropMove or CastStrategy.DropInstants;
            Hints.ForcedMovement = allowMovement ? dir.ToVec3() : default;
        }

        var maxCastTime = castStrategy switch
        {
            CastStrategy.Leeway => navi.LeewaySeconds,
            CastStrategy.Explicit => castOpt.Value.ExpireIn,
            CastStrategy.Greedy => float.MaxValue,
            _ => 0,
        };
        Hints.MaxCastTime = Math.Max(0, Math.Min(Hints.MaxCastTime, maxCastTime));
        Hints.ForceCancelCastOther |= castStrategy == CastStrategy.DropMove;
        if (castStrategy is CastStrategy.Leeway && castInProgress)
        {
            var effectiveCastRemaining = Math.Max(0f, castRemaining - 0.5f);
            if (Hints.MaxCastTime < effectiveCastRemaining)
            {
                Hints.ForceCancelCastOther = true;
                // no leeway, cast might have been initiated by user, keep moving
                Hints.ForcedMovement = dir.ToVec3();
            }
        }
    }

    private float CalculateUnobstructedPathLength(Angle dir)
    {
        var start = _navCtx.Map.WorldToGrid(Player.Position);
        if (!_navCtx.Map.InBounds(start.x, start.y))
            return 0;

        var end = _navCtx.Map.WorldToGrid(Player.Position + 100f * dir.ToDirection());
        var startG = _navCtx.Map.PixelMaxG[_navCtx.Map.GridToIndex(start.x, start.y)];
        foreach (var p in _navCtx.Map.EnumeratePixelsInLine(start.x, start.y, end.x, end.y))
        {
            if (!_navCtx.Map.InBounds(p.x, p.y) || _navCtx.Map.PixelMaxG[_navCtx.Map.GridToIndex(p.x, p.y)] < startG)
            {
                var dest = _navCtx.Map.GridToWorld(p.x, p.y, 0.5f, 0.5f);
                return (dest - Player.Position).LengthSq();
            }
        }
        return float.MaxValue;
    }
}
