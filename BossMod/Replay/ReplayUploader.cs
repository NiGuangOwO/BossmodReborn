using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using Lumina.Excel.Sheets;
using RebornMaterial;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;

namespace BossMod;

public sealed class ReplayUploader : IDisposable
{
    public const string ServiceUrl = "https://bmr-replay-upload.bmr-replay-uploader.workers.dev";
    public const string UploadEndpoint = ServiceUrl + "/upload";
    private const string StatusEndpoint = ServiceUrl + "/status";
    private const string FormUrl = "https://forms.gle/azKuE9mfbz9qG8EBA";
    public const long MaxUploadBytes = 95L * 1024 * 1024;
    private const int RecentCount = 5;
    private const int InfoMaxEntries = 20000;
    private const int MaxNameLength = 150;

    private enum ConnectionState
    {
        Disconnected,
        Connecting,
        Connected,
        Unavailable
    }

    private enum UploadState
    {
        Ready,
        Queued,
        Validating,
        Uploading,
        Uploaded,
        Duplicate,
        Rejected,
        Failed
    }

    private sealed class Entry(FileInfo file)
    {
        public readonly string Path = file.FullName;
        public readonly long Length = file.Length;
        public readonly DateTime LastWriteUtc = file.LastWriteTimeUtc;
        public readonly DateTime FallbackTime = file.CreationTime;
        public ReplayIndex? Index;
        public float Progress;
        private readonly Lock _lock = new();
        private UploadState _state;
        private string _message = "";

        public bool Matches(FileInfo file) => Path == file.FullName && Length == file.Length && LastWriteUtc == file.LastWriteTimeUtc;

        public void Set(UploadState state, string message = "", float progress = 0f)
        {
            lock (_lock)
            {
                _state = state;
                _message = message;
                Volatile.Write(ref Progress, progress);
            }
        }

        public (UploadState State, string Message) Snapshot()
        {
            lock (_lock)
            {
                return (_state, _message);
            }
        }
    }

    private sealed class ProgressStream(Stream inner, Entry entry) : Stream
    {
        private readonly float _invLength = inner.Length > 0 ? 1f / inner.Length : 0f;

