using Dalamud.Plugin;
using Dalamud.Plugin.Ipc;
namespace BossMod;

public sealed class RotationSolverRebornModule : IDisposable
{
    private readonly IDalamudPluginInterface _pluginInterface;
    private readonly ICallGateSubscriber<SpecialCommandType, object> _changeOperationMode;
    private readonly ICallGateSubscriber<SpecialCommandType, float, object> _triggerSpecialStateWithDuration;
    private readonly ICallGateSubscriber<byte> _getDesiredPositional;
    private readonly ICallGateSubscriber<byte, object?> _desiredPositionalChanged;
    private readonly ICallGateSubscriber<bool> _autorotationActive;
    private readonly ICallGateSubscriber<bool> _aeAutorotationActive;
    private readonly ICallGateSubscriber<byte> _aeGetDesiredPositional;
    private readonly ICallGateSubscriber<byte, object?> _aeDesiredPositionalChanged;
    private readonly ICallGateSubscriber<float, object?> _aeTriggerNoCasting;
    private readonly ICallGateSubscriber<object?> _aeEndNoCasting;
    private readonly ICallGateSubscriber<float, object?> _aeTriggerFaceAway;
    private readonly ICallGateSubscriber<object?> _aeEndFaceAway;
    private const string rsr = "Rotation Solver Reborn";
    private const string aeAssist = "AEAssist4";
    private Positional _rsrDesiredPositional = Positional.Any;
    private Positional _aeDesiredPositional = Positional.Any;

    // current value of external rotation's desired positional, kept up to date via DesiredPositionalChanged events
    public Positional DesiredPositional => IsInstalled && _rsrDesiredPositional != Positional.Any
        ? _rsrDesiredPositional
        : IsAEAssistInstalled ? _aeDesiredPositional : Positional.Any;

    public event Action<Positional>? DesiredPositionalChanged;

    public RotationSolverRebornModule(IDalamudPluginInterface pluginInterface)
    {
        _pluginInterface = pluginInterface;
        _changeOperationMode = pluginInterface.GetIpcSubscriber<SpecialCommandType, object>("RotationSolverReborn.TriggerSpecialState");
        _triggerSpecialStateWithDuration = pluginInterface.GetIpcSubscriber<SpecialCommandType, float, object>("RotationSolverReborn.TriggerSpecialStateWithDuration");
        _getDesiredPositional = pluginInterface.GetIpcSubscriber<byte>("RotationSolverReborn.GetDesiredPositional");
        _desiredPositionalChanged = pluginInterface.GetIpcSubscriber<byte, object?>("RotationSolverReborn.ActionUpdater.DesiredPositionalChanged");
        _autorotationActive = pluginInterface.GetIpcSubscriber<bool>("RotationSolverReborn.AutorotationActive");
        _aeAutorotationActive = pluginInterface.GetIpcSubscriber<bool>("AEAssist4.AutorotationActive");
        _aeGetDesiredPositional = pluginInterface.GetIpcSubscriber<byte>("AEAssist4.GetDesiredPositional");
        _aeDesiredPositionalChanged = pluginInterface.GetIpcSubscriber<byte, object?>("AEAssist4.DesiredPositionalChanged");
        _aeTriggerNoCasting = pluginInterface.GetIpcSubscriber<float, object?>("AEAssist4.TriggerNoCasting");
        _aeEndNoCasting = pluginInterface.GetIpcSubscriber<object?>("AEAssist4.EndNoCasting");
        _aeTriggerFaceAway = pluginInterface.GetIpcSubscriber<float, object?>("AEAssist4.TriggerFaceAway");
        _aeEndFaceAway = pluginInterface.GetIpcSubscriber<object?>("AEAssist4.EndFaceAway");
        try
        {
            _desiredPositionalChanged.Subscribe(OnDesiredPositionalChanged);
        }
        catch
        {
            // RSR not installed/loaded yet - ignore, we'll still be able to poll GetDesiredPositional() later
        }
        try
        {
            _aeDesiredPositionalChanged.Subscribe(OnAEAssistDesiredPositionalChanged);
        }
        catch
        {
            // AEAssist4 not installed/loaded yet - ignore, we'll still be able to poll GetAEAssistDesiredPositional() later
        }
        _rsrDesiredPositional = GetDesiredPositional();
        _aeDesiredPositional = GetAEAssistDesiredPositional();
    }

    public void Dispose()
    {
        try
        {
            _desiredPositionalChanged.Unsubscribe(OnDesiredPositionalChanged);
        }
        catch
        {
            // ignore
        }
        try
        {
            _aeDesiredPositionalChanged.Unsubscribe(OnAEAssistDesiredPositionalChanged);
        }
        catch
        {
            // ignore
        }
    }

    private bool _isInstalled;
    private bool _isAEAssistInstalled;
    private long _nextInstalledCheckMs;
    private bool _isAutorotationActive;
    private long _nextAutorotationCheckMs;
    private bool _isAEAssistAutorotationActive;
    private long _nextAEAssistAutorotationCheckMs;

