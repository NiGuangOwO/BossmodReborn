using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Plugin;

namespace BossMod;

sealed class IntegrityNotice : UIWindow
{
    private static readonly string[] _knownModifiers = ["BMRVariantLoader"];

    private readonly IDalamudPluginInterface _dalamud;
    private readonly Integrity.Violation _violation;
    private readonly string _name;
    private readonly string? _internalName;

    public IntegrityNotice(IDalamudPluginInterface dalamud, Integrity.Violation violation)
        : base($"{Loc.T("另一个插件正在修改 BossMod Reborn")}###bmr-integrity", true, new(480f, 160f), ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoCollapse)
    {
        _dalamud = dalamud;
        _violation = violation;
        (_name, _internalName) = Modifier(dalamud, violation);
    }

    public string Message => Loc.F("{0} 正在运行期间修改 BossMod Reborn。BossMod Reborn 已尽可能还原相关改动，但在禁用该插件前，机制提示、目标选择与自动移动仍可能出错。", _name);

    public override bool DrawConditions() => !Service.Condition[ConditionFlag.InCombat];

    public override void Draw()
    {
        if (_internalName != null && !IsLoaded(_internalName))
        {
            IsOpen = false;
            return;
        }

        ImGui.PushTextWrapPos(460f * ImGuiHelpers.GlobalScale);
        ImGui.TextUnformatted(Message);
        ImGui.Spacing();
        ImGui.TextDisabled(_violation.Detail);
        ImGui.PopTextWrapPos();
        ImGui.Spacing();

        if (_internalName != null)
        {
            if (ImGui.Button(Loc.F("禁用 {0}", _name)))
            {
                Service.CommandManager.ProcessCommand($"/xldisableplugin {_internalName}");
            }
        }
        else if (ImGui.Button(Loc.T("打开插件安装器")))
        {
            _dalamud.OpenPluginInstallerTo(PluginInstallerOpenKind.InstalledPlugins);
        }
    }

    private static (string Name, string? InternalName) Modifier(IDalamudPluginInterface dalamud, Integrity.Violation violation)
    {
        foreach (var plugin in dalamud.InstalledPlugins)
        {
            if (plugin.IsLoaded && plugin.InternalName == violation.Source)
            {
                return (plugin.Name, plugin.InternalName);
            }
        }

        foreach (var plugin in dalamud.InstalledPlugins)
        {
            if (plugin.IsLoaded && Array.IndexOf(_knownModifiers, plugin.InternalName) >= 0)
            {
                return (plugin.Name, plugin.InternalName);
            }
        }
        return (Loc.T("其他插件"), null);
    }

    private bool IsLoaded(string internalName)
    {
        foreach (var plugin in _dalamud.InstalledPlugins)
        {
            if (plugin.InternalName == internalName)
            {
                return plugin.IsLoaded;
            }
        }
        return false;
    }
}
