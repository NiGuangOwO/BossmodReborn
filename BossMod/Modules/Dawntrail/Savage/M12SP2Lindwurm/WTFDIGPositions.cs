namespace BossMod.Dawntrail.Savage.M12S2Lindwurm;

using static PartyRolesConfig;

sealed partial class WTFDIGPositions(BossModule module) : WTFDIGSpots(module)
{
    private readonly M12S2LindwurmConfig _config = Service.Config.Get<M12S2LindwurmConfig>();
    private ManaSphere.Sphere? _northOrb;
    private ManaSphere.Sphere? _southOrb;

    private static readonly string[] _clockNames = ["北", "东北", "东", "东南", "南", "西南", "西", "西北"];
    private static readonly string[] _roleNames = ["Boss 连线", "无连线", "扇形连线", "扇形连线", "分摊连线", "分摊连线", "核爆大圈连线", "核爆大圈连线"];

    private static readonly WDir[] _cloneZoneStart = [new(0f, -10.8f), new(0f, 19f), new(2.8f, -19f), new(-2.8f, -19f), new(7.5f, -17.9f), new(-7.5f, -17.9f), new(18.6f, 5.4f), new(-18.6f, 5.4f)];
    private static readonly WDir[] _wallStart = [new(0f, -10.9f), new(0f, 18.8f), new(6.4f, -17.9f), new(-6.4f, -17.9f), new(2.3f, -18.8f), new(-2.3f, -18.8f), new(19f, 0f), new(-19f, 0f)];
    private static readonly WDir[] _cloneZoneFar = [new(10.9f, -10.8f), new(-10.9f, -10.8f), default, default, default, default, new(13.7f, -10.8f), new(-13.7f, -10.8f)];
    private static readonly WDir[] _cloneZoneNear = [new(7.2f, -9.4f), new(-7.2f, -9.4f), default, default, default, default, new(4.3f, -9.4f), new(-4.3f, -9.4f)];
    private static readonly WDir[] _dnFar = [new(-8.6f, -7.5f), new(8.6f, -7.5f), default, default, default, default, new(10.5f, -5.5f), new(-10.5f, -5.5f)];
    private static readonly WDir[] _dnNear = [new(-7.2f, -7.4f), new(7.2f, -7.4f), default, default, default, default, new(4.8f, -8.8f), new(-4.8f, -8.8f)];

    protected override bool Enabled => _config.UseWTFDIG;

    private bool Banana => _config.Rep2Strategy == Replication2Strategy.BananaCodex;

    private WDir Relative(WDir offset) => Banana ? new(offset.Z, -offset.X) : offset;

    private static bool IsProtean(Replication2Role role) => role.IsCone || role.IsStack;

    private static bool IsEast(Replication2Role role) => role is Replication2Role.Boss or Replication2Role.Cone1 or Replication2Role.Stack1 or Replication2Role.Defam1;

    private static bool IsClose(Assignment assignment) => IsTank(assignment) || IsMelee(assignment);

    public override void Update()
    {
        UpdateIdyllic();

        if (Module.FindComponent<ManaSphere>() is not { } mana)
        {
            _northOrb = _southOrb = null;
            return;
        }
        if (_northOrb != null || mana.Spheres.Count != 8)
        {
            return;
        }
        for (var i = 0; i < 8; ++i)
        {
            var sphere = mana.Spheres[i];
            if (!mana.ShouldDelay(sphere))
            {
                continue;
            }
            if (_northOrb == null || sphere.Origin.Z < _northOrb.Origin.Z)
            {
                _northOrb = sphere;
            }
            if (_southOrb == null || sphere.Origin.Z > _southOrb.Origin.Z)
            {
                _southOrb = sphere;
            }
        }
    }

    protected override string Resolve(int slot, Actor actor, Assignment assignment)
    {
        if (Module.FindComponent<Replication1Guidance>() is { } replication1)
        {
            return ResolveReplication1(slot, actor, assignment, replication1);
        }
        if (Module.FindComponent<IdyllicDreamArena>() is { } arena)
        {
            return ResolveIdyllic(slot, actor, assignment, arena);
        }
        if (Module.FindComponent<ManaSphere>() is { } mana)
        {
            return ResolveSuperchain(slot, assignment, mana);
        }
        if (Module.FindComponent<Replication2Staging>() is { } staging)
        {
            return ResolveReplication2(slot, actor, assignment, staging);
        }
        return "";
    }

