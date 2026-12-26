namespace BossMod.Dawntrail.Savage.M12SLindwurm;

sealed class M12SLindwurmStates : StateMachineBuilder
{
    public M12SLindwurmStates(BossModule module) : base(module)
    {
        DeathPhase(default, SinglePhase)
            .ActivateOnEnter<WTFDIGPositions>()
            .Raw.Update = () => Module.PrimaryActor.IsDeadOrDestroyed || Module.PrimaryActor.HPMP.CurHP <= 1u && Module.PrimaryActor.CastInfo == null;
    }

    private void SinglePhase(uint id)
    {
        TheFixer(id, 10.2f);
        MortalSlayer(id + 0x100u, 13.3f);
        GrotesquerieAct1(id + 0x10000u, 17.3f);
        GrotesquerieAct2(id + 0x20000u, 9.2f);
        GrotesquerieAct3(id + 0x30000u, 6.1f);
        GrotesquerieCurtainCall(id + 0x40000u, 9.1f);
        MortalSlayer(id + 0x50000u, 13.8f);
        Slaughtershed(id + 0x60000u, 12.2f);
        Slaughtershed(id + 0x70000u, 3.6f);
        Slaughtershed(id + 0x80000u, 3.8f);

        CastStartFork<AID>(id + 0x90000u, new()
        {
            [AID.TheFixerEnrage] = (1, EnrageFixer),
            [AID.RefreshingOverkillBoss] = (2, EnrageOverkill)
        }, 8.1f, "狂暴开始");
    }

    private void EnrageFixer(uint id) => CastEnd(id, 5f, "狂暴");

    private void EnrageOverkill(uint id) => CastEnd(id, 10f, "狂暴");

    private void TheFixer(uint id, float delay)
    {
        Cast(id, AID.TheFixer, delay, 5f, "全屏AOE")
            .ActivateOnEnter<TheFixer>()
            .DeactivateOnExit<TheFixer>()
            .SetHint(StateMachine.StateHint.Raidwide);
    }

    private void MortalSlayer(uint id, float delay)
    {
        Cast(id, AID.MortalSlayerBoss, delay, 12f)
            .ActivateOnEnter<MortalSlayer>()
            .ActivateOnEnter<MortalSlayerRoleHints>();
        ComponentCondition<MortalSlayer>(id + 0x10u, 0.1f, static comp => comp.NumCasts > 1, "光球 1")
            .SetHint(StateMachine.StateHint.Tankbuster);
        ComponentCondition<MortalSlayer>(id + 0x11u, 3f, static comp => comp.NumCasts > 3, "光球 2")
            .SetHint(StateMachine.StateHint.Tankbuster);
        ComponentCondition<MortalSlayer>(id + 0x12u, 3f, static comp => comp.NumCasts > 5, "光球 3")
            .SetHint(StateMachine.StateHint.Tankbuster);
        ComponentCondition<MortalSlayer>(id + 0x13u, 3f, static comp => comp.NumCasts > 7, "光球 4")
            .DeactivateOnExit<MortalSlayerRoleHints>()
            .DeactivateOnExit<MortalSlayer>()
            .SetHint(StateMachine.StateHint.Tankbuster);
    }

    private void GrotesquerieAct1(uint id, float delay)
    {
        Cast(id, AID.GrotesquerieAct1, delay, 3f)
            .ActivateOnEnter<PhagocyteSpotlight>()
            .ActivateOnEnter<Act1Assignments>()
            .ActivateOnEnter<RavenousReach>();

        ComponentCondition<PhagocyteSpotlight>(id + 0x10u, 6.3f, static comp => comp.NumBaits != 0, "地面圈开始");
        ComponentCondition<PhagocyteSpotlight>(id + 0x11u, 6f, static comp => comp.Finished, "地面圈结束");
        ComponentCondition<RavenousReach>(id + 0x20u, 5.7f, static comp => comp.NumCasts != 0, "半场顺劈")
            .ActivateOnEnter<Act1StackSpread>()
            .ActivateOnEnter<DirectedGrotesquerie>()
            .DeactivateOnExit<RavenousReach>()
            .DeactivateOnExit<PhagocyteSpotlight>();
        ComponentCondition<Act1StackSpread>(id + 0x21u, 0.3f, static comp => comp.NumCasts != 0, "分摊/分散 + 扇形")
            .DeactivateOnExit<Act1StackSpread>()
            .DeactivateOnExit<DirectedGrotesquerie>()
            .DeactivateOnExit<Act1Assignments>()
            .SetHint(StateMachine.StateHint.Raidwide);

        ComponentCondition<Burst>(id + 0x30u, 8.7f, static comp => comp.NumCasts != 0, "大圈")
            .ActivateOnEnter<Burst>()
            .ActivateOnEnter<VisceralBurst>()
            .ActivateOnEnter<FourthWallFusion>()
            .DeactivateOnExit<Burst>();
        ComponentCondition<VisceralBurst>(id + 0x31u, 0.5f, static comp => comp.NumCasts != 0, "小队分摊 + 死刑")
            .DeactivateOnExit<VisceralBurst>()
            .DeactivateOnExit<FourthWallFusion>()
            .SetHint(StateMachine.StateHint.Tankbuster | StateMachine.StateHint.Raidwide);

        TheFixer(id + 0x100u, 5.1f);
    }

