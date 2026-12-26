namespace BossMod.Dawntrail.Savage.M11STheTyrant;

sealed class M11STheTyrantStates : StateMachineBuilder
{
    public M11STheTyrantStates(BossModule module) : base(module)
    {
        DeathPhase(default, SinglePhase)
            .ActivateOnEnter<ArenaChanges>()
            .ActivateOnEnter<WTFDIGPositions>();
    }

    private void SinglePhase(uint id)
    {
        TrophyWeapons(id, 5.2f);
        DanceOfDomination(id + 0x10000u, 10.5f);
        UltimateTrophyWeapons(id + 0x20000u, 10.3f);
        Meteorain(id + 0x30000u, 7.2f);
        Flatliner(id + 0x40000u, 9.2f);
        EclipticStampede(id + 0x50000u, 6.3f);
        HeartbreakKick(id + 0x60000u, 8.7f, 5);
        HeartbreakKick(id + 0x61000u, 5f, 6);
        HeartbreakKick(id + 0x62000u, 5f, 7);
        Cast(id + 0x70000u, AID.EnrageCast, 5f, 8f, "狂暴");
        SimpleState(id + 0xFF0000u, 10000f, "???");
    }

    private void CrownOfArcadia(uint id, float delay, float castTime = 5f, string name = "全屏AOE")
    {
        Cast(id, AID.CrownOfArcadia, delay, castTime, name)
            .ActivateOnEnter<CrownOfArcadia>()
            .DeactivateOnExit<CrownOfArcadia>()
            .SetHint(StateMachine.StateHint.Raidwide);
    }

    private void RawSteelTrophy(uint id, float delay)
    {
        CastMulti(id, [AID.RawSteelTrophyAxe, AID.RawSteelTrophyScythe], delay, 2f)
            .ActivateOnEnter<RawSteelTrophyAxe>()
            .ActivateOnEnter<RawSteelTrophyScythe>()
            .ActivateOnEnter<RawSteelTrophyScytheStack>()
            .ActivateOnEnter<RawSteelTrophyCounter>();

        ComponentCondition<RawSteelTrophyCounter>(id + 0x02u, 7.5f, static comp => comp.NumCasts > 0, "死刑 + 分摊/分散")
            .DeactivateOnExit<RawSteelTrophyAxe>()
            .DeactivateOnExit<RawSteelTrophyScythe>()
            .DeactivateOnExit<RawSteelTrophyScytheStack>()
            .DeactivateOnExit<RawSteelTrophyCounter>()
            .SetHint(StateMachine.StateHint.Tankbuster | StateMachine.StateHint.Raidwide);
    }

    private State Weapons(uint id, float delay, int count)
    {
        ComponentCondition<AssaultWeapons>(id, delay, static comp => comp.NumCasts > 0, "武器 1");
        for (var i = 1; i < count - 1; ++i)
        {
            var casts = i;
            ComponentCondition<AssaultWeapons>(id + (uint)i, 5.2f, comp => comp.NumCasts > casts, $"武器 {i + 1}");
        }
        return ComponentCondition<AssaultWeapons>(id + (uint)count - 1u, 5.2f, comp => comp.NumCasts >= count, $"武器 {count}")
            .DeactivateOnExit<AssaultWeaponSafeSpots>()
            .DeactivateOnExit<AssaultWeaponAOE>()
            .DeactivateOnExit<AssaultAxeStack>()
            .DeactivateOnExit<AssaultSwordStacks>()
            .DeactivateOnExit<AssaultScytheCones>()
            .DeactivateOnExit<AssaultWeapons>();
    }

    private static void ActivateWeapons(State state)
    {
        state.ActivateOnEnter<AssaultWeapons>()
            .ActivateOnEnter<AssaultWeaponAOE>()
            .ActivateOnEnter<AssaultAxeStack>()
            .ActivateOnEnter<AssaultSwordStacks>()
            .ActivateOnEnter<AssaultScytheCones>()
            .ActivateOnEnter<AssaultWeaponSafeSpots>();
    }

