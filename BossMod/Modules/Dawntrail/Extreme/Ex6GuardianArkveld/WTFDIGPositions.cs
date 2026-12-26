namespace BossMod.Dawntrail.Extreme.Ex6GuardianArkveld;

sealed class WTFDIGPositions(BossModule module) : WTFDIGSpots(module)
{
    private readonly Ex6GuardianArkveldConfig _config = Service.Config.Get<Ex6GuardianArkveldConfig>();
    private readonly List<Actor> _bigCrystals = module.Enemies((uint)OID.CrackedCrystal1);
    private readonly List<WPos> _landings = [with(3)];
    private int _landingBlasts;
    private Angle _dash;
    private bool _safeMiddle;
    private int _puddleWaves;
    private DateTime _puddleWaveEnd;
    private DateTime _olderPuddles;
    private DateTime _newestPuddles;
    private float _puddleSide;
    private bool _puddlesFromOutside;
    private int _laserStarts;
    private DateTime _laserStartEnd;
    private int _laserSide;
    private ulong _laserTarget;

    private static readonly WPos _center = new(100f, 100f);

    protected override bool Enabled => _config.UseWTFDIG;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.GuardianSiegeflight1:
            case (uint)AID.GuardianSiegeflight2:
                _dash = spell.Rotation;
                _safeMiddle = false;
                break;
            case (uint)AID.WyvernsSiegeflight1:
            case (uint)AID.WyvernsSiegeflight2:
                _dash = spell.Rotation;
                _safeMiddle = true;
                break;
            case (uint)AID.WyvernsRadianceChargeTelegraph:
                if (_landings.Count >= 3)
                {
                    _landings.Clear();
                }
                if (_landings.Count == 0)
                {
                    _landingBlasts = 0;
                }
                _landings.Add(spell.LocXZ);
                break;
            case (uint)AID.GuardianResonanceTower1:
                _puddleWaves = 0;
                _olderPuddles = _newestPuddles = default;
                break;
            case (uint)AID.WyvernsRadianceExaflareFirst:
                _puddleWaves = 0;
                _olderPuddles = _newestPuddles = default;
                var sideways = PartyOffset().Dot(spell.Rotation.ToDirection().OrthoR());
                _puddleSide = sideways < -1f ? -1f : 1f;
                _puddlesFromOutside = Math.Abs(sideways) > 7f;
                break;
            case (uint)AID.WyvernsRadianceCircle:
            case (uint)AID.GuardianResonanceAOE:
                if (WorldState.CurrentTime > _puddleWaveEnd)
                {
                    ++_puddleWaves;
                    _puddleWaveEnd = WorldState.FutureTime(1d);
                    _olderPuddles = _newestPuddles;
                    _newestPuddles = Module.CastFinishAt(spell);
                }
                break;
            case (uint)AID.WyvernsWealFirst:
                if (WorldState.CurrentTime > _laserStartEnd)
                {
                    ++_laserStarts;
                    _laserStartEnd = WorldState.FutureTime(4d);
                }
                break;
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.WyvernsRadianceConcentric1)
        {
            ++_landingBlasts;
        }
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID != (uint)IconID.WyvernsWeal || _laserSide != 0)
        {
            return;
        }
        _laserTarget = actor.InstanceID;
        _laserSide = 1;
        var boss = Module.PrimaryActor.Position;
        var right = BossDirection().OrthoR();
        var closest = float.MaxValue;
        var count = _bigCrystals.Count;
        for (var i = 0; i < count; ++i)
        {
            var crystal = _bigCrystals[i];
            var distance = (crystal.Position - boss).LengthSq();
            if (!crystal.IsDeadOrDestroyed && distance < closest)
            {
                closest = distance;
                _laserSide = (crystal.Position - _center).Dot(right) >= 0f ? 1 : -1;
            }
        }
    }

    protected override string Resolve(int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        var dash = Module.FindComponent<GuardianWyvernsSiegeflight>();
        var dashing = dash != null && dash.ActiveAOEs(slot, actor).Length != 0;
        if (Module.FindComponent<WyvernsRadianceExaflare1>() is { } exaflare && exaflare.Lines.Count != 0 && (!dashing || WorldState.CurrentTime < _newestPuddles))
        {
            return Puddles(exaflare.Lines[0], slot, actor, assignment);
        }
        if (dashing)
        {
            return Dash(dash!.NumCasts, slot, actor, assignment);
        }

        if (_landings.Count == 3 && Module.FindComponent<WyvernsRadianceConcentric>()?.Sequences.Count > 0)
        {
            var third = (_landings[2] - _center).Normalized();
            if (_landingBlasts >= 3)
            {
                AddSpot(_center + 18f * third);
                return "移动至第三次落点内，贴墙站位";
            }
            var turn = (Angle.FromDirection(_landings[1] - _center) - Angle.FromDirection(third)).Normalized();
            AddSpot(_center + 18f * third.Rotate((turn.Rad >= 0f ? 33f : -33f).Degrees()));
            return "在第三次落点旁的墙边等待";
        }

        if (Module.FindComponent<GuardianResonanceTowers>() is { } towers && towers.Towers.Count != 0)
        {
            return Tower(towers, assignment);
        }

        if (Module.FindComponent<WyvernsWeal>() is { } laser && _laserSide != 0 && (_laserStarts != 0 || laser.CurrentBaits.Count != 0))
        {
            return Laser(actor, assignment);
        }

        return Module.FindComponent<ChainbladeCharge>()?.Stacks.Count > 0 ? "在目标圈边缘分摊" : "";
    }

    private string Dash(int resolved, int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        var close = IsClose(assignment);
        var forward = _dash.ToDirection();
        var right = forward.OrthoR();
        var side = PartyOffset().Dot(right) < -0.5f ? -right : right;
        var where = close ? "靠近 Boss" : "远离 Boss";
        var depth = _safeMiddle ? (close ? 15.6f : 3.5f) : close ? 12.8f : 1.8f;
        var behind = depth;
        var exaflare = Module.FindComponent<WyvernsRadianceExaflare1>();
        if (exaflare != null && exaflare.Lines.Count != 0)
        {
            var line = exaflare.Lines[0];
            var next = (line.Next - _center).Dot(forward);
            var direction = line.Advance.Dot(forward);
            if (direction > 1f)
            {
                behind = Math.Min(depth, next - 0.7f);
            }
            else if (direction < -1f)
            {
                behind = Math.Max(depth, next + 0.7f);
            }
        }
        var prefix = behind != depth ? "跟着直线走，" : "";
        var sideways = !_safeMiddle ? (close ? 12.9f : 17.8f) : resolved == 0 ? 6.5f : 0f;
        AddSpot(NearestSafe(_center + behind * forward + sideways * side, slot, actor, 0.5f, Module.FindComponent<WyvernsRadianceGuardianResonanceCircle>(), exaflare));
        return !_safeMiddle ? $"{prefix}留在侧边，{where}分摊"
            : resolved == 0 ? $"{prefix}躲避冲锋，随后在场中{where}分摊" : $"{prefix}在场中{where}分摊";
    }

    private string Puddles(Components.Exaflare.Line line, int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        var close = IsClose(assignment);
        var forward = line.Advance.Normalized();
        var side = _puddleSide * forward.OrthoR();
        var next = (line.Next - _center).Dot(forward);
        if (_puddleWaves >= 2 && next > -5f)
        {
            AddSpot(NearestSafe(_center + (next - 1f) * forward + (_puddlesFromOutside ? 14f : 5.5f) * side, slot, actor, 0.5f, Module.FindComponent<WyvernsRadianceGuardianResonanceCircle>()));
            return "离开第二轮地面圈，留在直线后方准备躲避冲锋";
        }
        var outside = _puddlesFromOutside ? _puddleWaves == 0 : _puddleWaves != 0;
        var depth = !close ? -2.8f : _puddleWaves != 0 && next > -13f ? -14.3f : -10.8f;
        AddSpot(_center + depth * forward + (close ? (outside ? 10.5f : 2.5f) : outside ? 15.6f : 6.7f) * side);
        return _puddleWaves == 0 ? "引导第一轮地面圈" : $"引导第二轮地面圈，站{(outside ? "更靠外" : "更靠内")}{(close ? "，在第一道直线后方" : "")}";
    }

    private WDir PartyOffset()
    {
        WDir total = default;
        var party = Raid.WithoutSlot(false, true, true);
        var len = party.Length;
        for (var i = 0; i < len; ++i)
        {
            total += party[i].Position - _center;
        }
        return len != 0 ? total / len : default;
    }

    private string Tower(GuardianResonanceTowers component, PartyRolesConfig.Assignment assignment)
    {
        var now = WorldState.CurrentTime;
        var staysMelee = assignment is not (PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.H2 or PartyRolesConfig.Assignment.R1 or PartyRolesConfig.Assignment.R2);
        var stage = _puddleWaves > (staysMelee ? 1 : 2) && now < _olderPuddles ? _puddleWaves - 1 : _puddleWaves;
        if (stage == 0)
        {
            AddSpot(_center);
            return "在场中引导第一轮地面圈";
        }

        if (assignment is PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.H2)
        {
            var outside = Side(assignment, 1f, 0f);
            switch (stage)
            {
                case 1:
                    AddSpot(_center + 10f * outside);
                    return "在中场外侧引导第二轮地面圈";
                case 2:
                    AddSpot(_center + WallSpot(component, Angle.FromDirection(outside)));
                    return "在墙边远离塔的位置引导第三轮地面圈";
                default:
                    return "远离地面圈，如有人缺席请补踩塔";
            }
        }

        var tank = IsTank(assignment);
        var preferred = tank ? new WDir(IsGroup1(assignment) ? -1f : 1f, IsGroup1(assignment) ? -1f : 1f)
            : Side(assignment, 1f, assignment is PartyRolesConfig.Assignment.R1 or PartyRolesConfig.Assignment.R2 ? -1f : 1f);
        var towers = CollectionsMarshal.AsSpan(component.Towers);
        var len = towers.Length;
        var soak = stage >= 3 || (towers[0].Activation - now).TotalSeconds < 2.4d;
        var best = float.MinValue;
        WDir offset = default;
        for (var i = 0; i < len; ++i)
        {
            ref var tower = ref towers[i];
            if ((tower.ActorID == 4ul) != tank)
            {
                continue;
            }
            var towerOffset = tower.Position - _center;
            var score = towerOffset.Dot(preferred);
            if (score > best)
            {
                best = score;
                offset = towerOffset;
            }
        }
        if (offset == default)
        {
            return "";
        }

        var outward = offset.Normalized();
        var direction = Direction(offset);
        if (soak)
        {
            AddSpot(_center + offset);
            return $"踩{direction}方向的塔";
        }
        if (stage == 1)
        {
            AddSpot(_center + offset - 2.5f * outward);
            return $"在你的{direction}方向塔旁引导第二轮地面圈";
        }
        if (!staysMelee)
        {
            AddSpot(_center + WallSpot(component, Angle.FromDirection(offset)));
            return $"在墙边引导第三轮地面圈，随后踩{direction}方向的塔";
        }
        AddSpot(_center);
        return $"在场中引导第三轮地面圈，随后踩{direction}方向的塔";
    }

    private static WDir WallSpot(GuardianResonanceTowers component, Angle around)
    {
        var towers = CollectionsMarshal.AsSpan(component.Towers);
        var len = towers.Length;
        for (var i = 1; i < 72; ++i)
        {
            var spot = 18f * (around + ((i & 1) == 0 ? 2.5f : -2.5f).Degrees() * (i / 2)).ToDirection();
            var clear = true;
            for (var j = 0; j < len; ++j)
            {
                ref var tower = ref towers[j];
                if (tower.Position.InCircle(_center + spot, tower.ActorID == 4ul ? 9f : 7f))
                {
                    clear = false;
                    break;
                }
            }
            if (clear)
            {
                return spot;
            }
        }
        return 18f * around.ToDirection();
    }

    private string Laser(Actor actor, PartyRolesConfig.Assignment assignment)
    {
        var forward = BossDirection();
        var right = forward.OrthoR();
        if (_laserStarts == 0 && actor.InstanceID == _laserTarget)
        {
            AddSpot(_center + 15.7f * forward + 10.5f * _laserSide * right);
            return "在大水晶一侧引导激光，水晶出现后归队";
        }
        var side = _laserStarts == 2 ? _laserSide : -_laserSide;
        if (_laserStarts == 2)
        {
            var close = IsClose(assignment);
            AddSpot(_center + (close ? 15.7f : 9.3f) * forward + (close ? 8.9f : 14.2f) * side * right);
            return $"换边，{(close ? "靠近 Boss" : "远离 Boss")} 4 人分摊";
        }
        AddSpot(_center + 16.4f * forward + 8.5f * side * right);
        return _laserStarts >= 3 ? "再次换边，激光后分散" : "在无激光的一侧分摊";
    }

    private WDir BossDirection()
    {
        var offset = Module.PrimaryActor.Position - _center;
        return offset.LengthSq() > 25f ? offset.Normalized() : new(0f, -1f);
    }

    private static bool IsClose(PartyRolesConfig.Assignment assignment) => assignment is PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.M1 or PartyRolesConfig.Assignment.M2;
}
