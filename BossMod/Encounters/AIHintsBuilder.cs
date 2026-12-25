namespace BossMod;

// utility that recalculates ai hints based on different data sources (eg active bossmodule, etc)
// when there is no active bossmodule (eg in outdoor or on trash), we try to guess things based on world state (eg actor casts)
public sealed class AIHintsBuilder : IDisposable
{
    private const float RaidwideSize = 30f;
    private const float HalfWidth = 0.5f;
    public readonly Pathfinding.ObstacleMapManager Obstacles;
    private readonly WorldState _ws;
    private readonly BossModuleManager _bmm;
    private readonly ZoneModuleManager _zmm;
    private readonly EventSubscriptions _subscriptions;
    private readonly RotationSolverRebornModule? _rsr;
    private readonly Dictionary<ulong, (Actor Caster, Actor? Target, AOEShape Shape, bool IsCharge)> _activeAOEs = [];
    private readonly Dictionary<ulong, (Actor Caster, Actor? Target, AOEShape Shape)> _activeGazes = [];
    private readonly List<Actor> _invincible = [];
    private ArenaBoundsCircle? _activeFateBounds;
    private ArenaBoundsRect? _cachedObstacleBounds;
    private int _cachedObstacleViewW;
    private int _cachedObstacleViewH;
    private float _cachedObstacleRes;
    private DateTime _rsrNoCastingUntil;
    private DateTime _rsrNoCastingExpiry;
    private DateTime _aeNoCastingUntil;
    private DateTime _aeNoCastingExpiry;
    private DateTime _aeNoCastingGazeHoldUntil;
    private DateTime _aeFaceAwayUntil;
    private DateTime _aeFaceAwayExpiry;
    private DateTime _aeFaceAwayHoldUntil;

    private static readonly uint[] invincibleStatuses =
    [
        151u, 198u, 325u, 328u, 385u, 394u,
        469u, 529u, 592u, 656u, 671u, 775u,
        776u, 895u, 969u, 981u, 1240u, 1302u,
        1303u, 1567u, 1570u, 1697u, 1829u, 1936u,
        2413u, 2654u, 3012u, 3039u, 3052u, 3054u,
        4410u, 4175u
    ];
    private static readonly HashSet<uint> ignore = [27503u, 33626u]; // action IDs that the AI should ignore
    private static readonly PartyRolesConfig _partyConfig = Service.Config.Get<PartyRolesConfig>();
    private static readonly ActionTweaksConfig _config = Service.Config.Get<ActionTweaksConfig>();
    private static readonly SmartRotationConfig _smartRotationConfig = Service.Config.Get<SmartRotationConfig>();
    private static readonly Dictionary<uint, (byte, byte, byte, uint, string, string, string, int, bool, uint)> _spellCache = [];

    public AIHintsBuilder(WorldState ws, BossModuleManager bmm, ZoneModuleManager zmm, RotationSolverRebornModule? rsr)
    {
        _ws = ws;
        _bmm = bmm;
        _zmm = zmm;
        _rsr = rsr;
        Obstacles = new(ws);
        _subscriptions = new
        (
            ws.Actors.CastStarted.Subscribe(OnCastStarted),
            ws.Actors.CastFinished.Subscribe(OnCastFinished),
            ws.Actors.StatusGain.Subscribe(OnStatusGain),
            ws.Actors.StatusLose.Subscribe(OnStatusLose),
            ws.Client.ActiveFateChanged.Subscribe(_ => _activeFateBounds = null)
        );
    }

    public void Dispose()
    {
        if (_rsr != null)
        {
            if (_aeNoCastingExpiry != default)
            {
                _rsr.EndAEAssistNoCasting();
                ResetAENoCastingState();
            }
            if (_aeFaceAwayExpiry != default)
            {
                _rsr.EndAEAssistFaceAway();
                ResetAEFaceAwayState();
            }
        }
        _subscriptions.Dispose();
        Obstacles.Dispose();
    }

