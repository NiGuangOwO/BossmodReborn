namespace BossMod.Endwalker.Ultimate.DSW2;

// Track from Wroth's cast, before debuffs and signs arrive. Keep original slots
// after a death; only move an unpaired survivor to replace a lost stack partner.
sealed class P6WrothAssignments(BossModule module) : BossComponent(module)
{
    private readonly DSW2Config _config = Service.Config.Get<DSW2Config>();
    private readonly Dictionary<ulong, int> _kinds = [];
    private readonly Dictionary<ulong, int> _priority = [];
    private readonly Dictionary<ulong, int> _slots = [];
    private readonly Dictionary<ulong, int> _markedSlots = [];
    private readonly HashSet<ulong> _wasDead = [];
    private readonly ulong[] _initialSigns = ReadSigns(module.WorldState);
    private static ulong[] ReadSigns(WorldState ws)
    {
        var signs = new ulong[10];
        for (var i = 0; i < signs.Length; ++i)
            signs[i] = ws.Waymarks[(Sign)i];
        return signs;
    }
    private bool _ready, _freshSigns;
    public bool Recovery { get; private set; }
    public bool MissingRoles { get; private set; }
    public bool IncompleteSigns { get; private set; }

    public int Slot(Actor actor) => _slots.GetValueOrDefault(actor.InstanceID, -1);

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.SpreadingFlames)
            _kinds[actor.InstanceID] = 1;
        else if (status.ID == (uint)SID.EntangledFlames)
            _kinds[actor.InstanceID] = 2;
    }

    public override void Update()
    {
        if (!_config.P6WrothNaurAssignments)
            return;

        var party = Raid.WithoutSlot(true, true, true);
        foreach (var (slot, rank) in _config.P6WrothPriority.Resolve(Raid))
            if (Raid[slot] is { } actor)
                _priority[actor.InstanceID] = rank;
        MissingRoles = false;
        foreach (var p in party)
            if (!_priority.ContainsKey(p.InstanceID))
            {
                MissingRoles = true;
                return;
            }

        foreach (var p in party)
            if (p.IsDead)
                _wasDead.Add(p.InstanceID);
        var spreadCount = 0;
        var stackCount = 0;
        foreach (var kind in _kinds.Values)
            if (kind == 1)
                ++spreadCount;
            else if (kind == 2)
                ++stackCount;
        _ready |= spreadCount == 4 && stackCount == 2;
        if (!_ready && _kinds.Count == 0)
            return;
        Recovery = !_ready || party.Length != 8 || Array.Exists(party, p => _wasDead.Contains(p.InstanceID));
        // Stable insertion sort: preserve party order when priorities tie.
        var ordered = (Actor[])party.Clone();
        for (var i = 1; i < ordered.Length; ++i)
        {
            var actor = ordered[i];
            var j = i;
            while (j > 0 && _priority[ordered[j - 1].InstanceID] > _priority[actor.InstanceID])
            {
                ordered[j] = ordered[j - 1];
                --j;
            }
            ordered[j] = actor;
        }
        _slots.Clear();
        foreach (var kind in new[] { 1, 2, 0 })
        {
            var index = kind == 1 ? 0 : 4;
            foreach (var p in ordered)
                if (_kinds.GetValueOrDefault(p.InstanceID) == kind && index < (kind == 1 ? 4 : 6))
                    _slots[p.InstanceID] = index++;
        }

        IncompleteSigns = false;
        if (_config.P6WrothRespectSigns)
        {
            var signs = ReadSigns(WorldState);
            for (var i = 0; i < signs.Length; ++i)
                _freshSigns |= signs[i] != 0 && signs[i] != _initialSigns[i];
            if (_freshSigns)
                ApplySigns(signs, ordered);
            foreach (var (id, slot) in _markedSlots)
                _slots[id] = slot;
        }

        var stacks = Array.FindAll(ordered, p => !p.IsDead && _kinds.GetValueOrDefault(p.InstanceID) == 2 && p.FindStatus(SID.EntangledFlames) != null);
        var free = Array.FindAll(ordered, p => !p.IsDead && p.FindStatus(SID.EntangledFlames) == null && p.FindStatus(SID.SpreadingFlames) == null
            && (_kinds.GetValueOrDefault(p.InstanceID) == 0 || _wasDead.Contains(p.InstanceID)));
        HashSet<ulong> occupied = [];
        foreach (var stack in stacks)
            if (Array.Find(free, p => Slot(p) == Slot(stack)) is { } partner)
                occupied.Add(partner.InstanceID);
        foreach (var stack in stacks)
            if (!Array.Exists(free, p => Slot(p) == Slot(stack)) && Array.Find(free, p => !occupied.Contains(p.InstanceID)) is { } replacement)
            {
                _slots[replacement.InstanceID] = Slot(stack);
                occupied.Add(replacement.InstanceID);
            }
    }

    private void ApplySigns(ulong[] signs, Actor[] ordered)
    {
        // A player with conflicting supported signs falls back to role priority.
        ulong Mark(int i)
        {
            var id = signs[i];
            if (id == 0 || !Array.Exists(ordered, p => p.InstanceID == id))
                return 0;
            for (var j = 0; j < signs.Length; ++j)
                if (j != i && j is not (4 or 7) && signs[j] == id)
                    return 0;
            return id;
        }
        HashSet<int> used = [];
        HashSet<ulong> marked = [];
        for (var i = 0; i < 4; ++i)
            if (Mark(i) is var id && id != 0 && _kinds.GetValueOrDefault(id) == 1)
            {
                _slots[id] = i;
                marked.Add(id);
                used.Add(i);
            }
        if (marked.Count != 0)
        {
            var next = 0;
            foreach (var p in ordered)
            {
                if (_kinds.GetValueOrDefault(p.InstanceID) != 1)
                    continue;
                while (next < 4 && used.Contains(next))
                    ++next;
                if (!marked.Contains(p.InstanceID) && next < 4)
                    _slots[p.InstanceID] = next++;
                _markedSlots[p.InstanceID] = Slot(p);
            }
        }

        var b1 = Mark(5); var b2 = Mark(6); var s1 = Mark(8); var s2 = Mark(9);
        bool Same(ulong a, ulong b) => a != 0 && b != 0 && _kinds.GetValueOrDefault(a) == _kinds.GetValueOrDefault(b);
        bool Pair(ulong a, ulong b) => a != 0 && b != 0 && _kinds.GetValueOrDefault(a) + _kinds.GetValueOrDefault(b) == 2 && !Same(a, b);
        var assigned = true;
        if (Same(b1, b2) && Pair(b1, s1) && Pair(b2, s2))
        {
            _slots[b1] = _slots[s1] = 5;
            _slots[b2] = _slots[s2] = 4;
        }
        else if (Same(b1, s1) && Pair(b1, b2) && Pair(s1, s2))
        {
            _slots[b1] = _slots[b2] = 5;
            _slots[s1] = _slots[s2] = 4;
        }
        else if (Pair(b1, s1) && b2 == 0 && s2 == 0)
        {
            foreach (var p in ordered)
                if (_kinds.GetValueOrDefault(p.InstanceID) != 1)
                    _slots[p.InstanceID] = 4;
            _slots[b1] = _slots[s1] = 5;
        }
        else if ((Same(b1, b2) && s1 == 0 && s2 == 0 && _kinds.GetValueOrDefault(b1) != 1)
            || (Same(s1, s2) && b1 == 0 && b2 == 0 && _kinds.GetValueOrDefault(s1) != 1))
        {
            _slots[b1 != 0 ? b1 : s1] = 5;
            _slots[b2 != 0 ? b2 : s2] = 4;
        }
        else
        {
            assigned = false;
            IncompleteSigns = signs[5] != 0 || signs[6] != 0 || signs[8] != 0 || signs[9] != 0;
        }
        if (assigned)
            foreach (var p in ordered)
                if (_kinds.GetValueOrDefault(p.InstanceID) != 1)
                    _markedSlots[p.InstanceID] = Slot(p);
    }
}