    private void TrophyWeapons(uint id, float delay)
    {
        CrownOfArcadia(id, delay);
        RawSteelTrophy(id + 0x10u, 5.2f);

        ActivateWeapons(Cast(id + 0x100u, AID.TrophyWeapons, 10.5f, 3f));
        Cast(id + 0x110u, AID.AssaultEvolved, 3.4f, 6f);
        Weapons(id + 0x120u, 2.2f, 3);

        var second = Cast(id + 0x200u, AID.TrophyWeapons, 9.2f, 3f);
        ActivateWeapons(second);
        second.ExecOnEnter<AssaultWeapons>(static comp => comp.EnableHints = false);

        Cast(id + 0x210u, AID.VoidStardust, 3.1f, 4f)
            .ActivateOnEnter<Cometite>()
            .ActivateOnEnter<Comet>()
            .ActivateOnEnter<CrushingComet>();
        ComponentCondition<Cometite>(id + 0x212u, 1.2f, static comp => comp.Casters.Count != 0, "地面圈开始");
        StackSpread(id + 0x214u, 8.9f)
            .ExecOnExit<AssaultWeapons>(static comp => comp.EnableHints = true);

        Weapons(id + 0x220u, 5.1f, 3);

        StackSpread(id + 0x230u, 11.2f)
            .ActivateOnEnter<Cometite>()
            .ActivateOnEnter<Comet>()
            .ActivateOnEnter<CrushingComet>();
        CrownOfArcadia(id + 0x240u, 1f);
    }

    private State StackSpread(uint id, float delay)
        => Condition(id, delay, () => Module.FindComponent<Comet>()?.NumFinishedSpreads > 0 || Module.FindComponent<CrushingComet>()?.NumFinishedStacks > 0, "分摊/分散")
            .DeactivateOnExit<Cometite>()
            .DeactivateOnExit<Comet>()
            .DeactivateOnExit<CrushingComet>();

    private void DanceOfDomination(uint id, float delay)
    {
        Cast(id, AID.DanceOfDominationTrophy, delay, 2f)
            .ActivateOnEnter<DanceOfDominationFirst>()
            .ActivateOnEnter<DanceOfDominationLast>()
            .ActivateOnEnter<Explosion>()
            .ActivateOnEnter<EyeOfTheHurricane>();
        ComponentCondition<DanceOfDominationFirst>(id + 0x10u, 6.6f, static comp => comp.NumCasts > 0, "全屏AOE 1")
            .DeactivateOnExit<DanceOfDominationFirst>()
            .SetHint(StateMachine.StateHint.Raidwide);
        ComponentCondition<DanceOfDominationLast>(id + 0x11u, 4.1f, static comp => comp.NumCasts > 0, "全屏AOE 7")
            .DeactivateOnExit<DanceOfDominationLast>()
            .SetHint(StateMachine.StateHint.Raidwide);
        ComponentCondition<EyeOfTheHurricane>(id + 0x20u, 4.9f, static comp => comp.NumFinishedStacks > 0, "双人分摊")
            .DeactivateOnExit<EyeOfTheHurricane>()
            .DeactivateOnExit<Explosion>();

        RawSteelTrophy(id + 0x100u, 4.2f);
    }

    private void UltimateTrophyWeapons(uint id, float delay)
    {
        Cast(id, AID.Charybdistopia, delay, 5f, "HP降至1")
            .ActivateOnEnter<Charybdistopia>()
            .DeactivateOnExit<Charybdistopia>();
        var weapons = Cast(id + 0x10u, AID.UltimateTrophyWeapons, 2.6f, 3f)
            .ActivateOnEnter<MaelstromVoidZones>();
        ActivateWeapons(weapons);
        Weapons(id + 0x20u, 10f, 6);

        ComponentCondition<PowerfulGust>(id + 0x30u, 6.3f, static comp => comp.NumCasts > 0, "引导龙卷风")
            .ActivateOnEnter<PowerfulGust>()
            .ActivateOnEnter<MaelstromBaitSafeSpots>()
            .DeactivateOnExit<MaelstromBaitSafeSpots>()
            .DeactivateOnExit<PowerfulGust>();
        CastEnd(id + 0x40u, 1f)
            .ActivateOnEnter<OneAndOnly>();
        Cast(id + 0x50u, AID.OneAndOnly, 4.1f, 6f);
        ComponentCondition<OneAndOnly>(id + 0x52u, 3f, static comp => comp.NumCasts > 0, "全屏AOE")
            .DeactivateOnExit<MaelstromVoidZones>()
            .DeactivateOnExit<OneAndOnly>()
            .SetHint(StateMachine.StateHint.Raidwide);
    }