    public void Update(AIHints hints, int playerSlot, bool moveImminent)
    {
        var player = _ws.Party[playerSlot];

        hints.Clear();
        if (moveImminent || player?.PendingKnockbacks.Count > 0)
        {
            hints.MaxCastTime = 0;
        }

        if (player != null)
        {
            var playerAssignment = _partyConfig[_ws.Party.Members[playerSlot].ContentId];
            var activeModule = _bmm.ActiveModule?.StateMachine.ActivePhase != null ? _bmm.ActiveModule : null;
            var outOfCombatPriority = activeModule?.ShouldPrioritizeAllEnemies == true ? 0 : AIHints.Enemy.PriorityUndesirable;
            var isTank = playerAssignment == PartyRolesConfig.Assignment.MT;
            if (!isTank && playerAssignment == PartyRolesConfig.Assignment.OT)
            {
                var anyOtherTank = false;
                for (var i = 0; i < PartyState.MaxAllianceSize; ++i)
                {
                    var p = _ws.Party[i];
                    if (p != null && !p.IsDead && p != player && p.Role == Role.Tank)
                    {
                        anyOtherTank = true;
                        break;
                    }
                }

                isTank = !anyOtherTank;
            }
            var inFate = Utils.IsPlayerSyncedToFate(_ws);
            FillEnemies(hints, isTank, inFate, outOfCombatPriority);
            if (activeModule != null)
            {
                if (_zmm.ActiveModule is { RunDuringBossEncounter: true } zone)
                {
                    zone.CalculateAIHints(playerSlot, player, hints);
                }

                activeModule.CalculateAIHints(playerSlot, player, playerAssignment, hints);
            }
            else
            {
                CalculateAutoHints(hints, player, inFate);
                hints.AllowDynamicObstacles = _zmm.ActiveModule == null && hints.PathfindMapObstacles.Bitmap == null;
                _zmm.ActiveModule?.CalculateAIHints(playerSlot, player, hints);
            }
            FakeAoeTest.Apply(_ws, player, hints);
        }
        hints.Normalize();
        var now = _ws.CurrentTime;
        var isPyretic = hints.ImminentSpecialMode.mode == AIHints.SpecialMode.Pyretic;
        var finish = hints.ImminentSpecialMode.finish;
        var pyreticActivation = isPyretic ? hints.ImminentSpecialMode.activation : DateTime.MaxValue;
        if (isPyretic && _config.PyreticThreshold > 0f && pyreticActivation < now.AddSeconds(_config.PyreticThreshold))
        {
            hints.ForceCancelCastMechanic = true;
        }
        if (_rsr != null)
        {
            if (_aeNoCastingExpiry != default && now >= _aeNoCastingExpiry)
            {
                ResetAENoCastingState();
            }
            if (_aeFaceAwayExpiry != default && now >= _aeFaceAwayExpiry)
            {
                ResetAEFaceAwayState();
            }

            var rsrInstalled = _rsr.IsInstalled;
            var aeInstalled = _rsr.IsAEAssistInstalled;
            hints.RSRDesiredPositional = rsrInstalled || aeInstalled ? _rsr.DesiredPositional : Positional.Any;

            var soon = now.AddSeconds(0.75d);
            var hasForbiddenDirection = hints.ForbiddenDirections.Count > 0;
            var forbiddenDirActivation = hasForbiddenDirection ? hints.ForbiddenDirections.Ref(0).activation : DateTime.MaxValue;
            var gazeSoon = hasForbiddenDirection && forbiddenDirActivation < soon;
            var pyreticSoon = isPyretic && pyreticActivation < soon;

            if (rsrInstalled && (gazeSoon || pyreticSoon))
            {
                var duration = pyreticSoon && finish > now ? (float)(finish - now).TotalSeconds : _config.PyreticThreshold;
                var desiredExpiry = now.AddSeconds(duration);
                if (now >= _rsrNoCastingUntil || desiredExpiry > _rsrNoCastingExpiry.AddSeconds(0.25d))
                {
                    _rsr.TriggerSpecialStateWithDuration(RotationSolverRebornModule.SpecialCommandType.NoCasting, duration);
                    _rsrNoCastingExpiry = desiredExpiry;
                    _rsrNoCastingUntil = now.AddSeconds(Math.Clamp(duration * 0.5f, 0f, 0.25f));
                }
            }

            if (aeInstalled)
            {
                var fallbackGazeDuration = _config.PyreticThreshold > 0f ? _config.PyreticThreshold : 0.75f;
                var playerActive = player != null && !player.IsDead && player.InCombat;

                // A. Trigger / renew or early-release AEAssist4 NoCasting
                if (gazeSoon || pyreticSoon)
                {
                    var aeDuration = 0f;
                    if (pyreticSoon)
                    {
                        aeDuration = MathF.Max(aeDuration, finish != default ? (float)(finish - now).TotalSeconds : _config.PyreticThreshold);
                    }
                    if (gazeSoon)
                    {
                        aeDuration = MathF.Max(aeDuration, MathF.Max((float)(forbiddenDirActivation - now).TotalSeconds + 0.35f, fallbackGazeDuration));
                        var gazeHold = forbiddenDirActivation.AddSeconds(0.25d);
                        if (gazeHold > _aeNoCastingGazeHoldUntil)
                        {
                            _aeNoCastingGazeHoldUntil = gazeHold;
                        }
                    }
                    if (aeDuration > 0f)
                    {
                        var desiredExpiry = now.AddSeconds(aeDuration);
                        if (now >= _aeNoCastingUntil || desiredExpiry > _aeNoCastingExpiry.AddSeconds(0.25d))
                        {
                            _rsr.TriggerAEAssistNoCasting(aeDuration);
                            _aeNoCastingExpiry = desiredExpiry;
                            _aeNoCastingUntil = now.AddSeconds(Math.Clamp(aeDuration * 0.5f, 0f, 0.25f));
                        }
                    }
                }
                else if (_aeNoCastingExpiry > now)
                {
                    if (!playerActive
                        || _aeNoCastingGazeHoldUntil == default
                        || now >= _aeNoCastingGazeHoldUntil
                        || _aeNoCastingGazeHoldUntil > now.AddSeconds(0.35d))
                    {
                        _rsr.EndAEAssistNoCasting();
                        ResetAENoCastingState();
                    }
                }

                // B. Trigger / renew or early-release AEAssist4 FaceAway when BMR is not rotating for gazes itself
                var bmrHandlesGazeRotation = (SmartRotationTweak.Enabled && _smartRotationConfig.AvoidGazes) || AI.AIManager.Instance?.Beh != null;
                var canTriggerFaceAway = !bmrHandlesGazeRotation
                    && gazeSoon
                    && playerActive
                    && IsFacingAwayFromTargetSafe(player!, hints, now.AddSeconds(1.5d));
                if (canTriggerFaceAway)
                {
                    var faceAwayDuration = MathF.Max((float)(forbiddenDirActivation - now).TotalSeconds + 0.35f, fallbackGazeDuration);
                    if (faceAwayDuration > 0f)
                    {
                        var gazeHold = forbiddenDirActivation.AddSeconds(0.25d);
                        if (gazeHold > _aeFaceAwayHoldUntil)
                        {
                            _aeFaceAwayHoldUntil = gazeHold;
                        }
                        var desiredExpiry = now.AddSeconds(faceAwayDuration);
                        if (now >= _aeFaceAwayUntil || desiredExpiry > _aeFaceAwayExpiry.AddSeconds(0.25d))
                        {
                            _rsr.TriggerAEAssistFaceAway(faceAwayDuration);
                            _aeFaceAwayExpiry = desiredExpiry;
                            _aeFaceAwayUntil = now.AddSeconds(Math.Clamp(faceAwayDuration * 0.5f, 0f, 0.25f));
                        }
                    }
                }
                else if (_aeFaceAwayExpiry > now)
                {
                    if (bmrHandlesGazeRotation
                        || !playerActive
                        || gazeSoon
                        || now >= _aeFaceAwayHoldUntil
                        || _aeFaceAwayHoldUntil > now.AddSeconds(0.35d))
                    {
                        _rsr.EndAEAssistFaceAway();
                        ResetAEFaceAwayState();
                    }
                }
            }
            else
            {
                if (_aeNoCastingExpiry != default)
                {
                    ResetAENoCastingState();
                }
                if (_aeFaceAwayExpiry != default)
                {
                    ResetAEFaceAwayState();
                }
            }

            if ((rsrInstalled || aeInstalled) && pyreticSoon)
            {
                hints.ForceCancelCastMechanic = true;
            }
        }
    }

