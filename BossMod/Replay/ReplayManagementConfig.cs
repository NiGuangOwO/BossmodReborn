using Dalamud.Interface;

namespace BossMod;

[ConfigKey("replays")]
[ConfigDisplay(Name = "回放", Order = 0)]
public sealed class ReplayManagementConfig : ConfigNode
{
    [SectionStart("录制", icon: FontAwesomeIcon.Video)]
    [PropertyDisplay("显示回放管理界面")]
    public bool ShowUI = false;

    [PropertyDisplay("进入或录制没有模块的副本时显示聊天提醒")]
    public bool ImportantDutyAlert = true;

    [PropertyDisplay("自动录制副本、探索区战斗和野外遭遇战")]
    public bool AutoRecord2 = true;

    [PropertyDisplay("观看战斗回放时自动录制", depends: nameof(AutoRecord2))]
    public bool AutoARR = false;

    [PropertyDisplay("匿名化回放", tooltip: "若关闭此选项，回放中将包含你及录制期间所见其他玩家的个人身份信息（姓名和内容ID）")]
    public bool Anonymize = false;

    [PropertyDisplay("保留的最大回放数量", tooltip: "0 keeps every replay.")]
    [PropertySlider(0, 1000)]
    public int MaxReplays = 0;

    [PropertyDisplay("最多保留的通关片段数", tooltip: "设为 0 则保留所有通关片段。")]
    [PropertySlider(0, 1000)]
    public int MaxClears = 0;

    [PropertyDisplay("最多保留的出错录像数", tooltip: "设为 0 则保留所有出错录像。")]
    [PropertySlider(0, 1000)]
    public int MaxErrors = 0;

    [PropertyDisplay("录制日志格式")]
    public ReplayLogFormat WorldLogFormat = ReplayLogFormat.BinaryCompressed;

    [SectionStart("上传", icon: FontAwesomeIcon.CloudUploadAlt)]
    [PropertyDisplay("上传前将回放匿名化", tooltip: "上传的副本会替换玩家姓名和内容 ID。本地原始回放不会改变。")]
    public bool AnonymizeUploads = true;

    public string ReplayFolder = "";
    public float ViewerSplit = 0.45f;
    public int ViewerLanes = 831;
}