    private void GrotesquerieAct2(uint id, float delay)
    {
        Cast(id, AID.GrotesquerieAct2, delay, 3f)
            .ActivateOnEnter<PhagocyteSpotlightFixed>()
            .ActivateOnEnter<Act2Assignments>()
            .ActivateOnEnter<CruelCoil>()
            .ActivateOnEnter<Constrictor>()
            .ActivateOnEnter<RoilingMass>()
            .ActivateOnEnter<CellChainSpread>()
            .ActivateOnEnter<CellChains>();

        CastMulti(id + 0x100u, [AID.CruelCoilBoss1, AID.CruelCoilBoss2, AID.CruelCoilBoss3, AID.CruelCoilBoss4], 12.1f, 3f, "拉向场中");

        ComponentCondition<CellChains>(id + 0x110u, 11.9f, static comp => comp.NumChains > 0, "锁链 1")
            .DeactivateOnExit<PhagocyteSpotlightFixed>();
        ComponentCondition<CellChains>(id + 0x111u, 5f, static comp => comp.NumChains > 1, "锁链 2");
        ComponentCondition<RoilingMass>(id + 0x112u, 0.8f, static comp => comp.BlobCasts > 0, "细胞塔 1");
        ComponentCondition<CellChains>(id + 0x113u, 4.2f, static comp => comp.NumChains > 2, "锁链 3");
        ComponentCondition<RoilingMass>(id + 0x114u, 0.8f, static comp => comp.BlobCasts > 1, "细胞塔 2");
        ComponentCondition<CellChains>(id + 0x115u, 4.2f, static comp => comp.NumChains > 3, "锁链 4");
        ComponentCondition<RoilingMass>(id + 0x116u, 0.8f, static comp => comp.BlobCasts > 2, "细胞塔 3");
        ComponentCondition<RoilingMass>(id + 0x117u, 5f, static comp => comp.BlobCasts > 3, "细胞塔 4");

        ComponentCondition<Constrictor>(id + 0x200u, 9f, static comp => comp.NumCasts != 0, "离开蛇环")
            .DeactivateOnExit<CellChains>()
            .DeactivateOnExit<CellChainSpread>()
            .DeactivateOnExit<RoilingMass>()
            .DeactivateOnExit<Constrictor>()
            .DeactivateOnExit<CruelCoil>()
            .DeactivateOnExit<Act2Assignments>();
    }

    private void Splattershed(uint id, float delay)
    {
        CastMulti(id, [AID.SplattershedBoss1, AID.SplattershedBoss2], delay, 3f)
            .ActivateOnEnter<Splattershed>();
        ComponentCondition<Splattershed>(id + 0x02u, 2.5f, static comp => comp.NumCasts != 0, "全屏AOE")
            .DeactivateOnExit<Splattershed>()
            .SetHint(StateMachine.StateHint.Raidwide);
    }

    private void GrotesquerieAct3(uint id, float delay)
    {
        Splattershed(id, delay);

        Cast(id + 0x100u, AID.GrotesquerieAct3, 14.8f, 3f)
            .ActivateOnEnter<GrandEntrance>()
            .ActivateOnEnter<BringDownTheHouse>()
            .ActivateOnEnter<BringDownTheHouseSmall>()
            .ActivateOnEnter<BringDownTheHouseMedium>()
            .ActivateOnEnter<BringDownTheHouseLarge>()
            .ActivateOnEnter<MetamitosisPreview>()
            .ActivateOnEnter<MitoticPhase>()
            .ActivateOnEnter<Metamitosis>()
            .ExecOnEnter<MitoticPhase>(static comp => comp.EnableHints = false);
        Targetable(id + 0x102u, false, 3.1f, "Boss 消失");

        ComponentCondition<BringDownTheHouse>(id + 0x110u, 7f, static comp => comp.Platforms, "平台切换")
            .ExecOnExit<MitoticPhase>(static comp => comp.EnableHints = true)
            .DeactivateOnExit<BringDownTheHouseSmall>()
            .DeactivateOnExit<BringDownTheHouseMedium>()
            .DeactivateOnExit<BringDownTheHouseLarge>()
            .DeactivateOnExit<GrandEntrance>();
        ComponentCondition<MitoticPhase>(id + 0x120u, 2.6f, static comp => comp.NumCasts != 0, "分散")
            .DeactivateOnExit<MitoticPhase>()
            .SetHint(StateMachine.StateHint.Raidwide);
        ComponentCondition<Metamitosis>(id + 0x130u, 0.2f, static comp => comp.NumCasts != 0, "踩塔")
            .ActivateOnEnter<SplitScourge>()
            .DeactivateOnExit<Metamitosis>()
            .DeactivateOnExit<MetamitosisPreview>()
            .SetHint(StateMachine.StateHint.Raidwide);
        Targetable(id + 0x140u, true, 2.5f, "Boss 出现");

        ComponentCondition<SplitScourge>(id + 0x200u, 7.4f, static comp => comp.NumCasts != 0, "直线死刑")
            .DeactivateOnExit<SplitScourge>()
            .SetHint(StateMachine.StateHint.Tankbuster);
        ComponentCondition<VenomousScourge>(id + 0x210u, 2.4f, static comp => comp.NumCasts != 0, "东西引导")
            .ActivateOnEnter<VenomousScourge>()
            .DeactivateOnExit<VenomousScourge>()
            .SetHint(StateMachine.StateHint.Raidwide);

        TheFixer(id + 0x300u, 4.3f);
    }

