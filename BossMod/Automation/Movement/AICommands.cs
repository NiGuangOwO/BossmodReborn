using System.Globalization;

namespace BossMod.AI;

sealed class AICommands : IDisposable
{
    public static readonly (string, string)[] Help =
    [
        ("on", "开启自动移动。"),
        ("off", "关闭自动移动。"),
        ("toggle", "切换自动移动开关。"),
        ("ui", "显示或隐藏自动移动窗口。"),
        ("follow slotX", "跟随指定队伍位置的队员，例如 follow slot1。"),
        ("follow name", "按名称跟随队员。"),
        ("movement", "在完整移动和仅身位之间切换。"),
        ("movement full/positional", "设置为完整移动或仅身位。"),
        ("forbidmovement", "暂停或恢复移动。"),
        ("forbidmovement on/off", "暂停（on）或恢复（off）移动。"),
        ("idlewhilemounted", "切换骑乘时待机。"),
        ("idlewhilemounted on/off", "设置骑乘时待机开关。"),
        ("followcombat", "切换战斗中跟随。关闭时也会关闭 Boss 战中跟随。"),
        ("followcombat on/off", "设置战斗中跟随开关。关闭时也会关闭 Boss 战中跟随。"),
        ("followmodule", "切换 Boss 战中跟随。开启时也会开启战斗中跟随。"),
        ("followmodule on/off", "设置 Boss 战中跟随开关。开启时也会开启战斗中跟随。"),
        ("followoutofcombat", "切换脱战时跟随。"),
        ("followoutofcombat on/off", "设置脱战时跟随开关。"),
        ("followtarget", "切换跟随当前目标。"),
        ("followtarget on/off", "设置跟随当前目标开关。"),
        ("targetmaster", "切换是否将跟随对象设为焦点目标。"),
        ("positional X", "设置身位，可用 any、flank、rear 或 front。"),
        ("maxdistancetarget X", "设置当前职能与目标的最大距离（码）。"),
        ("maxdistanceslot X", "设置跟随距离（码），默认 1。"),
        ("mindistance X", "设置当前职能与目标的最小距离（码），默认 0。"),
        ("prefdistance X", "设置与危险区域的额外距离（码），默认 0。"),
        ("movedelay X", "设置移动反应延迟（秒），默认 0。"),
        ("useactions", "切换自动移动时是否选择目标并使用技能。"),
        ("useactions on/off", "允许（on）或禁止（off）自动移动选择目标并使用技能。"),
        ("manualtarget", "切换自动移动时的手动选目标设置。"),
        ("manualtarget on/off", "设置自动移动时是否手动选择目标。"),
        ("obstaclemaps", "切换障碍地图加载。"),
        ("obstaclemaps on/off", "设置障碍地图加载开关。"),
        ("setpresetname X", "设置预设并开启自动移动，例如 setpresetname movement only。使用 null 清除预设。"),
    ];

    private readonly record struct Toggle(string Name, string Label, Func<AIConfig, bool> Get, Action<AIConfig, bool> Set);
    private readonly record struct Number(string Name, string Label, string Unit, string Kind, Func<AIConfig, Role, float, float> Set);

    private static readonly Toggle[] _toggles =
    [
        new("FORBIDMOVEMENT", "暂停移动", c => c.ForbidMovement, (c, v) => c.ForbidMovement = v),
        new("IDLEWHILEMOUNTED", "骑乘时待机", c => c.ForbidAIMovementMounted, (c, v) => c.ForbidAIMovementMounted = v),
        new("FOLLOWOUTOFCOMBAT", "脱战时跟随", c => c.FollowOutOfCombat, (c, v) => c.FollowOutOfCombat = v),
        new("FOLLOWCOMBAT", "战斗中跟随", c => c.FollowDuringCombat, (c, v) =>
        {
            c.FollowDuringCombat = v;
            if (!v)
            {
                c.FollowDuringActiveBossModule = false;
            }
        }),
        new("FOLLOWMODULE", "Boss 战中跟随", c => c.FollowDuringActiveBossModule, (c, v) =>
        {
            c.FollowDuringActiveBossModule = v;
            if (v)
            {
                c.FollowDuringCombat = true;
            }
        }),
        new("FOLLOWTARGET", "跟随当前目标", c => c.FollowTarget, (c, v) => c.FollowTarget = v),
        new("USEACTIONS", "使用技能", c => c.AllowActions, (c, v) => c.AllowActions = v),
        new("FORBIDACTIONS", "禁用技能", c => !c.AllowActions, (c, v) => c.AllowActions = !v),
        new("MANUALTARGET", "手动选择目标", c => c.ManualTarget2, (c, v) => c.ManualTarget2 = v),
        new("OBSTACLEMAPS", "障碍物地图", c => c.UseObstacleMaps, (c, v) => c.UseObstacleMaps = v),
#if DEBUG
        new("NAVREBORN", "NavReborn 避障", c => c.UseNavReborn, (c, v) => c.UseNavReborn = v),
#endif
    ];

