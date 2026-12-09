namespace BossMod.Autorotation;

public sealed class ClassBLUUtility(RotationModuleManager manager, Actor player) : RoleCasterUtility(manager, player)
{
    public enum Track { Bristle = SharedTrack.Count, WhiteWind, IceSpikes, OffGuard, Transfusion, Diamondback, MightyGuard, ToadOil, MoonFlute, PeculiarLight, VeilOfTheWhorl, EerieSoundwave, PomCure, Gobskin, Avail, FrogLegs, Whistle, Cactguard, AngelWhisper, Exuviation, ColdFog, Stotram, AngelsSnack, ChelonianGate, BasicInstinct, DragonForce, Schiltron, Rehydration, ForceField }
    public static readonly ActionID IDLimitBreak3 = ActionID.MakeSpell(BLU.AID.None);

    public static RotationModuleDefinition Definition()
    {
        var res = new RotationModuleDefinition("辅助技能：BLU", "为冷却规划提供辅助技能。青魔法师技能较多，可在“列可见性”中选择要显示的技能。", "冷却规划辅助", "Akechi", RotationModuleQuality.Basic, BitMask.Build((int)Class.BLU), 80);
        DefineShared(res, IDLimitBreak3);

        DefineSimpleConfig(res, Track.Bristle, "Bristle", "怒发冲冠", 100, BLU.AID.Bristle, 30);
        DefineSimpleConfig(res, Track.WhiteWind, "White Wind", "白风", 100, BLU.AID.WhiteWind);
        DefineSimpleConfig(res, Track.IceSpikes, "Ice Spikes", "冰棘屏障", 50, BLU.AID.IceSpikes, 15);
        DefineSimpleConfig(res, Track.OffGuard, "Off Guard", "破防", 25, BLU.AID.OffGuard, 15);
        DefineSimpleConfig(res, Track.Transfusion, "Transfusion", "融合", 10, BLU.AID.Transfusion);
        DefineSimpleConfig(res, Track.Diamondback, "Diamondback", "超硬化", 100, BLU.AID.Diamondback, 10);
        DefineSimpleConfig(res, Track.MightyGuard, "Mighty Guard", "强力守护", 10, BLU.AID.MightyGuard);
        DefineSimpleConfig(res, Track.ToadOil, "Toad Oil", "油性分泌物", 10, BLU.AID.ToadOil, 180);
        DefineSimpleConfig(res, Track.MoonFlute, "Moon Flute", "月之笛", 100, BLU.AID.MoonFlute, 15);
        DefineSimpleConfig(res, Track.PeculiarLight, "Peculiar Light", "惊奇光", 25, BLU.AID.PeculiarLight, 15);
        DefineSimpleConfig(res, Track.VeilOfTheWhorl, "Veil Of The Whorl", "水神的面纱", 100, BLU.AID.VeilOfTheWhorl, 30);
        DefineSimpleConfig(res, Track.EerieSoundwave, "Eerie Soundwave", "怪音波", 100, BLU.AID.EerieSoundwave);
        DefineSimpleConfig(res, Track.PomCure, "Pom Cure", "绒绒治疗", 100, BLU.AID.PomCure);
        DefineSimpleConfig(res, Track.Gobskin, "Gobskin", "哥布防御", 100, BLU.AID.Gobskin, 30);
        DefineSimpleConfig(res, Track.Avail, "Avail", "防御指示", 100, BLU.AID.Avail, 12);
        DefineSimpleConfig(res, Track.FrogLegs, "Frog Legs", "蛙腿", 10, BLU.AID.FrogLegs);
        DefineSimpleConfig(res, Track.Whistle, "Whistle", "口笛", 100, BLU.AID.Whistle, 30);
        DefineSimpleConfig(res, Track.Cactguard, "Cactguard", "仙人盾", 100, BLU.AID.Cactguard, 6);
        DefineSimpleConfig(res, Track.AngelWhisper, "Angel Whisper", "天使低语", 100, BLU.AID.AngelWhisper);
        DefineSimpleConfig(res, Track.Exuviation, "Exuviation", "蜕皮", 100, BLU.AID.Exuviation);
        DefineSimpleConfig(res, Track.ColdFog, "Cold Fog", "彻骨雾寒", 50, BLU.AID.ColdFog, 5);
        DefineSimpleConfig(res, Track.Stotram, "Stotram (Heal)", "赞歌", 100, BLU.AID.StotramHeal);
        DefineSimpleConfig(res, Track.AngelsSnack, "Angels Snack", "天使的点心", 100, BLU.AID.AngelsSnack, 15);
        DefineSimpleConfig(res, Track.ChelonianGate, "Chelonian Gate", "玄结界", 100, BLU.AID.ChelonianGate, 10);
        DefineSimpleConfig(res, Track.BasicInstinct, "Basic Instinct", "斗争本能", 10, BLU.AID.BasicInstinct);
        DefineSimpleConfig(res, Track.DragonForce, "Dragon Force", "龙之力", 100, BLU.AID.DragonForce, 15);
        DefineSimpleConfig(res, Track.Schiltron, "Schiltron", "刺阵", 100, BLU.AID.Schiltron, 15);
        DefineSimpleConfig(res, Track.Rehydration, "Rehydration", "补水", 100, BLU.AID.Rehydration);
        DefineSimpleConfig(res, Track.ForceField, "Force Field", "力场", 100, BLU.AID.ForceField, 10);

        return res;
    }

