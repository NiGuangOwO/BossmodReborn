using BossMod.AI;
using BossMod.Autorotation;
using BossMod.ClassShared;
using BossMod.Pathfinding;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using RebornMaterial;

namespace BossMod.RebornUI;

internal static class SettingsLayout
{
    public static readonly Action<ConfigNode, UITree, WorldState> NoCustom = static (_, _, _) => { };

    public sealed record class Node
    {
        public string? Name { get; init; }
        public FontAwesomeIcon Icon { get; init; }
        public string? Description { get; init; }
        public string[] Tags { get; init; } = [];
        public (M3Severity Severity, FontAwesomeIcon Icon, string Text)? Notice { get; init; }
        public Dictionary<string, Field> Fields { get; init; } = [];
        public Action<ConfigNode, UITree, WorldState>? Custom { get; init; }
        public Action<ConfigNode, string, UITree, WorldState>? SectionLead { get; init; }
        public Action<ConfigNode, string, UITree, WorldState>? SectionExtras { get; init; }
    }

    public sealed record class Field(M3ColorChoice[]? Choices = null);

    internal static readonly M3ColorChoice[] AccentChoices = M3Appearance.AccentPresets("青色", M3ColorMath.FromRgb(0x5BA7B7));

    private const string AIMovementSection = "自动移动";
    private const string AIFollowingSection = "跟随";
    private const string AIPresetSection = "预设";

    public static Node? For(Type type) => _nodes.GetValueOrDefault(type);

