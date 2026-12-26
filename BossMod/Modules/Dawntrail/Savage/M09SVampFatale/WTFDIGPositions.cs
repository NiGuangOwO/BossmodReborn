namespace BossMod.Dawntrail.Savage.M09SVampFatale;

using static M09SVampFataleConfig;

sealed class WTFDIGPositions(BossModule module) : WTFDIGSpots(module)
{
    private readonly M09SVampFataleConfig _config = Service.Config.Get<M09SVampFataleConfig>();
    private readonly List<(float Angle, WPos Position)> _cells = [with(4)];
    private int _cellSets;
    private BitMask _dropped;

    private static readonly WDir[] _stompToxic = [new(0f, -12f), new(0f, 12f), new(-13.5f, 13.5f), new(13.5f, 13.5f), new(-12f, 0f), new(12f, 0f), new(-13.5f, -13.5f), new(13.5f, -13.5f)];
    private static readonly WDir[] _stompGame8 = [new(0f, -8.8f), new(0f, 8.8f), new(-14.5f, 14.5f), new(14.5f, 14.5f), new(-8.8f, 0f), new(8.8f, 0f), new(-14.5f, -14.5f), new(14.5f, -14.5f)];
    private static readonly Angle[] _puddles = [-157.5f.Degrees(), 22.5f.Degrees(), -67.5f.Degrees(), 112.5f.Degrees(), -22.5f.Degrees(), 67.5f.Degrees(), -112.5f.Degrees(), 157.5f.Degrees()];
    private static readonly string[] _puddleNames = ["北偏西", "南偏东", "西偏南", "东偏北", "南偏西", "东偏南", "西偏北", "北偏东"];
    private static readonly string[] _ordinals = ["第 1 座", "第 2 座", "第 3 座", "第 4 座"];

    protected override bool Enabled => _config.UseWTFDIG;

