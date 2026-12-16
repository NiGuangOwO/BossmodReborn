using Dalamud.Interface;
using RebornMaterial;

namespace BossMod.AI;

sealed class AIManagementWindow : UIWindow
{
    private static readonly AIConfig _config = Service.Config.Get<AIConfig>();
    private const string _windowID = "###AI debug window";
    private static readonly M3Segment[] _positionalSegments = [new("任意"), new("侧面"), new("背面"), new("正面")];
    private static readonly M3Segment[] _modeSegments =
    [
        new("完整移动", FontAwesomeIcon.Running, "躲避机制、跟随队员或目标，并调整身位。"),
        new("仅身位", FontAwesomeIcon.Crosshairs, "处于近战范围内时，只移动到目标侧面或背面。不会躲避机制或跟随队员。"),
    ];

    private readonly AIManager _manager;
    private readonly EventSubscriptions _subscriptions;
    private bool _distancesExpanded;

    public AIManagementWindow(AIManager manager) : base(_windowID, false, new(100f, 100f))
    {
        WindowName = $"自动移动：关闭{_windowID}";
        _manager = manager;
        _subscriptions = new
        (
            _config.Modified.ExecuteAndSubscribe(() => IsOpen = _config.DrawUI)
        );
        RespectCloseHotkey = false;
    }

    protected override void Dispose(bool disposing)
    {
        _subscriptions.Dispose();
        base.Dispose(disposing);
    }

    public void SetVisible(bool vis)
    {
        if (_config.DrawUI != vis)
        {
            _config.DrawUI = vis;
            _config.Modified.Fire();
        }
    }

    public override void Draw()
    {
        if (M3.IsInitialized)
        {
            DrawThemed();
        }
    }

    public override void OnClose() => SetVisible(false);

    public void UpdateTitle() => WindowName = $"自动移动：{(_manager.Beh != null ? "开启" : "关闭")}{_windowID}";

    private void DrawThemed()
    {
        var full = _config.MovementMode == AIMovementMode.Full;
        var positionalsUsed = !full || _config.FollowTarget;
        var modified = false;

        AIControls.EnabledRow(_manager, false);
        modified |= AIControls.FollowRow(AIControls.Label(nameof(AIConfig.FollowSlot)), null, _config, _manager.WorldState);

        var mode = (int)_config.MovementMode;
        if (M3Widgets.RowSegmented($"{AIControls.Label(nameof(AIConfig.MovementMode))}###ai_mode", ref mode, _modeSegments) && mode != (int)_config.MovementMode)
        {
            _config.MovementMode = (AIMovementMode)mode;
            modified = true;
        }

        AIControls.PresetRow(_manager, null);

        M3Widgets.SectionLabel("快捷开关");
        var flow = new M3Flow();
        modified |= ToggleChip(ref flow, "##ai_pause", "暂停移动", FontAwesomeIcon.Pause, ref _config.ForbidMovement, nameof(AIConfig.ForbidMovement));
        modified |= ToggleChip(ref flow, "##ai_follow_target", "跟随目标", FontAwesomeIcon.Crosshairs, ref _config.FollowTarget, nameof(AIConfig.FollowTarget), full);
        modified |= ToggleChip(ref flow, "##ai_mounted", "骑乘时待机", FontAwesomeIcon.Horse, ref _config.ForbidAIMovementMounted, nameof(AIConfig.ForbidAIMovementMounted));
        modified |= ToggleChip(ref flow, "##ai_actions", "使用技能", FontAwesomeIcon.Bolt, ref _config.AllowActions, nameof(AIConfig.AllowActions));
        modified |= ToggleChip(ref flow, "##ai_manual_target", "手动选择目标", FontAwesomeIcon.MousePointer, ref _config.ManualTarget2, nameof(AIConfig.ManualTarget2));

        M3Widgets.SectionLabel("身位");
        var positional = (int)_config.DesiredPositional;
        if (M3Widgets.RowSegmented($"{AIControls.Label(nameof(AIConfig.DesiredPositional))}###ai_positional", ref positional, _positionalSegments, enabled: positionalsUsed) && positional != (int)_config.DesiredPositional)
        {
            _config.DesiredPositional = (Positional)positional;
            modified = true;
        }
        modified |= M3Widgets.RowSwitch($"{AIControls.Label(nameof(AIConfig.FollowRSRDesiredPositional))}###ai_rsr", ref _config.FollowRSRDesiredPositional, enabled: positionalsUsed);

        using (var card = M3ExpandableCard.Begin("ai_distances", "距离与延迟", ref _distancesExpanded, FontAwesomeIcon.RulerHorizontal))
        {
            if (card.Expanded)
            {
                modified |= Slider(nameof(AIConfig.MaxDistanceToSlot), ref _config.MaxDistanceToSlot, 30f, "%.1f 码", 0.1f, full);
                modified |= Slider(nameof(AIConfig.PreferredDistance), ref _config.PreferredDistance, 3f, "%.1f 码", 0.1f, true);
                var delay = (float)_config.MoveDelay;
                if (Slider(nameof(AIConfig.MoveDelay), ref delay, 2f, "%.2f 秒", 0.05f, true))
                {
                    _config.MoveDelay = delay;
                    modified = true;
                }
                modified |= M3Widgets.RowSwitch($"{AIControls.Label(nameof(AIConfig.UseObstacleMaps))}###ai_obstacles", ref _config.UseObstacleMaps);
#if DEBUG
                modified |= M3Widgets.RowSwitch($"{AIControls.Label(nameof(AIConfig.UseNavReborn))}###ai_navreborn", ref _config.UseNavReborn, enabled: _config.UseObstacleMaps);
                M3Tooltip.Hovered(AIControls.Tooltip(nameof(AIConfig.UseNavReborn)));
#endif
                modified |= AIControls.DistanceThresholdRows(_config, full && _config.FollowTarget);
            }
        }

        M3Text.Draw(NavigationText(), M3TextStyle.Faint);

        if (modified)
        {
            _config.Modified.Fire();
        }
    }

    private static bool ToggleChip(ref M3Flow flow, string id, string label, FontAwesomeIcon icon, ref bool value, string field, bool enabled = true)
    {
        flow.Next(M3Widgets.ChipWidth(label, icon));
        if (!M3Widgets.Chip(id, label, value, icon, AIControls.Tooltip(field), enabled: enabled))
        {
            return false;
        }

        value = !value;
        return true;
    }

    private static bool Slider(string field, ref float value, float max, string format, float step, bool enabled)
        => M3Widgets.RowDragFloat($"{AIControls.Label(field)}###ai_{field}", ref value, 0f, max, format, enabled: enabled, step: step);

    private string NavigationText()
    {
        if (_manager.Controller.NaviTargetPos is not { } destination)
        {
            return "未移动";
        }

        var player = _manager.WorldState.Party.Player();
        return player != null
            ? $"正在前往 {destination.X:f1}, {destination.Z:f1}（相距 {(destination - player.Position).Length():f1} 码）"
            : $"正在前往 {destination.X:f1}, {destination.Z:f1}";
    }
}