    // Fill list of potential targets from world state
    private void FillEnemies(AIHints hints, bool playerIsDefaultTank, bool inFate, int priorityPassive = AIHints.Enemy.PriorityUndesirable)
    {
        var playerY = _ws.Party.Player() is { } p ? p.PosRot.Y : 0f;

        var allowedFateID = inFate ? _ws.Client.ActiveFate.ID : default;

        foreach (var actor in _ws.Actors.Actors.Values)
        {
            if (!actor.IsTargetable || actor.IsAlly || actor.IsDead)
            {
                continue;
            }

            var index = actor.CharacterSpawnIndex;
            if (index is < 0 or >= AIHints.NumEnemies)
            {
                continue;
            }

            var priority = actor.FateID > 0 && actor.FateID != allowedFateID ? AIHints.Enemy.PriorityInvincible
                : Math.Abs(actor.PosRot.Y - playerY) > 12 ? AIHints.Enemy.PriorityInvincible
                : actor.PendingDead ? AIHints.Enemy.PriorityPointless
                : actor.AggroPlayer ? 0
                : actor.InCombat && _ws.Party.FindSlot(actor.TargetID) >= 0 ? 0
                : priorityPassive;

            var enemy = hints.RentEnemy(index, actor, priority, playerIsDefaultTank);

            hints.PotentialTargets.Add(enemy);
        }
    }

