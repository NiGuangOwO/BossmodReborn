namespace BossMod.Dawntrail.Extreme.Ex3QueenEternal;

[ConfigKey("encounter.ex3queeneternal")]
[ConfigDisplay(Order = 0x010, Parent = typeof(DawntrailConfig))]
sealed class Ex3QueenEternalConfig() : ConfigNode()
{
    public enum WTFDIGCoronation
    {
        [PropertyDisplay("逆时针（左）")]
        CCW,
        [PropertyDisplay("顺时针（右）")]
        CW
    }

    [PropertyDisplay("使用 WTFDIG 攻略站位（Hector，wtfdig.info/71/ex3）", tooltip: "为你绘制对应职能的站位并显示文字提示。需要先分配小队职能。")]
    public bool UseWTFDIG;

    [PropertyDisplay("WTFDIG 终端发射", depends: nameof(UseWTFDIG))]
    public WTFDIGCoronation WTFDIGCoronationStrategy = WTFDIGCoronation.CCW;

    [PropertyDisplay("WTFDIG 激进切换：在所有平台上均安全的固定站位", depends: nameof(UseWTFDIG))]
    public bool WTFDIGRadicalShift = true;

    [PropertyDisplay("Absolute Authority: ignore flares, stack together")]
    public bool AbsoluteAuthorityIgnoreFlares = true;

    [PropertyDisplay("Fixed bridge spots for West/East tethers", tooltip: "West/East stretch tethers without crossing is typically used on EU/NA partyfinder, the other option is usually used by JP")]
    [PropertyCombo("No crossing", "Cross (JP)")]
    public bool SideTethersCrossStrategy = false;
}