    private static readonly Number[] _numbers =
    [
        new("MAXDISTANCETARGET", "与目标的最大距离", "码", "距离", (c, role, v) => SetTargetDistance(c, role, v, false)),
        new("MAXDISTANCESLOT", "与跟随对象的最大距离", "码", "距离", (c, _, v) => c.MaxDistanceToSlot = v),
        new("MINDISTANCE", "与目标的最小距离", "码", "距离", (c, role, v) => SetTargetDistance(c, role, v, true)),
        new("PREFDISTANCE", "与危险区域的额外距离", "码", "距离", (c, _, v) => c.PreferredDistance = v),
        new("MOVEDELAY", "移动反应延迟", "秒", "延迟", (c, _, v) => (float)(c.MoveDelay = v)),
    ];

    private static readonly AIConfig _config = Service.Config.Get<AIConfig>();
    private readonly AIManager _ai;

    public AICommands(AIManager ai)
    {
        _ai = ai;
        Service.CommandManager.AddHandler("/bmrai", new Dalamud.Game.Command.CommandInfo(OnCommand) { HelpMessage = "切换自动移动" });
    }

    public void Dispose() => Service.CommandManager.RemoveHandler("/bmrai");

    private static void Echo(string message)
    {
        if (_config.EchoToChat)
        {
            Service.ChatGui.Print(message);
        }
    }

    private void OnCommand(string cmd, string message)
    {
        var args = message.Split(' ');
        if (args.Length == 0)
        {
            return;
        }

        var name = args[0].ToUpperInvariant();
        if (Array.FindIndex(_toggles, t => t.Name == name) is var toggleIndex && toggleIndex >= 0)
        {
            Fire(HandleToggle(_toggles[toggleIndex], args));
            return;
        }

        if (Array.FindIndex(_numbers, n => n.Name == name) is var numberIndex && numberIndex >= 0)
        {
            Fire(HandleNumber(_numbers[numberIndex], args));
            return;
        }

        switch (name)
        {
            case "ON":
                _ai.SwitchToFollow(_config.FollowSlot);
                break;
            case "OFF":
                _ai.SwitchToIdle();
                break;
            case "TOGGLE":
                if (_ai.Beh == null)
                {
                    _ai.SwitchToFollow(_config.FollowSlot);
                }
                else
                {
                    _ai.SwitchToIdle();
                }
                break;
            case "TARGETMASTER":
                _config.FocusTargetMaster = !_config.FocusTargetMaster;
                Fire(true);
                break;
            case "UI":
                _config.DrawUI = !_config.DrawUI;
                Echo($"[BMRAI] 自动移动窗口已{(_config.DrawUI ? "显示" : "隐藏")}");
                Fire(true);
                break;
            case "FOLLOW":
                Fire(HandleFollow(args));
                break;
            case "MOVEMENT":
                Fire(HandleMovementMode(args));
                break;
            case "POSITIONAL":
                Fire(HandlePositional(args));
                break;
            case "SETPRESETNAME":
                Fire(HandleSetPreset(args));
                break;
            default:
                Echo($"[BMRAI] 未知命令：{args[0]}");
                break;
        }
    }

    private static void Fire(bool modified)
    {
        if (modified)
        {
            _config.Modified.Fire();
        }
    }

    private static bool HandleToggle(Toggle toggle, string[] args)
    {
        var before = toggle.Get(_config);
        bool value;
        if (args.Length == 1)
        {
            value = !before;
        }
        else
        {
            switch (args[1].ToUpperInvariant())
            {
                case "ON":
                    value = true;
                    break;
                case "OFF":
                    value = false;
                    break;
                default:
                    Echo($"[BMRAI] 未知的 {toggle.Name.ToLowerInvariant()} 参数：{args[1]}");
                    return false;
            }
        }

        var snapshot = (_config.FollowDuringCombat, _config.FollowDuringActiveBossModule);
        toggle.Set(_config, value);
        Echo($"[BMRAI] {toggle.Label}已{(toggle.Get(_config) ? "开启" : "关闭")}");
        return before != toggle.Get(_config) || snapshot != (_config.FollowDuringCombat, _config.FollowDuringActiveBossModule);
    }