    private void CalculateAutoHints(AIHints hints, Actor player, bool inFate)
    {
        var fate = _ws.Client.ActiveFate;
        var center = inFate ? fate.Center : player.PosRot.XYZ();
        var (e, bitmap) = Obstacles.Find(center);
        var resolution = bitmap?.PixelSize ?? 0.5f;
        if (inFate)
        {
            hints.PathfindMapCenter = new(fate.Center.XZ());

            // if in a big fate with no obstacle map available, reduce resolution to avoid slowing down rasterization significantly
            if (bitmap == null)
            {
                resolution = fate.Radius switch
                {
                    > 60f => 2,
                    > 30f => 1,
                    _ => resolution
                };
            }

            hints.PathfindMapBounds = (_activeFateBounds ??= new ArenaBoundsCircle(fate.Radius, resolution));
            if (e != null && bitmap != null)
            {
                var originCell = (hints.PathfindMapCenter - e.Origin) / resolution;
                var originX = (int)MathF.Round(originCell.X);
                var originZ = (int)MathF.Round(originCell.Z);
                var halfSize = (int)(fate.Radius / resolution);
                hints.PathfindMapObstacles = new(bitmap, new(originX - halfSize, originZ - halfSize, originX + halfSize, originZ + halfSize));
            }
        }
        else if (e != null && bitmap != null)
        {
            var originCell = (player.Position - e.Origin) / resolution;
            var originX = (int)originCell.X;
            var originZ = (int)originCell.Z;
            // if player is too close to the border, adjust origin
            originX = Math.Min(originX, bitmap.Width - e.ViewWidth);
            originZ = Math.Min(originZ, bitmap.Height - e.ViewHeight);
            originX = Math.Max(originX, e.ViewWidth);
            originZ = Math.Max(originZ, e.ViewHeight);
            // TODO: consider quantizing even more, to reduce jittering when player moves?..
            hints.PathfindMapCenter = e.Origin + resolution * new WDir(originX, originZ);
            if (_cachedObstacleBounds == null || _cachedObstacleViewW != e.ViewWidth || _cachedObstacleViewH != e.ViewHeight || _cachedObstacleRes != resolution)
            {
                _cachedObstacleViewW = e.ViewWidth;
                _cachedObstacleViewH = e.ViewHeight;
                _cachedObstacleRes = resolution;
                _cachedObstacleBounds = new ArenaBoundsRect(e.ViewWidth * resolution, e.ViewHeight * resolution, mapResolution: resolution);
            }
            hints.PathfindMapBounds = _cachedObstacleBounds;
            hints.PathfindMapObstacles = new(bitmap, new(originX - e.ViewWidth, originZ - e.ViewHeight, originX + e.ViewWidth, originZ + e.ViewHeight));
        }
        else
        {
            hints.PathfindMapCenter = player.Position.Rounded(5);
            // try to keep player near grid center
            var playerOffset = player.Position - hints.PathfindMapCenter;
            var playerOffetX = playerOffset.X;
            var playerOffsetZ = playerOffset.Z;
            var pathfindMapCenterX = hints.PathfindMapCenter.X;
            var pathfindMapCenterZ = hints.PathfindMapCenter.Z;
            if (playerOffetX < -1.25f)
            {
                pathfindMapCenterX -= 2.5f;
            }
            else if (playerOffetX > 1.25f)
            {
                pathfindMapCenterX += 2.5f;
            }

            if (playerOffsetZ < -1.25f)
            {
                pathfindMapCenterZ -= 2.5f;
            }
            else if (playerOffsetZ > 1.25f)
            {
                pathfindMapCenterZ += 2.5f;
            }

            hints.PathfindMapCenter = new(pathfindMapCenterX, pathfindMapCenterZ);
            // keep default bounds
        }

        foreach (var aoe in _activeAOEs.Values)
        {
            var caster = aoe.Caster.CastInfo!;
            var target = caster.LocXZ;
            var rot = caster.Rotation;
            var finishAt = _ws.FutureTime(caster.NPCRemainingTime);
            if (aoe.IsCharge)
            {
                if (aoe.Target != player)
                {
                    hints.AddForbiddenZone(new SDRect(aoe.Caster.Position.Quantized(), target, ((AOEShapeRect)aoe.Shape).HalfWidth), finishAt, aoe.Caster.InstanceID);
                }
            }
            else
            {
                hints.AddForbiddenZone(aoe.Shape, target, rot, finishAt);
            }
        }

        foreach (var gaze in _activeGazes.Values)
        {
            var target = gaze.Target?.Position ?? gaze.Caster.CastInfo!.LocXZ;
            var rot = gaze.Caster.CastInfo!.Rotation;
            var finishAt = _ws.FutureTime(gaze.Caster.CastInfo.NPCRemainingTime);
            if (gaze.Shape.Check(player.Position, target, rot))
            {
                hints.ForbiddenDirections.Add((Angle.FromDirection(target - player.Position), 45f.Degrees(), finishAt));
            }
        }

        var count = _invincible.Count;
        for (var i = 0; i < count; ++i)
        {
            hints.SetPriority(_invincible[i], AIHints.Enemy.PriorityInvincible);
        }
    }