    private void GrotesquerieCurtainCall(uint id, float delay)
    {
        Cast(id, AID.GrotesquerieCurtainCall, delay, 3f)
            .ActivateOnEnter<RavenousReach>()
            .ActivateOnEnter<PhagocyteSpotlight>()
            .ActivateOnEnter<CurtainCallSpread>()
            .ExecOnEnter<PhagocyteSpotlight>(static comp => comp.FinalBaitDelay = 7d);

        ComponentCondition<PhagocyteSpotlight>(id + 0x10u, 1f, static comp => comp.NumBaits != 0, "地面圈开始");
        ComponentCondition<PhagocyteSpotlight>(id + 0x11u, 8f, static comp => comp.Finished, "地面圈结束")
            .ExecOnExit<CurtainCallSpread>(static comp => comp.Draw = true);
        ComponentCondition<RavenousReach>(id + 0x20u, 5.8f, static comp => comp.NumCasts != 0, "半场顺劈")
            .DeactivateOnExit<RavenousReach>()
            .DeactivateOnExit<PhagocyteSpotlight>();
        ComponentCondition<CurtainCallSpread>(id + 0x30u, 0.4f, static comp => comp.NumFinished != 0, "分散")
            .ActivateOnEnter<Burst>()
            .ActivateOnEnter<CurtainCallChains>()
            .ExecOnEnter<Burst>(static comp => comp.Risky = false)
            .DeactivateOnExit<CurtainCallSpread>()
            .SetHint(StateMachine.StateHint.Raidwide);

        ComponentCondition<CurtainCallChains>(id + 0x40u, 4.8f, static comp => comp.TethersAssigned, "锁链出现")
            .ActivateOnEnter<CellChainSpread>();
        Timeout(id + 0x43u, 3f, "拉断锁链")
            .ExecOnExit<Burst>(static comp => comp.Risky = true);
        ComponentCondition<Burst>(id + 0x50u, 4.9f, static comp => comp.NumCasts != 0, "安全角落")
            .DeactivateOnExit<Burst>()
            .DeactivateOnExit<CellChainSpread>()
            .DeactivateOnExit<CurtainCallChains>()
            .DeactivateOnExit<BringDownTheHouse>();

        Splattershed(id + 0x100u, 3.7f);
    }

    private void Slaughtershed(uint id, float delay)
    {
        CastMulti(id, [AID.SlaughtershedBoss1, AID.SlaughtershedBoss2], delay, 3f)
            .ActivateOnEnter<Slaughtershed>()
            .ActivateOnEnter<Burst>()
            .ActivateOnEnter<SlaughtershedStackSpread>()
            .ActivateOnEnter<SerpentineScourge>()
            .ActivateOnEnter<RaptorKnuckles>()
            .ActivateOnEnter<ArmCounter>();
        ComponentCondition<Slaughtershed>(id + 0x02u, 2.5f, static comp => comp.NumCasts != 0, "全屏AOE")
            .DeactivateOnExit<Slaughtershed>()
            .SetHint(StateMachine.StateHint.Raidwide);
        ComponentCondition<SlaughtershedStackSpread>(id + 0x03u, 8.7f, static comp => comp.NumFinishedSpreads != 0 || comp.NumFinishedStacks != 0, "分摊/分散")
            .DeactivateOnExit<SlaughtershedStackSpread>()
            .SetHint(StateMachine.StateHint.Raidwide);
        ComponentCondition<Burst>(id + 0x04u, 0.5f, static comp => comp.NumCasts != 0, "安全角落")
            .ExecOnExit<SerpentineScourge>(static comp => comp.Draw = true)
            .ExecOnExit<RaptorKnuckles>(static comp => comp.Draw = true)
            .DeactivateOnExit<Burst>();

        ComponentCondition<ArmCounter>(id + 0x10u, 6.1f, static comp => comp.NumCasts > 0, "左/右半场 1");
        ComponentCondition<ArmCounter>(id + 0x11u, 4.6f, static comp => comp.NumCasts > 1, "左/右半场 2")
            .DeactivateOnExit<SerpentineScourge>()
            .DeactivateOnExit<RaptorKnuckles>()
            .DeactivateOnExit<ArmCounter>();
    }
}
