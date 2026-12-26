namespace BossMod.Dawntrail.Savage.M12SLindwurm;

[ConfigKey("encounter.m12slindwurm")]
[ConfigDisplay(Order = 0x170, Parent = typeof(DawntrailConfig))]
public sealed class M12SLindwurmConfig : ConfigNode
{
    public enum WTFDIGMortal
    {
        [PropertyDisplay("职能分组（T奶站紫球侧）")]
        Roles,
        [PropertyDisplay("Toxic Friends（排队优先级）")]
        Toxic
    }

    [PropertyDisplay("使用 WTFDIG 攻略站位（wtfdig.info/74/m12s）", tooltip: "为你绘制所选攻略的站位并显示文字提示。需要先分配小队职能。")]
    public bool UseWTFDIG;

    [PropertyDisplay("WTFDIG 致命灾变", depends: nameof(UseWTFDIG))]
    public WTFDIGMortal WTFDIGMortalSlayer = WTFDIGMortal.Roles;
}