    private bool Game8 => _config.WTFDIGStrategy == WTFDIGStrat.Game8;
    private bool OwnCells(PartyRolesConfig.Assignment assignment) => IsGroup1(assignment) == (_cellSets == 1);

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID != (uint)AID.BloodyBondage)
        {
            return;
        }
        if (_cells.Count is 0 or 4)
        {
            _cells.Clear();
            ++_cellSets;
        }
        var position = spell.LocXZ;
        _cells.Add(((541f - Angle.FromDirection(position - Arena.Center).Deg) % 360f - 1f, position));
        _cells.Sort(static (a, b) => a.Angle.CompareTo(b.Angle));
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.AetherlettingPuddle)
        {
            _dropped.Set(Raid.FindSlot(spell.TargetID));
        }
    }

    public override void Update()
    {
        if (!_config.UseWTFDIG)
        {
            return;
        }

        if (_cells.Count == 4 && Module.FindComponent<BloodyBondage>()?.Towers is { Count: 4 } cells)
        {
            var towers = CollectionsMarshal.AsSpan(cells);
            var group = _cellSets == 1 ? 0 : 1;
            for (var i = 0; i < 4; ++i)
            {
                ref var tower = ref towers[i];
                for (var j = 0; j < 4; ++j)
                {
                    if (tower.Position.AlmostEqual(_cells[j].Position, 1f))
                    {
                        tower.ForbiddenSoakers = EveryoneExcept((PartyRolesConfig.Assignment)(2 * TowerRole(j) + group));
                        break;
                    }
                }
            }
        }

        if (Module.FindComponent<BloodyBondageUndeadDeathmatch>()?.Towers is { Count: 2 } deathmatch)
        {
            var towers = CollectionsMarshal.AsSpan(deathmatch);
            for (var i = 0; i < 2; ++i)
            {
                ref var tower = ref towers[i];
                tower.ForbiddenSoakers = IsNorthwest(tower.Position)
                    ? EveryoneExcept(PartyRolesConfig.Assignment.MT, PartyRolesConfig.Assignment.H1, PartyRolesConfig.Assignment.M1, PartyRolesConfig.Assignment.R1)
                    : EveryoneExcept(PartyRolesConfig.Assignment.OT, PartyRolesConfig.Assignment.H2, PartyRolesConfig.Assignment.M2, PartyRolesConfig.Assignment.R2);
            }
        }
    }

    protected override string Resolve(int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        if (Module.FindComponent<CurseOfTheBombpyre>() is { } bombpyre && bombpyre.IsSpreadTarget(actor))
        {
            return Stomp(slot, actor, assignment);
        }

        if (Module.FindComponent<AetherlettingPuddle>() is { } puddles)
        {
            return Aetherletting(puddles, slot, actor, assignment);
        }

        if (Module.FindComponent<AetherlettingCross>() is { } crosses)
        {
            AddSpot(NearestSafe(Arena.Center, slot, actor, 0.5f, crosses));
            return "留在场中附近躲避十字";
        }

        if (Module.FindComponent<Plummet>() is { } plummet && plummet.Towers.Count != 0)
        {
            return Plummet(plummet, assignment);
        }

        if (Module.FindComponent<FatalFlail>() is { ActiveActorsCount: > 0 } || Module.FindComponent<DeadlyDoornail>() is { ActiveActorsCount: > 0 })
        {
            return IsTank(assignment) || Game8 && IsMelee(assignment) ? $"击杀{(IsGroup1(assignment) ? "北" : "南")}侧致命刺锤"
                : IsMelee(assignment) ? "击杀致命电杖，若致命刺锤圆圈过大则转火" : "击杀致命电杖";
        }

        if (Module.FindComponent<BloodyBondage>()?.Towers.Count > 0 && _cells.Count == 4)
        {
            if (!OwnCells(assignment))
            {
                AddSpot(Arena.Center + 4f * GapDirection(WideGap()));
                return "不是你的塔，靠近 Boss 准备引导扇形";
            }
            var index = TowerOrder(assignment);
            AddSpot(_cells[index].Position);
            return $"从正北起顺时针{_ordinals[index]}塔";
        }

        var amp = Module.FindComponent<UltrasonicAmp>()?.CurrentBaits.Count > 0;
        if (amp || Module.FindComponent<UltrasonicSpreadTank>()?.CurrentBaits.Count > 0 || Module.FindComponent<UltrasonicSpreadRest>()?.CurrentBaits.Count > 0
            || Module.FindComponent<UltrasonicSpreadDPS>()?.CurrentBaits.Count > 0)
        {
            return Cleaves(amp, assignment);
        }

        if (Module.FindComponent<BloodyBondageUndeadDeathmatch>() is { } deathmatch && deathmatch.Towers.Count != 0)
        {
            var group1 = IsGroup1(assignment);
            var towers = CollectionsMarshal.AsSpan(deathmatch.Towers);
            var len = towers.Length;
            for (var i = 0; i < len; ++i)
            {
                ref var tower = ref towers[i];
                if (IsNorthwest(tower.Position) == group1)
                {
                    AddSpot(tower.Position);
                }
            }
            return $"{(group1 ? "北/西" : "南/东")}侧 4 人塔";
        }

        return "";
    }

    private string Stomp(int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        var stomp = Module.FindComponent<VampStomp>();
        var spot = (Game8 ? _stompGame8 : _stompToxic)[(int)assignment];
        var close = IsTank(assignment) || IsMelee(assignment);
        if (close && stomp != null)
        {
            spot = 12f * spot.Normalized();
        }
        var bats = Module.FindComponent<BlastBeat>();
        var position = NearestSafe(Arena.Center + spot, slot, actor, 0.5f, stomp, bats);
        AddSpot(IsSafe(position, slot, actor, 0.5f, stomp, bats) ? position : NextSafe(position, slot, actor, DateTime.MaxValue, stomp, bats));
        return Game8 ? close ? $"躲避第一波蝙蝠，随后在{Direction(spot)}近端引爆" : $"躲避蝙蝠，在{Direction(spot)}远端引爆" : $"在{Direction(spot)}点位附近躲避";
    }

    private string Aetherletting(AetherlettingPuddle puddles, int slot, Actor actor, PartyRolesConfig.Assignment assignment)
    {
        var name = _puddleNames[(int)assignment];
        var cones = Module.FindComponent<AetherlettingCone>();
        var dropped = _dropped[slot];
        var angle = _puddles[(int)assignment];
        var aoes = cones != null ? cones.ActiveAOEs(slot, actor) : [];
        var len = Math.Min(aoes.Length, 2);
        for (var i = 0; i < len; ++i)
        {
            var offset = (angle - aoes[i].Rotation).Normalized();
            if (Math.Abs(offset.Deg) < 25f)
            {
                var shift = dropped ? 12f : 3f;
                angle += (offset.Rad > 0f ? shift : -shift).Degrees();
                break;
            }
        }
        if (dropped)
        {
            AddSpot(len != 0 ? Arena.Center + 4f * angle.ToDirection() : Arena.Center);
            return "回场中";
        }
        var target = puddles.IsSpreadTarget(actor);
        AddSpot(Arena.Center + (target ? 19f : 14f) * angle.ToDirection());
        return target ? $"在{name}场边放圈" : $"在{name}等待，轮到你时再去场边放圈";
    }

    private string Plummet(Plummet plummet, PartyRolesConfig.Assignment assignment)
    {
        if (!IsTank(assignment))
        {
            return "远离红圈";
        }
        var north = assignment == PartyRolesConfig.Assignment.MT;
        var towers = CollectionsMarshal.AsSpan(plummet.Towers);
        var best = towers[0].Position;
        var len = towers.Length;
        for (var i = 1; i < len; ++i)
        {
            if (towers[i].Position.Z < best.Z == north)
            {
                best = towers[i].Position;
            }
        }
        AddSpot(best);
        return $"踩{(north ? "北" : "南")}侧的塔";
    }

    private string Cleaves(bool amp, PartyRolesConfig.Assignment assignment)
    {
        if (_cells.Count != 4)
        {
            return "";
        }
        if (OwnCells(assignment))
        {
            return "击杀你的牢房";
        }

        var wide = WideGap();
        if (amp || IsTank(assignment))
        {
            AddSpot(Arena.Center + 6f * GapDirection(wide));
            return amp ? "在宽阔缺口 4 人分摊" : "在宽阔缺口引导扇形";
        }

        var healer = IsSupport(assignment);
        var first = -1;
        var last = -1;
        for (var i = 1; i < 4; ++i)
        {
            var gap = (wide + i) & 3;
            if (GapSize(gap) > 60f)
            {
                first = first < 0 ? gap : first;
                last = gap;
            }
        }
        if (first < 0)
        {
            return "";
        }
        AddSpot(Arena.Center + 6f * GapDirection(healer != Game8 ? first : last));
        return Game8 ? healer ? "在宽阔缺口顺时针第 2 个缺口引导扇形" : "在宽阔缺口顺时针第 1 个缺口分摊"
            : healer ? "在坦克顺时针相邻缺口引导扇形" : "在坦克逆时针相邻缺口分摊";
    }

    private int WideGap()
    {
        var wide = 0;
        for (var i = 1; i < 4; ++i)
        {
            if (GapSize(i) > GapSize(wide))
            {
                wide = i;
            }
        }
        return wide;
    }

    private float GapSize(int index) => (_cells[(index + 1) & 3].Angle - _cells[index].Angle + 360f) % 360f;

    private WDir GapDirection(int index) => (180f - _cells[index].Angle - 0.5f * GapSize(index)).Degrees().ToDirection();

    private int TowerOrder(PartyRolesConfig.Assignment assignment)
    {
        var role = (int)assignment >> 1;
        return Game8 ? role switch
        {
            1 => 3,
            2 => 1,
            3 => 2,
            _ => 0
        } : role;
    }

    private int TowerRole(int order) => Game8 ? order switch
    {
        1 => 2,
        2 => 3,
        3 => 1,
        _ => 0
    } : order;

    private bool IsNorthwest(WPos position)
    {
        var offset = position - Arena.Center;
        return offset.X + offset.Z < 0f;
    }
}