    private void OnCastStarted(Actor actor)
    {
        if (_bmm.ActiveModule?.StateMachine.ActivePhase != null) // no need to do all of this if it won't be used anyway
        {
            return;
        }

        if (actor.Type is not ActorType.Enemy and not ActorType.Helper || actor.IsAlly)
        {
            return;
        }

        var castInfo = actor.CastInfo!;
        if (!castInfo.IsSpell())
        {
            return;
        }

        var actionID = castInfo.Action.ID;
        if (ignore.Contains(actionID))
        {
            return;
        }

        var data = GetSpellData(actionID);

        // gaze
        if (data.VFX == 25u)
        {
            if (GuessShape(ref data, ref actor) is AOEShape sh)
            {
                _activeGazes[actor.InstanceID] = (actor, _ws.Actors.Find(castInfo.TargetID), sh);
            }

            return;
        }

        if (data.CastType == 1)
        {
            return;
        }

        if (data.CastType is 2 or 5 && data.EffectRange >= RaidwideSize)
        {
            return;
        }

        if (GuessShape(ref data, ref actor) is not AOEShape shape)
        {
            Service.Log($"[AutoHints] Unknown cast type {data.CastType} for {castInfo.Action}");
            return;
        }
        var target = _ws.Actors.Find(castInfo.TargetID);
        _activeAOEs[actor.InstanceID] = (actor, target, shape, data.CastType == 8);
    }

    private void OnCastFinished(Actor actor)
    {
        _activeAOEs.Remove(actor.InstanceID);
        _activeGazes.Remove(actor.InstanceID);
    }

    private void OnStatusGain(Actor actor, int index)
    {
        if (Array.IndexOf(invincibleStatuses, actor.Statuses[index].ID) >= 0 && !_invincible.Contains(actor))
        {
            _invincible.Add(actor);
        }
    }

    private void OnStatusLose(Actor actor, int index)
    {
        if (Array.IndexOf(invincibleStatuses, actor.Statuses[index].ID) < 0)
        {
            return;
        }

        var len = actor.Statuses.Length;
        for (var i = 0; i < len; ++i)
        {
            if (i != index && Array.IndexOf(invincibleStatuses, actor.Statuses[i].ID) >= 0)
            {
                return;
            }
        }
        _invincible.Remove(actor);
    }