    private bool HandleNumber(Number number, string[] args)
    {
        if (args.Length < 2)
        {
            Echo($"[BMRAI] 缺少{number.Kind}数值。");
            return false;
        }

        if (!float.TryParse(args[1].Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) || !float.IsFinite(value))
        {
            Echo($"[BMRAI] {number.Kind}数值无效。");
            return false;
        }

        value = number.Set(_config, _ai.WorldState.Party.Player()?.Role ?? Role.None, value);
        Echo($"[BMRAI] {number.Label}已设为 {value.ToString(CultureInfo.InvariantCulture)}{number.Unit}");
        return true;
    }

    private static float SetTargetDistance(AIConfig config, Role role, float value, bool minimum)
    {
        var range = config.TargetDistanceFor(role);
        value = minimum ? Math.Clamp(value, 0f, range.Maximum) : Math.Clamp(value, range.Minimum, TargetDistanceRange.Limit);
        config.SetTargetDistance(role, minimum ? range with { Minimum = value } : range with { Maximum = value });
        return value;
    }

    private bool HandleFollow(string[] args)
    {
        if (args.Length < 2)
        {
            Echo("[BMRAI] 缺少跟随目标。");
            return false;
        }

        var before = _config.FollowSlot;
        if (args[1].StartsWith("Slot", StringComparison.OrdinalIgnoreCase) && int.TryParse(args[1].AsSpan(4), out var slot) && slot is >= 1 and <= 8)
        {
            _ai.SwitchToFollow(slot - 1);
            _config.FollowSlot = slot - 1;
            return before != _config.FollowSlot;
        }

        var memberName = string.Join(' ', args, 1, args.Length - 1);
        var memberIndex = FindPartyMemberByName(memberName);
        if (memberIndex < 0)
        {
            Echo($"[BMRAI] 找不到队员：{memberName}");
            return false;
        }

        _ai.SwitchToFollow(memberIndex);
        _config.FollowSlot = memberIndex;
        return before != _config.FollowSlot;
    }

    private static bool HandleMovementMode(string[] args)
    {
        var before = _config.MovementMode;
        if (args.Length == 1)
        {
            _config.MovementMode = _config.MovementMode == AIMovementMode.Full ? AIMovementMode.PositionalOnly : AIMovementMode.Full;
        }
        else
        {
            switch (args[1].ToUpperInvariant())
            {
                case "FULL":
                    _config.MovementMode = AIMovementMode.Full;
                    break;
                case "POSITIONAL":
                case "POSITIONALS":
                case "POSITIONALONLY":
                    _config.MovementMode = AIMovementMode.PositionalOnly;
                    break;
                default:
                    Echo($"[BMRAI] 未知移动模式：{args[1]}");
                    return false;
            }
        }
        Echo($"[BMRAI] 移动模式已设为{(_config.MovementMode == AIMovementMode.Full ? "完整移动" : "仅身位")}");
        return before != _config.MovementMode;
    }

    private static bool HandlePositional(string[] args)
    {
        if (args.Length < 2)
        {
            Echo("[BMRAI] 缺少身位类型。");
            return false;
        }

        Positional? positional = args[1].ToUpperInvariant() switch
        {
            "ANY" => Positional.Any,
            "FLANK" => Positional.Flank,
            "REAR" => Positional.Rear,
            "FRONT" => Positional.Front,
            _ => null
        };
        if (positional == null)
        {
            Echo($"[BMRAI] 未知身位：{args[1]}");
            return false;
        }

        var before = _config.DesiredPositional;
        _config.DesiredPositional = positional.Value;
        Echo($"[BMRAI] 身位已设为 {(_config.DesiredPositional switch { Positional.Front => "正面", Positional.Flank => "侧面", Positional.Rear => "背面", _ => "任意" })}");
        return before != _config.DesiredPositional;
    }

    private bool HandleSetPreset(string[] args)
    {
        if (args.Length < 2)
        {
            Echo("请指定预设名称。");
            return false;
        }

        var before = _config.PresetName;
        var userInput = string.Join(" ", args, 1, args.Length - 1).Trim();
        if (userInput == "null" || string.IsNullOrWhiteSpace(userInput))
        {
            _ai.SetPreset(null, true);
            Echo("已清除预设。");
            return before != _config.PresetName;
        }

        var preset = _ai.FindPreset(userInput);
        if (preset == null)
        {
            if (_config.EchoToChat)
            {
                Service.ChatGui.PrintError($"找不到预设“{userInput}”");
            }
            return false;
        }

        Echo($"预设已从“{_ai.Preset?.Name ?? "无"}”切换为“{preset.Name}”");
        _ai.SetPreset(preset, true);
        return before != _config.PresetName;
    }

    private int FindPartyMemberByName(string name)
    {
        for (var i = 0; i < PartyState.MaxPartySize; ++i)
        {
            var member = _ai.WorldState.Party[i];
            if (member != null && member.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }
        return -1;
    }
}