    private void GreatWallOfFire(uint id, float delay)
    {
        Cast(id, AID.GreatWallOfFire, delay, 5f)
            .ActivateOnEnter<GreatWallOfFire>()
            .ActivateOnEnter<GreatWallOfFireExplosion>();
        ComponentCondition<GreatWallOfFire>(id + 0x02u, 0.3f, static comp => comp.NumCasts > 0, "直线死刑 1")
            .SetHint(StateMachine.StateHint.Tankbuster);
        ComponentCondition<GreatWallOfFire>(id + 0x03u, 3.2f, static comp => comp.NumCasts > 1, "直线死刑 2")
            .DeactivateOnExit<GreatWallOfFire>()
            .SetHint(StateMachine.StateHint.Tankbuster);

        Cast(id + 0x10u, AID.OrbitalOmen, 5.1f, 5f)
            .ActivateOnEnter<OrbitalOmen>()
            .ActivateOnEnter<FireAndFury>()
            .DeactivateOnExit<GreatWallOfFireExplosion>();
        ComponentCondition<OrbitalOmen>(id + 0x12u, 9.1f, static comp => comp.NumCasts >= 2, "直线开始");
        ComponentCondition<FireAndFury>(id + 0x13u, 0.6f, static comp => comp.NumCasts != 0, "两侧安全")
            .DeactivateOnExit<FireAndFury>();
        ComponentCondition<OrbitalOmen>(id + 0x14u, 4f, static comp => comp.NumCasts >= 8, "直线结束")
            .DeactivateOnExit<OrbitalOmen>();
    }

    private void Meteorain(uint id, float delay)
    {
        GreatWallOfFire(id, delay);

        Cast(id + 0x30u, AID.Meteorain, 7.5f, 5f)
            .ActivateOnEnter<MeteorainComets>()
            .ActivateOnEnter<CosmicKiss>()
            .ActivateOnEnter<FearsomeFireballFirst>();
        Cast(id + 0x40u, AID.FearsomeFireball, 2.7f, 5f);
        ComponentCondition<FearsomeFireballFirst>(id + 0x42u, 0.4f, static comp => comp.NumCasts != 0, "直线分摊 1")
            .DeactivateOnExit<FearsomeFireballFirst>();
        ComponentCondition<CosmicKiss>(id + 0x43u, 1.2f, static comp => comp.NumCasts != 0, "陨石 1")
            .ActivateOnEnter<CometTethers>()
            .ActivateOnEnter<FearsomeFireballRest>()
            .ActivateOnEnter<CometExplosion>();
        ComponentCondition<CometTethers>(id + 0x44u, 7.9f, static comp => comp.NumCasts != 0, "连线 1")
            .SetHint(StateMachine.StateHint.Tankbuster);
        ComponentCondition<FearsomeFireballRest>(id + 0x45u, 0.8f, static comp => comp.NumCasts != 0, "直线分摊 2");
        ComponentCondition<CosmicKiss>(id + 0x46u, 1.3f, static comp => comp.NumCasts > 2, "陨石 2");
        ComponentCondition<CometTethers>(id + 0x47u, 7.9f, static comp => comp.NumCasts > 2, "连线 2")
            .SetHint(StateMachine.StateHint.Tankbuster);
        ComponentCondition<FearsomeFireballRest>(id + 0x48u, 0.8f, static comp => comp.NumCasts > 1, "直线分摊 3");
        ComponentCondition<CosmicKiss>(id + 0x49u, 1.3f, static comp => comp.NumCasts > 4, "陨石 3")
            .ExecOnExit<MeteorainComets>(static comp => comp.DrawTrigger = false);
        ComponentCondition<CometTethers>(id + 0x4Au, 7.9f, static comp => comp.NumCasts > 4, "连线 3")
            .SetHint(StateMachine.StateHint.Tankbuster);
        ComponentCondition<FearsomeFireballRest>(id + 0x4Bu, 0.8f, static comp => comp.NumCasts > 2, "直线分摊 4")
            .DeactivateOnExit<CosmicKiss>()
            .DeactivateOnExit<CometTethers>()
            .DeactivateOnExit<FearsomeFireballRest>();

        Cast(id + 0x100u, AID.TripleTyrannhilation2, 5.6f, 7f)
            .ActivateOnEnter<TripleTyrannhilation>();
        ComponentCondition<TripleTyrannhilation>(id + 0x102u, 1.1f, static comp => comp.NumCasts != 0, "躲避视线 1");
        ComponentCondition<TripleTyrannhilation>(id + 0x103u, 3.2f, static comp => comp.NumCasts > 2, "躲避视线 3")
            .DeactivateOnExit<TripleTyrannhilation>()
            .DeactivateOnExit<MeteorainComets>()
            .DeactivateOnExit<CometExplosion>();
    }