    public override void Execute(StrategyValues strategy, Actor? primaryTarget, float estimatedAnimLockDelay, bool isMoving)
    {
        ExecuteShared(strategy, IDLimitBreak3, primaryTarget);
        ExecuteSimple(strategy.Option(Track.Bristle), BLU.AID.Bristle, Player, 1); // TODO[cast-time]: adjustment (swiftcast etc)
        ExecuteSimple(strategy.Option(Track.WhiteWind), BLU.AID.WhiteWind, Player, 2); // TODO[cast-time]: adjustment (swiftcast etc)
        ExecuteSimple(strategy.Option(Track.IceSpikes), BLU.AID.IceSpikes, Player, 2); // TODO[cast-time]: adjustment (swiftcast etc)
        ExecuteSimple(strategy.Option(Track.OffGuard), BLU.AID.OffGuard, primaryTarget, 1); // TODO[cast-time]: adjustment (swiftcast etc)
        ExecuteSimple(strategy.Option(Track.Transfusion), BLU.AID.Transfusion, primaryTarget, 2); // TODO[cast-time]: adjustment (swiftcast etc)
        ExecuteSimple(strategy.Option(Track.Diamondback), BLU.AID.Diamondback, Player, 2); // TODO[cast-time]: adjustment (swiftcast etc)
        ExecuteSimple(strategy.Option(Track.MightyGuard), BLU.AID.MightyGuard, Player, 2); // TODO[cast-time]: adjustment (swiftcast etc)
        ExecuteSimple(strategy.Option(Track.ToadOil), BLU.AID.ToadOil, Player, 2); // TODO[cast-time]: adjustment (swiftcast etc)
        ExecuteSimple(strategy.Option(Track.MoonFlute), BLU.AID.MoonFlute, Player, 2); // TODO[cast-time]: adjustment (swiftcast etc)
        ExecuteSimple(strategy.Option(Track.PeculiarLight), BLU.AID.PeculiarLight, primaryTarget, 1); // TODO[cast-time]: adjustment (swiftcast etc)
        ExecuteSimple(strategy.Option(Track.VeilOfTheWhorl), BLU.AID.VeilOfTheWhorl, Player);
        ExecuteSimple(strategy.Option(Track.EerieSoundwave), BLU.AID.EerieSoundwave, Player, 2); // TODO[cast-time]: adjustment (swiftcast etc)
        ExecuteSimple(strategy.Option(Track.PomCure), BLU.AID.PomCure, primaryTarget, 1.5f); // TODO[cast-time]: adjustment (swiftcast etc)
        ExecuteSimple(strategy.Option(Track.Gobskin), BLU.AID.Gobskin, primaryTarget, 2); // TODO[cast-time]: adjustment (swiftcast etc)
        ExecuteSimple(strategy.Option(Track.Avail), BLU.AID.Avail, primaryTarget, 1); // TODO[cast-time]: adjustment (swiftcast etc)
        ExecuteSimple(strategy.Option(Track.FrogLegs), BLU.AID.FrogLegs, primaryTarget, 1); // TODO[cast-time]: adjustment (swiftcast etc)
        ExecuteSimple(strategy.Option(Track.Whistle), BLU.AID.Whistle, Player, 1); // TODO[cast-time]: adjustment (swiftcast etc)
        ExecuteSimple(strategy.Option(Track.Cactguard), BLU.AID.Cactguard, primaryTarget, 1); // TODO[cast-time]: adjustment (swiftcast etc)
        ExecuteSimple(strategy.Option(Track.AngelWhisper), BLU.AID.AngelWhisper, primaryTarget, 10); // TODO[cast-time]: adjustment (swiftcast etc)
        ExecuteSimple(strategy.Option(Track.Exuviation), BLU.AID.Exuviation, Player, 2); // TODO[cast-time]: adjustment (swiftcast etc)
        ExecuteSimple(strategy.Option(Track.ColdFog), BLU.AID.ColdFog, Player, 2); // TODO[cast-time]: adjustment (swiftcast etc)
        ExecuteSimple(strategy.Option(Track.Stotram), BLU.AID.StotramHeal, Player, 2); // TODO[cast-time]: adjustment (swiftcast etc)
        ExecuteSimple(strategy.Option(Track.AngelsSnack), BLU.AID.AngelsSnack, Player, 2); // TODO[cast-time]: adjustment (swiftcast etc)
        ExecuteSimple(strategy.Option(Track.ChelonianGate), BLU.AID.ChelonianGate, Player, 2); // TODO[cast-time]: adjustment (swiftcast etc)
        ExecuteSimple(strategy.Option(Track.BasicInstinct), BLU.AID.BasicInstinct, Player, 2); // TODO[cast-time]: adjustment (swiftcast etc)
        ExecuteSimple(strategy.Option(Track.DragonForce), BLU.AID.DragonForce, Player, 2); // TODO[cast-time]: adjustment (swiftcast etc)
        ExecuteSimple(strategy.Option(Track.Schiltron), BLU.AID.Schiltron, Player, 2); // TODO[cast-time]: adjustment (swiftcast etc)
        ExecuteSimple(strategy.Option(Track.Rehydration), BLU.AID.Rehydration, Player, 5); // TODO[cast-time]: adjustment (swiftcast etc)
        ExecuteSimple(strategy.Option(Track.ForceField), BLU.AID.ForceField, Player, 2); // TODO[cast-time]: adjustment (swiftcast etc)
    }
}