        public override bool CanRead => true;
        public override bool CanSeek => inner.CanSeek;
        public override bool CanWrite => false;
        public override long Length => inner.Length;
        public override long Position { get => inner.Position; set => inner.Position = value; }
        public override void Flush() { }
        public override long Seek(long offset, SeekOrigin origin) => inner.Seek(offset, origin);
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override int Read(byte[] buffer, int offset, int count) => Report(inner.Read(buffer, offset, count));
        public override int Read(Span<byte> buffer) => Report(inner.Read(buffer));
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) => Report(await inner.ReadAsync(buffer, cancellationToken).ConfigureAwait(false));
        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) => ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

        private int Report(int read)
        {
            Volatile.Write(ref entry.Progress, inner.Position * _invLength);
            return read;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                inner.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    private static readonly ReplayManagementConfig _config = Service.Config.Get<ReplayManagementConfig>();
    private readonly Func<DirectoryInfo> _logDir;
    private readonly Func<string?> _activeRecording;
    private readonly DirectoryInfo _tempDir;
    private readonly HttpClient _http;
    private readonly CancellationTokenSource _cancel = new();
    private readonly SemaphoreSlim _uploadThrottle = new(1);
    private readonly List<Entry> _entries = [];
    private volatile ConnectionState _connection;
    private string? _scanDirectory;
    private string? _scanTarget;
    private bool _scanAll;
    private bool _scanned;
    private bool _scannedAll;

    public ReplayUploader(Func<DirectoryInfo> logDir, Func<string?> activeRecording)
    {
        _logDir = logDir;
        _activeRecording = activeRecording;
        _tempDir = new(Path.Combine(Service.PluginInterface.ConfigDirectory.FullName, "upload-temp"));
        _http = new() { Timeout = TimeSpan.FromMinutes(15) };
        _http.DefaultRequestHeaders.UserAgent.Add(new("BossModReborn", typeof(ReplayUploader).Assembly.GetName().Version?.ToString() ?? "0"));
        try
        {
            if (_tempDir.Exists)
            {
                foreach (var f in _tempDir.EnumerateFiles("*.log"))
                {
                    f.Delete();
                }
            }
        }
        catch (Exception ex)
        {
            Service.Log($"[ReplayUploader] 清理临时文件失败：{ex.Message}");
        }
    }

    public void Dispose()
    {
        _cancel.Cancel();
        _http.Dispose();
        _uploadThrottle.Dispose();
        _scanCancel?.Dispose();
        _cancel.Dispose();
    }

    public void Draw()
    {
        ApplyDelete();
        Refresh();

        M3Text.Draw("提交绝境战、当前高难度副本、缺少模块或模块出错的录像，帮助开发者完善模块。只有点击“上传”后才会发送，每个回放都会在发送前检查。", M3TextStyle.Muted, wrap: true);
        if (_config.AnonymizeUploads)
        {
            M3Text.Draw("上传的副本会替换玩家姓名和内容 ID，并移除原始网络数据包和用户标记。本地原始回放不会改变。BossMod Reborn 模块开发者可以下载这些回放。", M3TextStyle.Muted, wrap: true);
        }
        else
        {
            M3Text.Draw("当前未启用匿名上传，回放中会包含玩家姓名。仅项目维护者可查看，其他模块开发者无法查看。", M3TextStyle.Warning, wrap: true);
        }

        if (_connection != ConnectionState.Connected)
        {
            DrawConnection();
            return;
        }

        var flow = new M3Flow();
        for (var i = 0; i < Sections.Length; ++i)
        {
            flow.Next(M3Widgets.ChipWidth(Sections[i]));
            if (M3Widgets.Chip($"##section{i}", Sections[i], _section == i))
            {
                _section = i;
                Rebuild();
            }
        }
        var needsAll = _section != 0;
        var scanning = _scan != null && (_scanAll || !needsAll);
        var scanned = needsAll ? _scannedAll : _scanned;
        if (scanning)
        {
            var stopping = _scanCancel is not { IsCancellationRequested: false };
            if (M3Widgets.Button("##scan", stopping ? "正在停止…" : "停止扫描", M3ButtonStyle.Tonal, FontAwesomeIcon.Stop, enabled: !stopping,
                tooltip: "停止扫描并保留已找到的录像。"))
            {
                StopScan();
            }
        }
        else if (M3Widgets.Button("##scan", scanned ? "重新扫描" : "扫描", M3ButtonStyle.Tonal, FontAwesomeIcon.Search,
            tooltip: needsAll ? "搜索整个日志文件夹。录像较多时可能需要一些时间。" : "查找最近的录像。"))
        {
            RequestScan(needsAll);
        }
        if (_indexing && (_scanAll || !needsAll))
            M3Text.Draw("正在为较早的录像建立索引…", M3TextStyle.Muted);
        if (!scanned && !scanning)
        {
            M3Text.Draw("点击“扫描”查找录像。", M3TextStyle.Muted);
            return;
        }
        if (_section == 0)
        {
            foreach (var entry in _recent)
                DrawEntry(entry);
        }
        else
        {
            foreach (var (id, group) in _groups)
            {
                var title = DutyName(id, group[0].Index!.Summary!.Zone);
                var collapsed = _collapsed.Contains(id);
                if (M3Widgets.Button($"##group{id}", $"{title} ({Math.Min(10, group.Count)})", M3ButtonStyle.Text, collapsed ? FontAwesomeIcon.ChevronRight : FontAwesomeIcon.ChevronDown))
                {
                    if (!_collapsed.Remove(id))
                        _collapsed.Add(id);
                }
                if (!collapsed)
                    for (var i = 0; i < Math.Min(10, group.Count); ++i)
                        DrawEntry(group[i]);
            }
        }
        if (_section == 0 ? _recent.Count == 0 : _groups.Count == 0)
            M3Text.Draw(_scan != null || _indexing ? "正在检查录像…" : "此分类下没有录像。", M3TextStyle.Muted);
    }

    private void DrawConnection()
    {
        var connection = _connection;
        var connecting = connection == ConnectionState.Connecting;
        if (connection == ConnectionState.Unavailable)
        {
            M3Text.Draw("上传服务器维护中，暂时无法上传", M3TextStyle.Warning, wrap: true);
            if (M3Widgets.Button("##form", "打开 Google 表单上传回放", M3ButtonStyle.Tonal, FontAwesomeIcon.ExternalLinkAlt, tooltip: FormUrl))
            {
                var error = RebornUI.HomePage.OpenLink(FormUrl);
                if (error.Length > 0)
                {
                    M3Snackbar.Show(error, severity: M3Severity.Error);
                }
            }
        }
        if (M3Widgets.Button("##connect", connecting ? "正在连接…" : "连接上传服务器", M3ButtonStyle.Tonal, FontAwesomeIcon.Plug, enabled: !connecting,
            tooltip: "检查 BossMod Reborn 能否连接到上传服务器。"))
        {
            _connection = ConnectionState.Connecting;
            var cancel = _cancel.Token;
            _ = Task.Run(async () => _connection = await TestConnection(cancel).ConfigureAwait(false) ? ConnectionState.Connected : ConnectionState.Unavailable, cancel);
        }
    }

    private async Task<bool> TestConnection(CancellationToken cancel)
    {
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel);
            timeout.CancelAfter(TimeSpan.FromSeconds(15));
            using var response = await _http.GetAsync(StatusEndpoint, timeout.Token).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                Service.Log($"[ReplayUploader] Connection check returned {(int)response.StatusCode}.");
                return false;
            }
            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(timeout.Token).ConfigureAwait(false));
            var available = doc.RootElement.ValueKind == JsonValueKind.Object && doc.RootElement.TryGetProperty("uploads", out var uploads) && uploads.ValueKind == JsonValueKind.True;
            if (!available)
            {
                Service.Log("[ReplayUploader] The server is not accepting uploads.");
            }
            return available;
        }
        catch (Exception ex)
        {
            if (!cancel.IsCancellationRequested)
            {
                Service.Log($"[ReplayUploader] Connection check failed: {ex.Message}");
            }
            return false;
        }
    }

    private void DrawEntry(Entry entry)
    {
        using var id = ImRaii.PushId(entry.Path);
        M3Widgets.Divider();
        var summary = entry.Index?.Summary;
        var loading = entry.Index == null;
        var start = summary == null ? entry.FallbackTime : new DateTime(summary.Start);
        M3Text.Draw(summary == null ? loading ? "正在读取回放…" : "无法读取回放" : DutyName(summary.Duty, summary.Zone), M3TextStyle.Label);
        M3Text.Draw($"{start:yyyy-MM-dd HH:mm} · {FormatSize(entry.Length)}", M3TextStyle.Muted);
        if (summary != null)
        {
            if (summary.Fate != 0 && Service.LuminaRow<Fate>(summary.Fate) is { } fate)
                M3Text.Draw(fate.Name.ToString(), M3TextStyle.Label);
            var kind = summary.Clip ? "通关片段" : summary.Clear > 0 ? "通关 · 完整录像" :
                summary.Wipes > 0 ? "开荒" : "完整录像";
            var duration = TimeSpan.FromTicks(summary.End - summary.Start);
            var pulls = summary.Pulls == 1 ? "战斗 1 次" : $"战斗 {summary.Pulls} 次";
            M3Text.Draw($"{kind} · {duration:hh\\:mm\\:ss} · {pulls}", M3TextStyle.Muted);
            if (entry.Index?.Damaged == true)
                M3Text.Draw("录像已损坏，只能发送可读取的部分。", M3TextStyle.Warning, wrap: true);
            if (summary.HasErrors)
            {
                M3Text.Draw($"{summary.Errors} 个模块错误 · {summary.Crashes} 次崩溃", M3TextStyle.Warning);
                if (summary.Faults.Length > 0)
                    M3Text.Draw($"{summary.Faults[0].Module} · {summary.Faults[0].Component}", M3TextStyle.Muted);
            }
        }
        if (entry.Index?.Uploaded == true)
        {
            M3Text.Draw("已上传。", M3TextStyle.Success);
            DrawDelete(entry);
            return;
        }
        var (state, message) = entry.Snapshot();
        switch (state)
        {
            case UploadState.Queued:
                M3Text.Draw("正在等待其他上传完成…", M3TextStyle.Muted);
                break;
            case UploadState.Validating:
                M3Text.Draw(message, M3TextStyle.Muted);
                M3Widgets.LinearProgress(new(ContentWidth(), 4f * M3.Scale), Math.Clamp(Volatile.Read(ref entry.Progress), 0f, 1f));
                break;
            case UploadState.Uploading:
                var progress = Math.Clamp(Volatile.Read(ref entry.Progress), 0f, 1f);
                M3Text.Draw($"上传中（{progress:P0}）", M3TextStyle.Muted);
                M3Widgets.LinearProgress(new(ContentWidth(), 4f * M3.Scale), progress);
                break;
            case UploadState.Uploaded:
                M3Text.Draw(message, M3TextStyle.Success, wrap: true);
                break;
            case UploadState.Duplicate:
                M3Text.Draw("此回放已上传。", M3TextStyle.Success);
                break;
            case UploadState.Rejected:
                M3Text.Draw(message, M3TextStyle.Error, wrap: true);
                break;
            case UploadState.Failed:
                M3Text.Draw(message, M3TextStyle.Warning, wrap: true);
                break;
        }

        if (state is UploadState.Ready or UploadState.Failed)
        {
            var reason = loading ? "正在读取回放…" : Blocked(summary);
            var canUpload = reason == null;
            if (M3Widgets.Button("##upload", state == UploadState.Failed ? "重试" : "上传", M3ButtonStyle.Tonal, FontAwesomeIcon.CloudUploadAlt, enabled: canUpload,
                tooltip: reason))
            {
                StartUpload(entry);
            }
        }
        else if (state is UploadState.Uploaded or UploadState.Duplicate)
        {
            DrawDelete(entry);
        }
    }

    private void DrawDelete(Entry entry)
    {
        if (_deleteErrors.TryGetValue(entry.Path, out var error))
            M3Text.Draw(error, M3TextStyle.Warning, wrap: true);
        if (M3Widgets.HoldButton("##delete", "删除本地副本", icon: FontAwesomeIcon.TrashAlt, enabled: !ReplayArchive.Busy(entry.Path),
            tooltip: "长按可从日志文件夹中删除此录像，已上传的副本会保留。"))
        {
            _pendingDelete = entry;
        }
    }

    private void ApplyDelete()
    {
        if (_pendingDelete is not { } entry)
            return;
        _pendingDelete = null;
        try
        {
            File.Delete(entry.Path);
            ReplayIndex.Forget(entry.Path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Service.Log($"[ReplayUploader] 删除 {entry.Path} 失败：{ex.Message}");
            _deleteErrors[entry.Path] = "无法删除录像，可能已在其他窗口中打开。";
            return;
        }
        _deleteErrors.Remove(entry.Path);
        _deleted.Add(entry.Path);
        _entries.Remove(entry);
        Rebuild();
    }

    private static float ContentWidth() => MathF.Max(1f, ImGui.GetContentRegionAvail().X - M3Card.RightInset);

    internal static string FormatSize(long bytes) => bytes >= 1024 * 1024 ? $"{bytes / (1024f * 1024f):f1} MB" : $"{Math.Max(1, bytes / 1024)} KB";

    private static readonly string[] Sections = ["最近", "绝境战", "高难度任务", "缺少模块", "错误"];
    private int _section;
    private readonly Dictionary<uint, List<Entry>> _groups = [];
    private readonly HashSet<uint> _collapsed = [];
    private readonly ConcurrentDictionary<Guid, byte> _clips = new();
    private readonly List<Entry> _recent = [];
    private Task<List<Entry>>? _scan;
    private CancellationTokenSource? _scanCancel;
    private bool _indexing;
    private Entry? _pendingDelete;
    private readonly HashSet<string> _deleted = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _deleteErrors = new(StringComparer.OrdinalIgnoreCase);

    private void RequestScan(bool all)
    {
        if (_scan != null)
        {
            _scanAll |= all;
            return;
        }
        var dir = _logDir();
        var active = _activeRecording();
        _scanAll = all;
        _scanTarget = dir.FullName;
        _scanCancel?.Dispose();
        _scanCancel = CancellationTokenSource.CreateLinkedTokenSource(_cancel.Token);
        var cancel = _scanCancel.Token;
        var previous = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
        foreach (var e in _entries)
            previous[e.Path] = e;
        _scan = Task.Run(() => Scan(dir, active, previous, cancel), cancel);
    }

    private void Refresh()
    {
        var dir = _logDir().FullName;
        if (_scanDirectory != dir)
        {
            _scanDirectory = dir;
            _entries.Clear();
            _scanned = _scannedAll = _indexing = false;
            Rebuild();
        }
        if (_scan is not { IsCompleted: true })
            return;
        var valid = _scanTarget == dir && _scan.IsCompletedSuccessfully;
        if (valid)
        {
            _entries.Clear();
            foreach (var e in _scan.Result)
                if (!_deleted.Contains(e.Path))
                    _entries.Add(e);
            Rebuild();
            _scanned = true;
            _scannedAll |= _scanAll;
        }
        _scan = null;
        _indexing = valid && _scanCancel is { IsCancellationRequested: false } && (_scanAll ? _entries.Exists(e => e.Index == null) : _recent.Exists(e => e.Index == null));
        if (_indexing)
        {
            var batch = new List<Entry>(_entries);
            var cancel = _scanCancel!.Token;
            _scan = Task.Run(() => IndexBatch(batch, cancel), cancel);
        }
        else
        {
            _scanCancel?.Dispose();
            _scanCancel = null;
        }
    }

    private void StopScan() => _scanCancel?.Cancel();

    private static List<Entry> Scan(DirectoryInfo dir, string? active, Dictionary<string, Entry> previous, CancellationToken cancel)
    {
        List<Entry> entries = [];
        foreach (var folder in new[] { dir, new(Path.Combine(dir.FullName, "Clears")), new(Path.Combine(dir.FullName, "Errors")) })
        {
            try
            {
                if (!folder.Exists)
                    continue;
                foreach (var file in folder.EnumerateFiles("*.log"))
                {
                    cancel.ThrowIfCancellationRequested();
                    if (ReplayIndex.Excluded(file.Name) || ReplayArchive.Busy(file.FullName) || string.Equals(file.FullName, active, StringComparison.OrdinalIgnoreCase))
                        continue;
                    if (previous.TryGetValue(file.FullName, out var old) && old.Matches(file))
                        entries.Add(old);
                    else
                        entries.Add(new(file) { Index = ReplayIndex.Load(file) });
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Service.Log($"无法列出回放：{ex.Message}");
            }
        }
        entries.Sort(static (a, b) => b.LastWriteUtc.CompareTo(a.LastWriteUtc));
        return entries;
    }

    private static List<Entry> IndexBatch(List<Entry> entries, CancellationToken cancel)
    {
        var budget = 3;
        for (var i = 0; i < entries.Count && budget > 0; ++i)
        {
            var e = entries[i];
            if (e.Index != null)
                continue;
            --budget;
            try
            {
                cancel.ThrowIfCancellationRequested();
                var file = new FileInfo(e.Path);
                var info = ReplayParserLog.ReadInfo(e.Path, InfoMaxEntries);
                ReplaySummary? summary = null;
                string? error = null;
                if (info != null)
                {
                    float progress = 0;
                    var replay = ReplayParserLog.Parse(e.Path, ref progress, cancel, out error);
                    if (replay.Ops.Count > 0)
                        summary = ReplaySummary.Analyze(replay, info);
                }
                cancel.ThrowIfCancellationRequested();
                file.Refresh();
                if (file.Exists && e.Matches(file))
                    entries[i] = new(file) { Index = ReplayIndex.Save(file, summary, false, error != null) };
                else
                    entries.RemoveAt(i--);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                Service.Log($"回放索引创建失败：{ex.Message}");
                entries.RemoveAt(i--);
            }
        }
        return entries;
    }

    private void Rebuild()
    {
        _recent.Clear();
        _groups.Clear();
        _clips.Clear();
        foreach (var e in _entries)
            if (e.Index?.Summary is { Clip: true } clip)
                _clips[clip.Session] = 1;
        foreach (var e in _entries)
        {
            var summary = e.Index?.Summary;
            if (summary is { Converted: true })
                continue;
            if (summary?.Clip != true && _recent.Count < RecentCount)
                _recent.Add(e);
            if (summary == null || _section == 0 || summary.Mixed)
                continue;
            var duty = ReplayDuty.Get(summary.Duty).ForFate(summary.Fate);
            if (!(_section switch { 1 => duty.Ultimate, 2 => duty.HighEnd, 3 => duty.Missing, 4 => summary.HasErrors, _ => false }))
                continue;
            if (Redundant(summary))
                continue;
            if (!_groups.TryGetValue(summary.Duty, out var list))
                _groups[summary.Duty] = list = [];
            list.Add(e);
        }
        foreach (var group in _groups.Values)
            group.Sort(static (a, b) =>
            {
                var order = Priority(b).CompareTo(Priority(a));
                return order != 0 ? order : b.LastWriteUtc.CompareTo(a.LastWriteUtc);
            });

        static int Priority(Entry entry) => entry.Index?.Summary is { } summary ? summary.Clip ? 3 : summary.Clear > 0 ? 2 : 1 : 0;
    }

    private bool Redundant(ReplaySummary s) => !s.Clip && !s.HasErrors && s.Pulls <= 1 && _clips.ContainsKey(s.Session);

    private string? Blocked(ReplaySummary? s)
    {
        if (s == null)
            return "无法将此文件作为回放读取。";
        if (s.Mixed || s.Converted)
            return "只能提交单个副本的原始录像。";
        if (!s.HasErrors && !ReplayDuty.Get(s.Duty).ForFate(s.Fate).Eligible)
            return "目前仅需要绝境战、当前高难度副本、模块不完整或模块出错的录像。";
        if (Redundant(s))
            return "请改用从此录像提取的通关片段。";
        return null;
    }

    internal static string DutyName(uint cfcId, uint zone)
    {
        if (cfcId != 0 && Service.LuminaRow<ContentFinderCondition>(cfcId) is { } cfc && !cfc.Name.IsEmpty)
        {
            return ModuleViewer.FixCase(cfc.Name);
        }
        if (zone != 0 && Service.LuminaRow<TerritoryType>(zone)?.PlaceName.ValueNullable is { } place && !place.Name.IsEmpty)
        {
            return ModuleViewer.FixCase(place.Name);
        }
        return zone != 0 ? $"区域 {zone}" : "未知地点";
    }

    private void StartUpload(Entry entry)
    {
        var anonymize = _config.AnonymizeUploads;
        entry.Set(UploadState.Queued);
        var cancel = _cancel.Token;
        _ = Task.Run(async () =>
        {
            try
            {
                await _uploadThrottle.WaitAsync(cancel).ConfigureAwait(false);
            }
            catch (Exception)
            {
                return;
            }

            try
            {
                await Upload(entry, anonymize, cancel).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                entry.Set(UploadState.Failed, "已取消上传。");
            }
            catch (Exception ex)
            {
                Service.Log($"[ReplayUploader] 上传 {entry.Path} 失败：{ex}");
                entry.Set(UploadState.Failed, "上传时发生意外错误，详情请查看 dalamud.log。");
            }
            finally
            {
                try
                {
                    _uploadThrottle.Release();
                }
                catch (ObjectDisposedException)
                {
                }
            }
        }, cancel);
    }

    private sealed record class PreparedUpload(string UploadPath, TimeSpan Duration, bool Anonymized, bool Damaged);

    private PreparedUpload? Prepare(Entry entry, bool anonymize, CancellationToken cancel)
    {
        entry.Set(UploadState.Validating, "正在检查回放…");
        var file = new FileInfo(entry.Path);
        if (!file.Exists || !entry.Matches(file) || ReplayArchive.Busy(entry.Path) || ReplayIndex.Excluded(file.Name) ||
            entry.Length < 64 || ReplayParserLog.ReadInfo(entry.Path, InfoMaxEntries) is not { } info)
        {
            entry.Set(UploadState.Rejected, "录像已丢失或更改，请刷新列表。");
            return null;
        }
        var replay = ReplayParserLog.Parse(entry.Path, ref entry.Progress, cancel, out var parseError);
        cancel.ThrowIfCancellationRequested();
        if (replay.Ops.Count == 0)
        {
            entry.Set(UploadState.Rejected, "此回放没有可读取的记录。");
            return null;
        }
        var summary = ReplaySummary.Analyze(replay, info);
        if (Blocked(summary) is { } reason)
        {
            entry.Set(UploadState.Rejected, reason);
            return null;
        }
        var duration = TimeSpan.FromTicks(summary.End - summary.Start);
        entry.Set(UploadState.Validating, anonymize ? "正在制作匿名副本…" : "正在准备回放…", 0.5f);
        try
        {
            return new(Reencode(replay, _tempDir, anonymize, summary), duration, anonymize, parseError != null);
        }
        catch (Exception ex)
        {
            Service.Log($"[ReplayUploader] 转换待上传的回放 {entry.Path} 失败：{ex}");
            entry.Set(UploadState.Rejected, "无法准备待上传的回放，详情请查看 dalamud.log。");
            return null;
        }
    }

    private async Task Upload(Entry entry, bool anonymize, CancellationToken cancel)
    {
        var prepared = Prepare(entry, anonymize, cancel);
        if (prepared == null)
        {
            return;
        }

        var uploadPath = prepared.UploadPath;
        var duration = prepared.Duration;
        var anonymized = prepared.Anonymized;
        try
        {
            var info = ReplayParserLog.ReadInfo(uploadPath, InfoMaxEntries);
            var uploadLength = new FileInfo(uploadPath).Length;
            if (info == null || ReadMagic(uploadPath) != ReplayLogFormatMagic.CompressedBinary)
            {
                entry.Set(UploadState.Rejected, "无法准备待上传的回放。");
                return;
            }
            if (uploadLength > MaxUploadBytes)
            {
                entry.Set(UploadState.Rejected, $"回放超过 {MaxUploadBytes / (1024 * 1024)} MB，无法上传。");
                return;
            }

            string hash;
            using (var hashStream = new FileStream(uploadPath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                hash = Convert.ToHexStringLower(await SHA256.HashDataAsync(hashStream, cancel).ConfigureAwait(false));
            }

            entry.Set(UploadState.Uploading);
            var file = new FileStream(uploadPath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, FileOptions.Asynchronous);
            using var content = new StreamContent(new ProgressStream(file, entry), 81920);
            content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
            content.Headers.ContentLength = uploadLength;
            using var request = new HttpRequestMessage(HttpMethod.Put, UploadEndpoint) { Content = content };
            request.Headers.Add("X-BMR-Sha256", hash);
            request.Headers.Add("X-BMR-Plugin-Version", typeof(ReplayUploader).Assembly.GetName().Version?.ToString() ?? "0");
            request.Headers.Add("X-BMR-Log-Version", info.Version.ToString(System.Globalization.CultureInfo.InvariantCulture));
            request.Headers.Add("X-BMR-Game-Version", info.GameVersion.Length > 0 ? info.GameVersion : "unknown");
            request.Headers.Add("X-BMR-CFC", info.CFCID.ToString(System.Globalization.CultureInfo.InvariantCulture));
            request.Headers.Add("X-BMR-Zone", info.Zone.ToString(System.Globalization.CultureInfo.InvariantCulture));
            request.Headers.Add("X-BMR-Start", info.Start.ToString("yyyy-MM-ddTHH:mm:ss", System.Globalization.CultureInfo.InvariantCulture));
            request.Headers.Add("X-BMR-Duration", ((int)duration.TotalSeconds).ToString(System.Globalization.CultureInfo.InvariantCulture));
            request.Headers.Add("X-BMR-Anonymized", anonymized ? "1" : "0");
            request.Headers.Add("X-BMR-Name", UploadName(entry.Path, anonymized, info));
            if (anonymized)
            {
                request.Headers.Add("X-BMR-Sanitized", "1");
            }
            request.Headers.Add("X-BMR-Damaged", prepared.Damaged ? "1" : "0");

            using var response = await _http.SendAsync(request, cancel).ConfigureAwait(false);
            var body = await response.Content.ReadAsStringAsync(cancel).ConfigureAwait(false);
            if (response.StatusCode is HttpStatusCode.Created or HttpStatusCode.OK && entry.Index is { } index)
            {
                var original = new FileInfo(entry.Path);
                if (original.Exists && entry.Matches(original))
                    ReplayIndex.Save(original, index.Summary, true, index.Damaged);
            }
            switch (response.StatusCode)
            {
                case HttpStatusCode.Created:
                    entry.Set(UploadState.Uploaded, !prepared.Damaged ? "上传成功，感谢你的帮助！"
                        : "已上传损坏日志中可读取的部分，感谢你的帮助！");
                    break;
                case HttpStatusCode.OK:
                    entry.Set(UploadState.Duplicate);
                    break;
                case HttpStatusCode.TooManyRequests:
                    entry.Set(UploadState.Failed, "当前上传请求过多，请稍等一分钟再试。");
                    break;
                case HttpStatusCode.RequestTimeout:
                    entry.Set(UploadState.Failed, "上传超时，请稍后重试。");
                    break;
                case >= HttpStatusCode.BadRequest and < HttpStatusCode.InternalServerError:
                    entry.Set(UploadState.Rejected, $"服务器拒绝了此回放：{ServerError(body) ?? response.ReasonPhrase ?? "原因未知"}。");
                    break;
                case HttpStatusCode.ServiceUnavailable when ServerError(body) == "maintenance":
                    entry.Set(UploadState.Failed, "上传服务器维护中，暂时无法上传");
                    _connection = ConnectionState.Unavailable;
                    break;
                default:
                    entry.Set(UploadState.Failed, $"上传服务器不可用（{(int)response.StatusCode}），请稍后重试。");
                    break;
            }
        }
        catch (HttpRequestException ex)
        {
            Service.Log($"[ReplayUploader] 上传 {entry.Path} 失败：{ex.Message}");
            entry.Set(UploadState.Failed, "无法连接上传服务器，请检查网络后重试。");
        }
        catch (TaskCanceledException) when (!cancel.IsCancellationRequested)
        {
            entry.Set(UploadState.Failed, "上传超时，请稍后重试。");
        }
        finally
        {
            try
            {
                File.Delete(uploadPath);
            }
            catch (Exception ex)
            {
                Service.Log($"[ReplayUploader] 删除 {uploadPath} 失败：{ex.Message}");
            }
        }
    }

    private static string UploadName(string path, bool anonymized, ReplayParserLog.LogInfo info)
    {
        var raw = Path.GetFileNameWithoutExtension(path);
        if (anonymized)
        {
            var match = System.Text.RegularExpressions.Regex.Match(raw,
                @"^(.*?_[A-Z]{2,4}[0-9]{1,3})(?:_[^_]+)*?((?:_(?:U|LS|MI|NE))*_[0-9]{4}(?:_[0-9]{2}){5})",
                System.Text.RegularExpressions.RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
            raw = match.Success ? match.Groups[1].Value + match.Groups[2].Value
                : string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{Utils.StringToIdentifier(DutyName(info.CFCID, info.Zone))}_{info.Start:yyyy_MM_dd_HH_mm_ss}");
        }
        var chars = new char[raw.Length];
        for (var i = 0; i < raw.Length; ++i)
        {
            var c = raw[i];
            chars[i] = char.IsAsciiLetterOrDigit(c) || c is '_' or '-' or ' ' or '.' ? c : '_';
        }
        var name = new string(chars).Trim(' ', '.');

        if (name.Length == 0)
        {
            name = "Replay";
        }
        return name.Length > MaxNameLength ? name[^MaxNameLength..] : name;
    }

    internal static FourCC ReadMagic(string path)
    {
        try
        {
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            Span<byte> header = stackalloc byte[4];
            return fs.Read(header) == header.Length ? new(header) : default;
        }
        catch (Exception)
        {
            return default;
        }
    }

    private static string Reencode(Replay replay, DirectoryInfo dir, bool anonymize, ReplaySummary summary)
    {
        dir.Create();
        var player = new ReplayPlayer(replay);
        player.WorldState.Frame.Timestamp = replay.Ops[0].Timestamp;
        using var recorder = new ReplayRecorder(player.WorldState, ReplayLogFormat.BinaryCompressed, false, dir, $"Upload_{Guid.NewGuid():N}", anonymize);
        if (anonymize)
        {
            using var source = File.OpenRead(replay.Path);
            recorder.SetUploadIds(BitConverter.ToUInt64(SHA256.HashData(SHA256.HashData(source))));
        }
        recorder.WriteSummary(summary);
        var flushed = false;
        foreach (var op in replay.Ops)
        {
            if (anonymize && op is NetworkState.OpServerIPC or NetworkState.OpIDScramble or NetworkState.OpLegacyIDScramble or WorldState.OpUserMarker)
            {
                continue;
            }
            player.WorldState.Execute(op);
            if (!flushed && op is WorldState.OpZoneChange)
            {
                recorder.Flush();
                flushed = true;
            }
        }
        return recorder.LogPath;
    }

    internal static string? ServerError(string body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            return doc.RootElement.TryGetProperty("error", out var error) && error.ValueKind == JsonValueKind.String ? error.GetString() : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