    private void FireBreath(uint id, float delay)
    {
        ComponentCondition<FireBreathMeteowrath>(id, delay, static comp => comp.Prey.Any(), "点名分配");
        CastStart(id + 0x01u, AID.FireBreath, 0.1f);
        ComponentCondition<MajesticMeteor>(id + 0x02u, 2f, static comp => comp.NumSets != 0, "地面圈 1");
        ComponentCondition<MajesticMeteor>(id + 0x03u, 4f, static comp => comp.NumSets >= 3, "地面圈 3")
            .ExecOnExit<FireBreathMeteowrath>(static comp => comp.EnableHints = true)
            .ExecOnExit<MajesticMeteorain>(static comp => comp.Risky = true);
        ComponentCondition<FireBreathMeteowrath>(id + 0x04u, 2.8f, static comp => comp.NumCasts != 0, "引导 + 直线")
            .DeactivateOnExit<FireBreathMeteowrath>();
    }

    private void Flatliner(uint id, float delay)
    {
        Cast(id, AID.Flatliner, delay, 4f)
            .ActivateOnEnter<FlatlinerKB>();
        ComponentCondition<FlatlinerKB>(id + 0x10u, 2f, static comp => comp.NumCasts != 0, "场地分裂")
            .DeactivateOnExit<FlatlinerKB>()
            .SetHint(StateMachine.StateHint.Knockback);

        Cast(id + 0x20u, AID.MajesticMeteor, 9.2f, 5f)
            .ActivateOnEnter<MajesticMeteorain>()
            .ActivateOnEnter<ExplosionTowers>()
            .ActivateOnEnter<ExplosionTowerKnockback>()
            .ActivateOnEnter<FireBreathMeteowrath>()
            .ActivateOnEnter<MajesticMeteor>()
            .ActivateOnEnter<SplitArenaHints>();
        ComponentCondition<ExplosionTowers>(id + 0x30u, 13.1f, static comp => comp.NumCasts != 0, "踩塔 1")
            .DeactivateOnExit<ExplosionTowerKnockback>()
            .DeactivateOnExit<ExplosionTowers>()
            .SetHint(StateMachine.StateHint.Knockback);
        FireBreath(id + 0x40u, 6.1f);
        ComponentCondition<MajesticMeteor>(id + 0x50u, 0.2f, static comp => comp.Casters.Count == 0)
            .DeactivateOnExit<MajesticMeteor>();

        ComponentCondition<ExplosionTowers>(id + 0x60u, 17f, static comp => comp.NumCasts != 0, "踩塔 2")
            .ActivateOnEnter<ExplosionTowers>()
            .ActivateOnEnter<ExplosionTowerKnockback>()
            .ActivateOnEnter<FireBreathMeteowrath>()
            .ActivateOnEnter<MajesticMeteor>()
            .DeactivateOnExit<ExplosionTowerKnockback>()
            .DeactivateOnExit<ExplosionTowers>()
            .SetHint(StateMachine.StateHint.Knockback);
        FireBreath(id + 0x70u, 6f);

        CastStart(id + 0x80u, AID.MassiveMeteor, 4.4f)
            .ActivateOnEnter<ExplosionTowers>()
            .ActivateOnEnter<ExplosionTowerKnockback>()
            .ActivateOnEnter<MassiveMeteor>()
            .ExecOnEnter<ExplosionTowers>(static comp => comp.EnableHints = false)
            .DeactivateOnExit<MajesticMeteor>()
            .DeactivateOnExit<MajesticMeteorain>();
        ComponentCondition<MassiveMeteor>(id + 0x81u, 6.1f, static comp => comp.NumCasts != 0, "4人分摊 1");
        ComponentCondition<MassiveMeteor>(id + 0x82u, 5.9f, static comp => comp.NumFinishedStacks != 0, "4人分摊 5")
            .DeactivateOnExit<MassiveMeteor>()
            .ExecOnExit<ExplosionTowers>(static comp => comp.EnableHints = true);

        CastMulti(id + 0x90u, [AID.ArcadionAvalanche_Pick1, AID.ArcadionAvalanche_Pick2, AID.ArcadionAvalanche_Pick3, AID.ArcadionAvalanche_Pick4], 1.2f, 6f, "踩塔 3")
            .ActivateOnEnter<ArcadionAvalanche>()
            .ActivateOnEnter<ArcadionAvalancheSmash>()
            .ExecOnEnter<ArcadionAvalanche>(static comp => comp.Risky = false)
            .ExecOnEnter<ArcadionAvalancheSmash>(static comp => comp.Risky = false)
            .DeactivateOnExit<ExplosionTowerKnockback>()
            .DeactivateOnExit<ExplosionTowers>()
            .DeactivateOnExit<ArcadionAvalanche>()
            .DeactivateOnExit<SplitArenaHints>()
            .ExecOnExit<ArcadionAvalancheSmash>(static comp => comp.Risky = true)
            .SetHint(StateMachine.StateHint.Knockback);
        ComponentCondition<ArcadionAvalancheSmash>(id + 0x92u, 9.5f, static comp => comp.NumCasts != 0, "半场AOE")
            .DeactivateOnExit<ArcadionAvalancheSmash>();

        CrownOfArcadia(id + 0xA0u, 5.7f, 5f, "全屏AOE + 场地恢复");
    }