    private void RefreshInstalledPlugins()
    {
        var now = Environment.TickCount64;
        if (now < _nextInstalledCheckMs)
        {
            return;
        }

        _nextInstalledCheckMs = now + 1000;
        var foundRsr = false;
        var foundAe = false;
        var installedPlugins = _pluginInterface.InstalledPlugins;
        foreach (var x in installedPlugins)
        {
            if (!x.IsLoaded)
            {
                continue;
            }
            if (x.Name.Equals(rsr, StringComparison.OrdinalIgnoreCase) || x.InternalName.Equals(rsr, StringComparison.OrdinalIgnoreCase))
            {
                foundRsr = true;
            }
            else if (x.Name.Equals(aeAssist, StringComparison.OrdinalIgnoreCase) || x.InternalName.Equals(aeAssist, StringComparison.OrdinalIgnoreCase))
            {
                foundAe = true;
            }
        }
        _isInstalled = foundRsr;
        _isAEAssistInstalled = foundAe;
    }

    public bool IsInstalled
    {
        get
        {
            RefreshInstalledPlugins();
            return _isInstalled;
        }
    }

    public bool IsAEAssistInstalled
    {
        get
        {
            RefreshInstalledPlugins();
            return _isAEAssistInstalled;
        }
    }

    public bool IsAnyExternalRotationInstalled => IsInstalled || IsAEAssistInstalled;

    public void PauseRSR() => _changeOperationMode.InvokeAction(SpecialCommandType.NoCasting);

    public void UnPauseRSR() => _changeOperationMode.InvokeAction(SpecialCommandType.EndSpecial);

    public void TriggerSpecialStateWithDuration(SpecialCommandType specialCommand, float duration) => _triggerSpecialStateWithDuration.InvokeAction(specialCommand, duration);

    public void TriggerAEAssistNoCasting(float duration)
    {
        try
        {
            _aeTriggerNoCasting.InvokeAction(duration);
        }
        catch
        {
            // ignore if AEAssist4 IPC is unavailable
        }
    }

    public void EndAEAssistNoCasting()
    {
        try
        {
            _aeEndNoCasting.InvokeAction();
        }
        catch
        {
            // ignore if AEAssist4 IPC is unavailable
        }
    }

    public void TriggerAEAssistFaceAway(float duration)
    {
        try
        {
            _aeTriggerFaceAway.InvokeAction(duration);
        }
        catch
        {
            // ignore if AEAssist4 IPC is unavailable
        }
    }

    public void EndAEAssistFaceAway()
    {
        try
        {
            _aeEndFaceAway.InvokeAction();
        }
        catch
        {
            // ignore if AEAssist4 IPC is unavailable
        }
    }

    public bool IsAutorotationActive
    {
        get
        {
            if (!IsInstalled)
            {
                _isAutorotationActive = false;
                _nextAutorotationCheckMs = 0;
                return false;
            }

            var now = Environment.TickCount64;
            if (now >= _nextAutorotationCheckMs)
            {
                _nextAutorotationCheckMs = now + 100;
                try
                {
                    _isAutorotationActive = _autorotationActive.HasFunction && _autorotationActive.InvokeFunc();
                }
                catch
                {
                    _isAutorotationActive = false;
                }
            }
            return _isAutorotationActive;
        }
    }

    public bool IsAEAssistAutorotationActive
    {
        get
        {
            if (!IsAEAssistInstalled)
            {
                _isAEAssistAutorotationActive = false;
                _nextAEAssistAutorotationCheckMs = 0;
                return false;
            }

            var now = Environment.TickCount64;
            if (now >= _nextAEAssistAutorotationCheckMs)
            {
                _nextAEAssistAutorotationCheckMs = now + 100;
                try
                {
                    _isAEAssistAutorotationActive = _aeAutorotationActive.HasFunction && _aeAutorotationActive.InvokeFunc();
                }
                catch
                {
                    _isAEAssistAutorotationActive = false;
                }
            }
            return _isAEAssistAutorotationActive;
        }
    }

    // polls RSR's current desired positional (0=None, 1=Rear, 2=Flank, 3=Front); returns Any if RSR is not installed/loaded
    public Positional GetDesiredPositional()
    {
        try
        {
            return MapPositional(_getDesiredPositional.InvokeFunc());
        }
        catch
        {
            return Positional.Any;
        }
    }

    // polls AEAssist4's current desired positional (0=None, 1=Rear, 2=Flank, 3=Front); returns Any if AEAssist4 is not installed/loaded
    public Positional GetAEAssistDesiredPositional()
    {
        try
        {
            return MapPositional(_aeGetDesiredPositional.InvokeFunc());
        }
        catch
        {
            return Positional.Any;
        }
    }

    private void OnDesiredPositionalChanged(byte value)
    {
        _rsrDesiredPositional = MapPositional(value);
        DesiredPositionalChanged?.Invoke(DesiredPositional);
    }

    private void OnAEAssistDesiredPositionalChanged(byte value)
    {
        _aeDesiredPositional = MapPositional(value);
        DesiredPositionalChanged?.Invoke(DesiredPositional);
    }

    //I cant be fucked to rework this on RSRs side, so we just map the values here
    private static Positional MapPositional(byte value) => value switch
    {
        1 => Positional.Rear,
        2 => Positional.Flank,
        3 => Positional.Front,
        _ => Positional.Any,
    };

    public enum SpecialCommandType : byte
    {
        EndSpecial,
        HealArea,
        HealSingle,
        DefenseArea,
        DefenseSingle,
        DispelStancePositional,
        RaiseShirk,
        MoveForward,
        MoveBack,
        AntiKnockback,
        Burst,
        Speed,
        LimitBreak,
        NoCasting,
    }
}