    private static readonly Dictionary<Type, Node> _nodes = new()
    {
        [typeof(InterfaceConfig)] = new()
        {
            Name = "外观",
            Icon = FontAwesomeIcon.Palette,
            Description = "强调色、大小、间距、动画和布局",
            Tags = ["interface", "theme", "accent", "scale", "size", "material", "animation", "motion", "window", "opacity", "blur"],
            Fields = new() { [nameof(InterfaceConfig.AccentColor)] = new(Choices: AccentChoices) },
        },

        [typeof(BossModuleConfig)] = new()
        {
            Name = "雷达与提示",
            Icon = FontAwesomeIcon.Bullseye,
            Description = "雷达窗口、提示内容及 Boss 模块权限",
            Tags = ["boss modules and radar", "radar", "hints", "arena", "3d"],

            Custom = NoCustom,
            SectionExtras = static (node, section, _, _) =>
            {
                if (section == "雷达窗口" && M3Widgets.RowButton("雷达窗口位置###recenter", "居中",
                    "将雷达窗口移回屏幕中央，也可使用 /bmr radar reset。", icon: FontAwesomeIcon.Crosshairs))
                {
                    Service.BossModWindow?.RecenterWindow();
                }
                else if (section == "提示")
                {
                    var config = (BossModuleConfig)node;
                    ImGui.TextUnformatted("提示预览");
                    using (ImRaii.PushColor(ImGuiCol.Text, MaterialUI.TextColor(Colors.TextColor11)))
                    {
                        UIText.DrawHint("即将受到全屏伤害", config);
                    }

                    using (ImRaii.PushColor(ImGuiCol.Text, MaterialUI.TextColor(Colors.Danger)))
                    {
                        UIText.DrawHint("离开范围攻击区域！", config);
                    }

                    using (ImRaii.PushColor(ImGuiCol.Text, MaterialUI.TextColor(Colors.Safe)))
                    {
                        UIText.DrawHint("已处于安全位置", config);
                    }
                }
            },
        },

        [typeof(ModuleConfig)] = new()
        {
            Name = "战斗设置",
            Icon = FontAwesomeIcon.SlidersH,
            Description = "各场战斗的策略、分工与提示",
            Tags = ["encounter-specific settings", "strategy"],
            Notice = (M3Severity.Info, FontAwesomeIcon.InfoCircle, "各场战斗的策略与提示。也可在支持的战斗页面点击战斗旁的齿轮按钮打开。"),
        },

        [typeof(PartyRolesConfig)] = new()
        {
            Name = "队伍职责",
            Icon = FontAwesomeIcon.Users,
            Description = "为需要职责分工的战斗策略分配队员职责",
            Tags = ["party roles assignment", "mt", "ot", "h1", "h2"],
            Custom = static (node, _, ws) => PartyRolesPanel.Draw((PartyRolesConfig)node, ws),
        },

        [typeof(ColorConfig)] = new()
        {
            Name = "颜色",
            Icon = FontAwesomeIcon.Palette,
            Description = "雷达、冷却规划与调试视图使用的颜色，均可恢复默认值",
            Tags = ["color scheme", "colour"],
        },

        [typeof(ActionTweaksConfig)] = new()
        {
            Icon = FontAwesomeIcon.Wrench,
            Description = "调整技能的排队、选目标和执行方式，同时影响手动操作和 BossMod 的冷却规划与自动移动。",

            Custom = NoCustom,
            SectionExtras = static (node, section, _, _) =>
            {
                if (section == "目标选择")
                {
                    SmartTargetingRow((ActionTweaksConfig)node);
                }
            },
        },

        [typeof(SmartRotationConfig)] = new() { Icon = FontAwesomeIcon.Compass },
        [typeof(OutOfCombatActionsConfig)] = new()
        {
            Icon = FontAwesomeIcon.Walking,
        },
        [typeof(SharedActionsConfig)] = new() { Icon = FontAwesomeIcon.ExchangeAlt },

        [typeof(AIConfig)] = new()
        {
            Icon = FontAwesomeIcon.Robot,
            Description = "跟随队员、移动到战斗模块找到的安全位置，或仅调整身位。",
            Tags = ["ai", "follow", "positional", "movement"],
            SectionLead = static (_, section, _, _) =>
            {
                if (AIManager.Instance is not { } ai)
                {
                    return;
                }

                if (section == AIMovementSection)
                {
                    AIControls.EnabledRow(ai, true);
                }
                else if (section == AIFollowingSection && Service.Config.Get<AIConfig>().MovementMode != AIMovementMode.Full)
                {
                    M3Widgets.Banner("##ai_following_off", "仅身位模式下已停用跟随。", M3Severity.Info, FontAwesomeIcon.InfoCircle);
                    ImGui.Dummy(new(0f, M3.Space1));
                }
                else if (section == AIPresetSection)
                {
                    AIControls.PresetRow(ai, "启用预设后，其移动和选目标模块将覆盖本页设置。选择“无”即可使用本页设置。");
                }
            },
        },

        [typeof(PlannerConfig)] = new()
        {
            Name = "冷却规划",
            Icon = FontAwesomeIcon.CalendarAlt,
            Description = "设置冷却规划运行、暂停和恢复的条件。",
            Tags = ["plan", "planner", "cooldown"],
        },

        [typeof(ZoneModuleConfig)] = new()
        {
            Name = "副本自动化",
            Icon = FontAwesomeIcon.Route,
            Description = "可自动完成任务战斗和单人副本的区域模块",
            Tags = ["full duty automation", "zone", "quest"],
        },

        [typeof(ReplayManagementConfig)] = new()
        {
            Icon = FontAwesomeIcon.Film,
            Description = "录制战斗以反馈问题、开发模块和制作冷却规划",
            Tags = ["record", "log", "upload"],
            SectionExtras = static (_, section, _, _) =>
            {
                if (section == "上传")
                {
                    Service.ReplayUploader?.Draw();
                }
            },
        },

        [typeof(DeveloperConfig)] = new()
        {
            Name = "开发者",
            Icon = FontAwesomeIcon.Code,
            Description = "供 BossMod Reborn 开发者使用的设置",
            Tags = ["developer settings", "obstacle", "replay library", "download", "packets", "dump"],
            SectionExtras = static (_, section, _, _) =>
            {
                if (section == "回放库")
                {
                    Service.ReplayLibrary?.Draw();
                }
            },
        },
    };

    private static void SmartTargetingRow(ActionTweaksConfig config)
    {
        var externalRotationEnabled = ActionTweaksConfig.IsRSREnabled();
        const string supporting = "常规目标（鼠标悬停或主目标）不适用于技能时，自动选择合适目标（例如将退避用于另一名坦克）。";
        var row = M3SettingRow.Begin("智能选择技能目标", externalRotationEnabled ? $"{supporting}\n当前已加载 Rotation Solver Reborn 或 AEAssist4，此设置不生效。" : $"{supporting}\n仅在开启手动技能自定义队列时生效。加载 Rotation Solver Reborn 或 AEAssist4 后无效。",
            M3Widgets.SwitchSize(), externalRotationEnabled ? M3.Scheme.Error : null);
        ImGui.SetCursorScreenPos(row.ControlPosition);
        if (M3Widgets.Switch("##SmartTargeting", ref config.SmartTargeting))
        {
            config.Modified.Fire();
        }
        M3SettingRow.End(row);
    }
}