    private string ResolveReplication1(int slot, Actor actor, Assignment assignment, Replication1Guidance guidance)
    {
        if (guidance.Position(slot, actor, assignment) is { } position)
        {
            AddSpot(NearestSafe(position, slot, actor, 0.5f, Module.FindComponent<WingedScourge>(), Module.FindComponent<WingedScourgeSecond>()));
        }
        if (!guidance.BaitsAssigned)
        {
            return "与搭档站在一起，引导最近的分身";
        }
        var clone = IsClose(assignment) ? "内侧" : "外侧";
        return guidance.TakesFire(actor) ? $"分摊{clone}火分身" : $"单吃{clone}暗分身";
    }

    private string ResolveReplication2(int slot, Actor actor, Assignment assignment, Replication2Staging staging)
    {
        if (staging.PlayersBySlot[slot] is not { } clone)
        {
            return "";
        }
        if (!staging.WurmsAssigned)
        {
            return ResolveTether(staging, clone.WantedRole ?? Replication2Role.None, clone.Clock);
        }

        var role = staging.WurmsBySlot[slot]?.AssignedRole ?? Replication2Role.None;
        var start = Relative((_config.Rep2Strategy == Replication2Strategy.CloneZone ? _cloneZoneStart : _wallStart)[(int)role]);
        if (Module.FindComponent<Replication2ManaBurst>() != null)
        {
            AddSpot(start);
            return role switch
            {
                Replication2Role.Boss => "引导 Boss 跳跃",
                Replication2Role.None or Replication2Role.Defam1 or Replication2Role.Defam2 => "核爆大圈，往外走",
                _ => "引导扇形"
            };
        }
        if (Module.FindComponent<Replication2HeavySlam>() != null || Module.FindComponent<Replication2HemorrhagicProjection>() != null)
        {
            var side = IsEast(role) ? 1f : -1f;
            var cone = role.IsCone;
            AddSpot(Relative(_config.Rep2Strategy switch
            {
                Replication2Strategy.CloneZone => cone ? new(4.6f * side, -8.4f) : new(6.1f * side, -7f),
                Replication2Strategy.BananaCodex => cone ? new(3f * side, -7.7f) : new(5f * side, -5f),
                _ => cone ? new(5.9f * side, -16.4f) : new(6.3f * side, -13.6f)
            }));
            var group = $"{Direction(Relative(new(side, 0f)))}侧 4 人分摊";
            return !cone ? group : Banana ? $"{group}，站在 Boss 目标圈内面向 Boss" : $"{group}，留在北侧面向场外";
        }
        if (Module.FindComponent<Replication2ReenactmentAOEs>() is not { } replay)
        {
            AddSpot(NearestSafe(Arena.Center + Relative(new(0f, -15f)), slot, actor, 1f, Module.FindComponent<SnakingKick>()));
            return "躲到 Boss 身后";
        }
        return ResolveReenactment(slot, actor, assignment, role, start, replay);
    }

    private string ResolveTether(Replication2Staging staging, Replication2Role wanted, Clockspot clock)
    {
        if (staging.WurmsOrganized && wanted != Replication2Role.None)
        {
            var count = staging.WurmClones.Count;
            for (var i = 0; i < count; ++i)
            {
                var wurm = staging.WurmClones[i];
                if (wurm.AssignedRole == wanted)
                {
                    var offset = wurm.Actor.Position - Arena.Center;
                    AddSpot(offset.LengthSq() > 4f ? wurm.Actor.Position - 1.5f * offset.Normalized() : wurm.Actor.Position);
                }
            }
        }
        return $"{_clockNames[(int)clock]}分身：{_roleNames[(int)wanted]}";
    }