    private static Angle DetermineConeAngle(ref (byte, byte, byte, uint RowId, string Name, string PathAlly, string Path, int Pos, bool Omen, uint) data)
    {
        if (!data.Omen)
        {
            Service.Log($"[AutoHints] No omen data for {data.RowId} '{data.Name}'...");
            return 180f.Degrees();
        }
        var path = data.Path;
        var pos = data.Pos;
        if (pos < 0 || pos + 6 > path.Length || !int.TryParse(path.AsSpan(pos + 3, 3), out var angle))
        {
            Service.Log($"[AutoHints] Can't determine angle from omen ({path}/{data.PathAlly}) for {data.RowId} '{data.Name}'...");
            return 180.Degrees();
        }
        return angle.Degrees();
    }

    private static AOEShape? GuessShape(ref (byte CastType, byte EffectRange, byte XAxisModifier, uint, string, string, string, int, bool, uint) data, ref Actor actor) => data.CastType switch
    {
        2 => new AOEShapeCircle(data.EffectRange), // used for some point-blank aoes and enemy location-targeted - does not add caster hitbox
        3 => new AOEShapeCone(data.EffectRange + actor.HitboxRadius, DetermineConeAngle(ref data) * HalfWidth),
        4 => new AOEShapeRect(data.EffectRange + actor.HitboxRadius, data.XAxisModifier * HalfWidth),
        5 => new AOEShapeCircle(data.EffectRange + actor.HitboxRadius),
        //6 => custom shapes
        //7 => new AOEShapeCircle(data.EffectRange), - used for player ground-targeted circles a-la asylum
        8 => new AOEShapeRect(default, data.XAxisModifier * HalfWidth), // charges
        10 => new AOEShapeDonut(3, data.EffectRange),
        11 => new AOEShapeCross(data.EffectRange, data.XAxisModifier * HalfWidth),
        12 => new AOEShapeRect(data.EffectRange, data.XAxisModifier * HalfWidth),
        13 => new AOEShapeCone(data.EffectRange, DetermineConeAngle(ref data) * HalfWidth),
        _ => null
    };

    private static (byte CastType, byte EffectRange, byte XAxisModifier, uint RowId, string Name, string PathAlly, string path, int pos, bool Omen, uint VFX) GetSpellData(uint actionID)
    {
        if (_spellCache.TryGetValue(actionID, out var actionRow))
        {
            return actionRow;
        }

        var row = Service.LuminaRow<Lumina.Excel.Sheets.Action>(actionID);
        if (row == null)
        {
            return _spellCache[actionID] = default;
        }

        (byte, byte, byte, uint, string, string, string, int, bool, uint)? data;
        var omenPath = row!.Value.Omen.Value.Path.ToString();
        data = (row.Value.CastType, row.Value.EffectRange, row.Value.XAxisModifier, row.Value.RowId, row.Value.Name.ToString(), row.Value.Omen.Value.PathAlly.ToString(), omenPath, omenPath.IndexOf("fan", StringComparison.Ordinal), row.Value.Omen.ValueNullable != null, row.Value.VFX.RowId);
        return _spellCache[actionID] = data!.Value;
    }

    private void ResetAENoCastingState()
    {
        _aeNoCastingUntil = default;
        _aeNoCastingExpiry = default;
        _aeNoCastingGazeHoldUntil = default;
    }

    private void ResetAEFaceAwayState()
    {
        _aeFaceAwayUntil = default;
        _aeFaceAwayExpiry = default;
        _aeFaceAwayHoldUntil = default;
    }

    private bool IsFacingAwayFromTargetSafe(Actor player, AIHints hints, DateTime horizon)
    {
        if (player.TargetID == 0)
        {
            return false;
        }
        var target = _ws.Actors.Find(player.TargetID);
        if (target == null)
        {
            return false;
        }
        var awayVec = player.Position - target.Position;
        if (awayVec.LengthSq() < 1e-4f)
        {
            return false;
        }
        var awayDir = Angle.FromDirection(awayVec);
        var count = hints.ForbiddenDirections.Count;
        for (var i = 0; i < count; ++i)
        {
            ref readonly var d = ref hints.ForbiddenDirections.Ref(i);
            if (d.activation <= horizon && (awayDir - d.center).Normalized().Abs().Rad <= d.halfWidth.Rad)
            {
                return false;
            }
        }
        return true;
    }
}
