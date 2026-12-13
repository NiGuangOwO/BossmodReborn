using Dalamud.Interface;

namespace BossMod;

[ConfigDisplay(Name = "回放", Order = 0)]
public sealed class ReplayManagementConfig : ConfigNode
{
    [SectionStart("录制", icon: FontAwesomeIcon.Video)]
    [PropertyDisplay("显示回放管理界面")]
    public bool ShowUI = false;

    [PropertyDisplay("进入或录制没有模块的副本时显示聊天提醒")]
    public bool ImportantDutyAlert = true;

    [PropertyDisplay("副本开始/结束或野外模块启停时自动录制回放")]
    public bool AutoRecord2 = true;

    [PropertyDisplay("观看战斗回放时自动录制", depends: nameof(AutoRecord2))]
    public bool AutoARR = false;

    [PropertyDisplay("匿名化回放", tooltip: "若关闭此选项，回放中将包含你及录制期间所见其他玩家的个人身份信息（姓名和内容ID）")]
    public bool Anonymize = false;

    [PropertyDisplay("保留的最大回放数量", tooltip: "0 keeps every replay.")]
    [PropertySlider(0, 1000)]
    public int MaxReplays = 0;

    [PropertyDisplay("录制日志格式")]
    public ReplayLogFormat WorldLogFormat = ReplayLogFormat.BinaryCompressed;

    [SectionStart("数据包", icon: FontAwesomeIcon.NetworkWired)]
    [PropertyDisplay("在回放中记录并存储服务器数据包")]
    public bool RecordServerPackets = false;

    [PropertyDisplay("录制时过滤高频服务器数据包（移动、体力／魔力、背包）", depends: nameof(RecordServerPackets))]
    public bool FilterNoisyServerPackets = false;

    [PropertyDisplay("将服务器数据包导出到 dalamud.log")]
    public bool DumpServerPackets = false;

    [PropertyDisplay("导出到 dalamud.log 时忽略其他玩家的数据包", depends: nameof(DumpServerPackets))]
    public bool DumpServerPacketsPlayerOnly = false;

    [PropertyDisplay("将客户端数据包导出到 dalamud.log")]
    public bool DumpClientPackets = false;
    public string ReplayFolder = "";
    public float ViewerSplit = 0.45f;
    public int ViewerLanes = 831;
}