    private string ResolveReenactment(int slot, Actor actor, Assignment assignment, Replication2Role role, WDir start, Replication2ReenactmentAOEs replay)
    {
        var resolved = replay.NumCasts + (Module.FindComponent<Replication2ReenactmentTowers>()?.NumCasts ?? 0);
        if (resolved < 2)
        {
            var far = Module.FindComponent<Replication2TimelessSpite>()?.Far;
            if (Banana)
            {
                var boss = Module.PrimaryActor.Position;
                AddSpot(boss + Relative(role switch
                {
                    Replication2Role.Cone1 => new(7.3f, 0f),
                    Replication2Role.Cone2 => new(-7.3f, 0f),
                    Replication2Role.Stack1 => new(3.3f, 1.8f),
                    Replication2Role.Stack2 => new(-3.3f, 1.8f),
                    _ => new WDir(0f, -5.2f)
                }));
                return role.IsCone ? "远端引导（最大近战距离）" : role.IsStack ? "近端引导（Boss 目标圈内）" : "精准踩在 Boss 目标圈线上";
            }
            if (IsProtean(role))
            {
                AddSpot(start);
                return "引导扇形";
            }
            var cloneZone = _config.Rep2Strategy == Replication2Strategy.CloneZone;
            var partner = role is Replication2Role.Boss or Replication2Role.None;
            if (far == null)
            {
                var east = cloneZone ? IsEast(role) : role is Replication2Role.None or Replication2Role.Defam1;
                AddSpot(new WDir(east ? 8f : -8f, cloneZone ? -9.8f : -8f));
                return "两人配对准备连线分摊";
            }
            AddSpot((far.Value ? cloneZone ? _cloneZoneFar : _dnFar : cloneZone ? _cloneZoneNear : _dnNear)[(int)role]);
            return partner ? "分摊双人分摊" : $"引导双人分摊（{(far.Value ? "远" : "近")}）";
        }
        if (resolved >= 8)
        {
            return "";
        }

        if (Banana)
        {
            if (IsProtean(role))
            {
                AddSpot(Relative(role switch
                {
                    Replication2Role.Cone1 => new(6.8f, -17.4f),
                    Replication2Role.Stack1 => new(3.3f, -18.5f),
                    Replication2Role.Stack2 => new(-3.3f, -18.5f),
                    _ => new(-6.8f, -17.4f)
                }));
                return "沿墙边引导扇形";
            }
            var second = resolved >= 4;
            AddSpot(Relative(new(second ? 10f : -10f, -9.6f)));
            return second ? "去西北侧踩分身塔分摊" : "去西南侧踩分身塔分摊";
        }

        var close = IsClose(assignment);
        if (resolved is 4 or 5)
        {
            AddSpot(new WDir(close ? 13.6f : -13.6f, 0f));
            return $"分身分摊（{(close ? "东" : "西")}侧）";
        }
        var dodge = _config.Rep2Strategy != Replication2Strategy.CloneZone ? new WDir(close ? 3f : -3f, -15f)
            : resolved < 4 ? close ? new(12.6f, -9.1f) : new(-13.5f, -12f) : close ? new(10.4f, -11.8f) : new WDir(-13.8f, 0f);
        AddSpot(NearestSafe(Arena.Center + dodge, slot, actor, 0.7f, replay));
        return resolved < 4 ? "躲避第一轮核爆大圈与顺劈" : "躲避第二轮核爆大圈与顺劈";
    }

    private string ResolveSuperchain(int slot, Assignment assignment, ManaSphere mana)
    {
        var beta = mana.IsBeta(slot);
        if (Module.FindComponent<Netherworld>()?.Far is { } far)
        {
            var boss = Module.PrimaryActor.Position;
            var offset = boss - Arena.Center;
            var direction = offset.LengthSq() > 1f ? offset.Normalized() : new(1f, 0f);
            var outer = boss + (offset.Length() < 9.5f ? 8.7f : -8.7f) * direction;
            AddSpot(beta == far ? outer : boss + 1.5f * direction.OrthoL());
            return beta ? $"β：踩{(far ? "远" : "近")}侧分摊" : "α：远离分摊";
        }

        if (!mana.HaveDebuff || mana.Spheres.Count == 0 && mana.BlackHoles[0].WaveCounts[0] == 0 && mana.BlackHoles[1].WaveCounts[0] == 0)
        {
            return "";
        }
        if (beta && !mana.SwapDone && (IsTank(assignment) ? _northOrb : _southOrb) is { Order: 0 } orb && mana.Spheres.Contains(orb))
        {
            AddSpot(orb.Actor.Position);
            return IsTank(assignment) ? "β：单人撞北球" : "β：一起撞南球";
        }
        if (!beta && !mana.SwapDone)
        {
            AddSpot(default(WDir));
            return "α：留在场中";
        }

        var wave = Module.FindComponent<BloodWakeningReplay>()?.ActiveWave == 1 ? 1 : 0;
        for (var side = 0; side < 2; ++side)
        {
            if (mana.WaveHas(side, wave, ManaSphere.Shape.GreenDonut) && mana.WaveHas(side, wave, ManaSphere.Shape.OrangeBowtie))
            {
                AddSpot(mana.BlackHoles[side].Position + new WDir(0f, -3.2f));
                return $"{(side == 0 ? "西" : "东")}侧黑洞，站在黑洞北侧";
            }
        }
        return "";
    }
}
