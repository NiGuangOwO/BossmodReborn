namespace BossMod.Dawntrail.Chaotic.Ch01CloudOfDarkness;

[ConfigKey("encounter.ch01cloudofdarkness")]
[ConfigDisplay(Order = 0x020, Parent = typeof(DawntrailConfig))]
sealed class Ch01CloudOfDarknessConfig() : ConfigNode()
{
    public enum WTFDIGStrat
    {
        [PropertyDisplay("Raidplan (Aurelia/wfJ/o1Z)")]
        Raidplan,

        [PropertyDisplay("CODCAR")]
        CODCAR,

        [PropertyDisplay("HealerOut (治疗外侧)")]
        HealerOut,

        [PropertyDisplay("Idyll/game8")]
        Idyll
    }

    public enum WTFDIGAllianceLetter
    {
        [PropertyDisplay("自动（当前游戏内小队联盟）")]
        Auto,

        A,
        B,
        C
    }

    [PropertyDisplay("使用 WTFDIG 攻略站位 (wtfdig.info/71/chaotic)", tooltip: "为所选打法绘制你的站位并显示机制提示文本（Idyll 不包含 P1）。需要先在队伍职责中分配位置。")]
    public bool UseWTFDIG;

    [PropertyDisplay("WTFDIG 打法", depends: nameof(UseWTFDIG))]
    public WTFDIGStrat WTFDIGStrategy = WTFDIGStrat.Raidplan;

    [PropertyDisplay("WTFDIG 联盟小队", tooltip: "“自动”会使用游戏显示的所属联盟字母（A/B/C）。如果团队实际站位不同，或观看未记录联盟字母的旧回放，可手动指定。", depends: nameof(UseWTFDIG))]
    public WTFDIGAllianceLetter WTFDIGAlliance = WTFDIGAllianceLetter.Auto;

    [PropertyDisplay("在雷达上显示已占用的格子", tooltip: "AI 不踩到已占用格子所必需。")]
    public bool ShowOccupiedTiles = true;
}