    private void EclipticStampede(uint id, float delay)
    {
        GreatWallOfFire(id, delay);
        CrownOfArcadia(id + 0x30u, 0f, 4.2f);

        Cast(id + 0x100u, AID.EclipticStampede, 7.4f, 5f)
            .ActivateOnEnter<MammothMeteor>()
            .ActivateOnEnter<MajesticMeteorStorm>()
            .ActivateOnEnter<AtomicImpact>()
            .ActivateOnEnter<AtomicImpactVoidZones>();
        ComponentCondition<MammothMeteor>(id + 0x110u, 7.1f, static comp => comp.NumCasts != 0, "距离衰减 + 地面圈开始")
            .ActivateOnEnter<CosmicKissTowers>()
            .ActivateOnEnter<WeightyImpactTowers>()
            .DeactivateOnExit<MammothMeteor>();
        ComponentCondition<CosmicKissTowers>(id + 0x120u, 16f, static comp => comp.NumCasts != 0, "踩塔")
            .ActivateOnEnter<MajesticMeteowrath>()
            .DeactivateOnExit<MajesticMeteorStorm>()
            .DeactivateOnExit<CosmicKissTowers>()
            .DeactivateOnExit<WeightyImpactTowers>();
        CastStartMulti(id + 0x130u, [AID.TwoWayFireballStart, AID.FourWayFireballStart], 7f)
            .ActivateOnEnter<NWayFireball>()
            .ExecOnEnter<NWayFireball>(static comp => comp.EnableHints = false);
        ComponentCondition<MajesticMeteowrath>(id + 0x131u, 2.6f, static comp => comp.NumCasts != 0, "连线")
            .ExecOnExit<NWayFireball>(static comp => comp.EnableHints = true)
            .DeactivateOnExit<MajesticMeteowrath>();
        ComponentCondition<NWayFireball>(id + 0x132u, 4.3f, static comp => comp.NumCasts != 0, "直线分摊")
            .DeactivateOnExit<AtomicImpact>()
            .DeactivateOnExit<NWayFireball>();

        CrownOfArcadia(id + 0x200u, 3.3f);
    }

    private void HeartbreakKick(uint id, float delay, int hits)
    {
        Cast(id, AID.HeartbreakKickTower, delay, 5f)
            .ActivateOnEnter<HeartbreakKick>()
            .ExecOnEnter<HeartbreakKick>(comp => comp.ExpectedHits = hits);
        ComponentCondition<HeartbreakKick>(id + 0x02u, 1.2f, static comp => comp.NumCasts != 0, "塔击中 1");
        ComponentCondition<HeartbreakKick>(id + 0x03u, 2f * (hits - 1), static comp => comp.Towers.Count == 0, $"塔击中 {hits}")
            .DeactivateOnExit<HeartbreakKick>();
    }
}
