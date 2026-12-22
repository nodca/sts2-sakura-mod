using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Models.Enchantments;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Pooling;
using MegaCrit.Sts2.Core.Nodes.RestSite;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.Unlocks;
using STS2RitsuLib.Settings;
using STS2RitsuLib;
using STS2RitsuLib.RunData;
using STS2RitsuLib.Scaffolding.Content;
using STS2RitsuLib.Scaffolding.Characters.Visuals;
using STS2RitsuLib.Scaffolding.Godot;
using STS2RitsuLib.Telemetry;
using SakuraMod.SakuraModCode.Cards;
using SakuraMod.SakuraModCode.Character;
using SakuraMod.SakuraModCode.FourthAct.Wind;
using SakuraMod.SakuraModCode.FourthAct.Wind.Encounters;
using SakuraMod.SakuraModCode.FourthAct.Wind.Models;
using SakuraMod.SakuraModCode.FourthAct.Wind.Powers;
using SakuraMod.SakuraModCode.FourthAct.Wind.CardState;
using SakuraMod.SakuraModCode.FourthAct.Dark;
using SakuraMod.SakuraModCode.FourthAct.Dark.Cards;
using SakuraMod.SakuraModCode.FourthAct.Dark.Encounters;
using SakuraMod.SakuraModCode.FourthAct.Dark.Models;
using SakuraMod.SakuraModCode.FourthAct.Dark.Powers;
using SakuraMod.SakuraModCode.FourthAct.Fire;
using SakuraMod.SakuraModCode.FourthAct.Fire.Encounters;
using SakuraMod.SakuraModCode.FourthAct.Fire.Models;
using SakuraMod.SakuraModCode.FourthAct.Fire.Powers;
using SakuraMod.SakuraModCode.FourthAct.Earth.CardState;
using SakuraMod.SakuraModCode.FourthAct.Water.CardState;
using SakuraMod.SakuraModCode.FourthAct.Water;
using SakuraMod.SakuraModCode.FourthAct.Water.Encounters;
using SakuraMod.SakuraModCode.FourthAct;
using SakuraMod.SakuraModCode.FourthAct.Routing;
using SakuraMod.SakuraModCode.FourthAct.Visuals;
using SakuraMod.SakuraModCode.FourthAct.Visuals.Presentation;
using SakuraMod.SakuraModCode.Events;
using SakuraMod.SakuraModCode.Events.Models;
using SakuraMod.SakuraModCode.Powers;
using SakuraMod.SakuraModCode.Relics;
using SakuraMod.SakuraModCode.Telemetry;
using SakuraMod.SakuraModCode;
using SakuraMod.TestProtocol;
using System.Reflection;

namespace SakuraMod.RuntimeTests;

internal static class RuntimeSmokeScenario
{
    private const string SakuraHarmonyOwner = "SakuraMod";

    public static (SakuraRuntimeEnvironment Environment, Dictionary<string, object?> Snapshots, List<string> Artifacts)
        Execute(SakuraTestRequest request, RuntimeAssertionCollector assertions)
    {
        var environment = RuntimeEnvironmentCapture.Capture(request, assertions);
        RuntimeTestHost.WriteCheckpoint(request, "mods_verified", "Loaded mod identities and versions were inspected.");

        assertions.True("ritsulib_initialized", RitsuLibFramework.IsInitialized);
        assertions.True("ritsulib_active", RitsuLibFramework.IsActive);
        assertions.Equal("ritsulib_debug_compatibility", false, StrictRuntimeAdapter.IsRitsuDebugCompatibilityEnabled());
        assertions.True("sakura_voice_lifecycle_cleanup_registered", SakuraVoicePlayback.LifecycleCleanupRegistered);
        assertions.True("another_me_bgm_lifecycle_cleanup_registered", AnotherMeBgmPlayback.LifecycleCleanupRegistered);
        assertions.True("spell_release_bgm_lifecycle_cleanup_registered", SpellReleaseBgmPlayback.LifecycleCleanupRegistered);
        RuntimeTestHost.WriteCheckpoint(request, "ritsulib_verified", "RitsuLib health and strict mode were inspected.");
        var settings = InspectSettings(assertions);
        RuntimeTestHost.WriteCheckpoint(request, "settings_verified", "SakuraMod settings registration was inspected.");

        var patchSnapshot = InspectSakuraPatches();
        assertions.True("sakuramod_harmony_owner_present", patchSnapshot.PatchCount > 0, "No Harmony patch owned by SakuraMod was found.");
        assertions.Equal("sakuramod_duplicate_harmony_patches", 0, patchSnapshot.DuplicateCount);
        var actTransitionPatch = Harmony.GetPatchInfo(AccessTools.Method(
            typeof(RunManager),
            nameof(RunManager.EnterNextAct)));
        assertions.True(
            "fourth_act_transition_patch_owned_by_sakura",
            actTransitionPatch?.Prefixes.Any(static patch => patch.owner == SakuraHarmonyOwner) == true);
        var mapFactoryPatch = Harmony.GetPatchInfo(AccessTools.Method(
            typeof(ActModel),
            nameof(ActModel.CreateMap)));
        assertions.True(
            "fourth_act_map_factory_patch_owned_by_sakura",
            mapFactoryPatch?.Prefixes.Any(static patch => patch.owner == SakuraHarmonyOwner) == true);
        var encounterDispatchPatch = Harmony.GetPatchInfo(AccessTools.Method(
            typeof(RunManager),
            "CreateRoom"));
        assertions.True(
            "fourth_act_encounter_dispatch_patch_owned_by_sakura",
            encounterDispatchPatch?.Prefixes.Any(static patch => patch.owner == SakuraHarmonyOwner) == true);
        var saveCompatibilityPatch = Harmony.GetPatchInfo(AccessTools.Method(
            typeof(ActModel),
            nameof(ActModel.FromSave),
            [typeof(SerializableActModel)]));
        assertions.True(
            "fourth_act_save_compatibility_patch_owned_by_sakura",
            saveCompatibilityPatch?.Prefixes.Any(static patch => patch.owner == SakuraHarmonyOwner) == true);
        var terminalTransitionPatch = Harmony.GetPatchInfo(AccessTools.Method(
            typeof(NCombatUi),
            nameof(NCombatUi.ProceedWithoutRewards)));
        assertions.True(
            "fourth_act_terminal_transition_patch_owned_by_sakura",
            terminalTransitionPatch?.Prefixes.Any(static patch => patch.owner == SakuraHarmonyOwner) == true);
        var elementalRewardsPatch = Harmony.GetPatchInfo(AccessTools.Method(
            typeof(MegaCrit.Sts2.Core.Nodes.Screens.NRewardsScreen), "OnProceedButtonPressed"));
        assertions.True("fourth_act_elemental_rewards_patch_owned_by_sakura",
            elementalRewardsPatch?.Prefixes.Any(static patch => patch.owner == SakuraHarmonyOwner) == true);
        var restAnimationPatch = Harmony.GetPatchInfo(AccessTools.Method(
            typeof(MegaCrit.Sts2.Core.Nodes.RestSite.NRestSiteCharacter), "_Ready"));
        assertions.True("fourth_act_rest_animation_patch_owned_by_sakura",
            restAnimationPatch?.Transpilers.Any(static patch => patch.owner == SakuraHarmonyOwner) == true);
        var restoredTerminalTransitionPatch = Harmony.GetPatchInfo(AccessTools.Method(
            typeof(RunManager),
            nameof(RunManager.LoadIntoLatestMapCoord),
            [typeof(AbstractRoom)]));
        assertions.True(
            "fourth_act_restored_terminal_transition_patch_owned_by_sakura",
            restoredTerminalTransitionPatch?.Postfixes.Any(static patch => patch.owner == SakuraHarmonyOwner) == true);
        InspectTomoyoAncientAvailability(assertions);
        var standeeHitPatch = Harmony.GetPatchInfo(AccessTools.Method(
            typeof(NCreature),
            nameof(NCreature.SetAnimationTrigger),
            [typeof(string)]));
        assertions.True(
            "fourth_act_standee_hit_patch_owned_by_sakura",
            standeeHitPatch?.Postfixes.Any(static patch => patch.owner == SakuraHarmonyOwner) == true);
        var standeeDeathPatch = Harmony.GetPatchInfo(AccessTools.Method(
            typeof(NCreature),
            nameof(NCreature.StartDeathAnim),
            [typeof(bool)]));
        assertions.True(
            "fourth_act_standee_death_patch_owned_by_sakura",
            standeeDeathPatch?.Prefixes.Any(static patch => patch.owner == SakuraHarmonyOwner) == true);
        var combatArt = InspectSakuraCombatArt(assertions);
        InspectStandeeAnimationLifetime(assertions);
        InspectClearDressRig(assertions);
        RuntimeTestHost.WriteCheckpoint(request, "harmony_verified", "SakuraMod Harmony ownership was inspected.");
        var multiplayerScaling = InspectFourthActMultiplayerScaling(assertions);
        RuntimeTestHost.WriteCheckpoint(
            request,
            "fourth_act_multiplayer_scaling_verified",
            "Native creature HP scaling was inspected for act indices zero through three.");

        var modelIds = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["character"] = RequireModel(ModelDb.Character<ClassicSakura>()),
            ["clow_sword"] = RequireModel(ModelDb.Card<ClowSword>()),
            ["gale"] = RequireModel(ModelDb.Card<Gale>()),
            ["spell_seal"] = RequireModel(ModelDb.Card<SpellSeal>()),
            ["another_me"] = RequireModel(ModelDb.Card<AnotherMe>()),
            ["growing_magic"] = RequireModel(ModelDb.Card<GrowingMagic>()),
            ["another_me_power"] = RequireModel(ModelDb.Power<AnotherMePower>()),
            ["sealed_wand"] = RequireModel(ModelDb.Relic<ClassicSealedWandRelic>()),
            ["firey_power"] = RequireModel(ModelDb.Power<ClassicFireyPower>()),
            ["card_pool"] = RequireModel(ModelDb.CardPool<ClassicSakuraCardPool>()),
            ["fourth_act"] = RequireModel(ModelDb.Act<SakuraFourthAct>()),
            ["wind_fly_encounter"] = RequireModel(ModelDb.Encounter<FlyEncounter>()),
            ["wind_illusion_encounter"] = RequireModel(ModelDb.Encounter<IllusionEncounter>()),
            ["wind_windy_encounter"] = RequireModel(ModelDb.Encounter<WindyEncounter>()),
            ["wind_fly"] = RequireModel(ModelDb.Monster<FlyMonster>()),
            ["wind_illusion"] = RequireModel(ModelDb.Monster<IllusionMonster>()),
            ["wind_illusion_projection"] = RequireModel(ModelDb.Monster<IllusionProjectionMonster>()),
            ["wind_windy"] = RequireModel(ModelDb.Monster<WindyMonster>()),
            ["wind_dash"] = RequireModel(ModelDb.Monster<DashMonster>()),
            ["wind_float"] = RequireModel(ModelDb.Monster<FloatMonster>()),
            ["wind_sleep"] = RequireModel(ModelDb.Monster<SleepMonster>()),
            ["wind_illusion_identity"] = RequireModel(ModelDb.Power<IllusionIdentityPower>()),
            ["wind_illusion_projection_power"] = RequireModel(ModelDb.Power<IllusionProjectionPower>()),
            ["wind_sovereignty"] = RequireModel(ModelDb.Power<WindSovereigntyPower>()),
            ["wind_bind"] = RequireModel(ModelDb.Power<WindBindPower>()),
            ["wind_wall"] = RequireModel(ModelDb.Power<WindWallPower>()),
            ["windy_next_action_damage"] = RequireModel(ModelDb.Power<WindyNextActionDamagePower>()),
            ["windy_battle"] = RequireModel(ModelDb.Power<WindyBattlePower>()),
            ["wind_float_draw_counter"] = RequireModel(ModelDb.Power<FloatDrawCounterPower>()),
            ["wind_sleep_selection"] = RequireModel(ModelDb.Power<WindSleepSelectionPower>()),
            ["wind_sleep_wake"] = RequireModel(ModelDb.Power<WindSleepWakePower>()),
            ["dark_micro_light"] = RequireModel(ModelDb.Card<MicroLight>()),
            ["wind_sleeping_affliction"] = RequireModel(ModelDb.Affliction<SleepingAffliction>()),
            ["earth_buried_affliction"] = RequireModel(ModelDb.Affliction<BuriedAffliction>()),
            ["water_frozen_affliction"] = RequireModel(ModelDb.Affliction<FrozenAffliction>()),
            ["dark_encounter"] = RequireModel(ModelDb.Encounter<DarkEncounter>()),
            ["dark_monster"] = RequireModel(ModelDb.Monster<DarkMonster>()),
            ["darkness"] = RequireModel(ModelDb.Power<DarknessPower>()),
            ["dark_sovereignty"] = RequireModel(ModelDb.Power<DarkSovereigntyPower>()),
            ["dark_battle"] = RequireModel(ModelDb.Power<DarkBattlePower>()),
            ["dark_confinement_selection"] = RequireModel(ModelDb.Power<DarkConfinementSelectionPower>()),
            ["light_sovereignty"] = RequireModel(ModelDb.Power<LightSovereigntyPower>()),
            ["fire_libra_encounter"] = RequireModel(ModelDb.Encounter<LibraEncounter>()),
            ["fire_libra_pan"] = RequireModel(ModelDb.Monster<LibraPanMonster>())
        };
        foreach (var (name, id) in modelIds)
        {
            assertions.True($"modeldb_{name}", !string.IsNullOrWhiteSpace(id), "Resolved model has an empty id.");
        }
        RuntimeTestHost.WriteCheckpoint(request, "models_verified", "Representative ModelDb identities were resolved.");
        var fourthActMap = InspectFourthActMapCreation(assertions);
        RuntimeTestHost.WriteCheckpoint(request, "fourth_act_map_verified", "Fourth-act map creation bypassed StandardActMap.");
        var fourthActReward = InspectFourthActReward(assertions);
        var fourthActSaveCompatibility = InspectFourthActSaveCompatibility(assertions);
        RuntimeTestHost.WriteCheckpoint(
            request,
            "fourth_act_save_compatibility_verified",
            "Fourth-act omitted room collections were restored through native ActModel.FromSave.");
        var windEncounterScenes = InspectWindEncounterScenes(assertions);
        RuntimeTestHost.WriteCheckpoint(request, "wind_encounter_scenes_verified", "Programmatic Wind encounter slots were instantiated.");
        var windEncounterBackgrounds = InspectWindEncounterBackgrounds(assertions);
        RuntimeTestHost.WriteCheckpoint(
            request,
            "wind_encounter_backgrounds_verified",
            "Every Wind encounter prepared and consumed the rooftop background through RitsuLib.");
        var waterEncounterBackgrounds = InspectWaterEncounterBackgrounds(assertions);
        RuntimeTestHost.WriteCheckpoint(
            request,
            "water_encounter_backgrounds_verified",
            "Every Water encounter prepared and consumed the aquarium background through RitsuLib.");
        var darkEncounterScene = InspectDarkEncounterScene(assertions);
        RuntimeTestHost.WriteCheckpoint(request, "dark_encounter_scene_verified", "The programmatic Dark encounter slot was instantiated.");
        var libraEncounterScene = InspectLibraEncounterScene(assertions);
        RuntimeTestHost.WriteCheckpoint(request, "libra_encounter_scene_verified", "The Libra slots and presentation controller were instantiated.");

        var localization = InspectLocalization(assertions);
        RuntimeTestHost.WriteCheckpoint(request, "localization_verified", "English and Simplified Chinese localization was inspected.");
        var resources = InspectResources(assertions);
        RuntimeTestHost.WriteCheckpoint(request, "resources_verified", "Representative Godot resources were loaded.");
        var cardHoverTips = InspectCardHoverTipsAndAssets(assertions);
        var enchantmentVisuals = InspectEnchantmentVisuals(assertions);
        AssertCardBundleAlignment(assertions);
        RuntimeTestHost.WriteCheckpoint(request, "enchantment_visuals_verified", "Native enchantment controls were inspected on pooled Sakura cards.");

        var selfCheckDirectory = Path.Combine(request.ArtifactRoot, "self-check");
        var selfCheck = SelfCheckReportReader.ReadLatest(selfCheckDirectory);
        assertions.True("self_check_framework_active", selfCheck.FrameworkActive);
        assertions.True("self_check_framework_initialized", selfCheck.FrameworkInitialized);
        assertions.True("self_check_harmony_dump", selfCheck.HarmonyDumpPassed);
        assertions.Equal("self_check_sakuramod_failures", 0, selfCheck.SakuraFailures);
        assertions.Equal("self_check_character_asset_failures", 0, selfCheck.CharacterAssetFailures);
        assertions.Equal("self_check_localization_failures", 0, selfCheck.LocalizationFailures);
        RuntimeTestHost.WriteCheckpoint(request, "self_check_verified", "RitsuLib self-check report was parsed.");

        var snapshots = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["models"] = modelIds,
            ["fourth_act_map"] = fourthActMap,
            ["fourth_act_reward"] = fourthActReward,
            ["fourth_act_save_compatibility"] = fourthActSaveCompatibility,
            ["wind_encounter_scenes"] = windEncounterScenes,
            ["wind_encounter_backgrounds"] = windEncounterBackgrounds,
            ["water_encounter_backgrounds"] = waterEncounterBackgrounds,
            ["dark_encounter_scene"] = darkEncounterScene,
            ["libra_encounter_scene"] = libraEncounterScene,
            ["fourth_act_multiplayer_scaling"] = multiplayerScaling,
            ["settings"] = settings,
            ["sakura_combat_art"] = combatArt,
            ["localization"] = localization,
            ["resources"] = resources,
            ["enchantment_visuals"] = enchantmentVisuals,
            ["card_hover_tips"] = cardHoverTips,
            ["harmony"] = new { patchSnapshot.PatchedMethodCount, patchSnapshot.PatchCount, patchSnapshot.DuplicateCount },
            ["self_check"] = selfCheck
        };
        return (environment, snapshots, [selfCheck.ZipPath]);
    }

    private static object InspectSakuraCombatArt(RuntimeAssertionCollector assertions)
    {
        var optionsPatchInfo = Harmony.GetPatchInfo(AccessTools.Method(
            typeof(NCharacterSelectScreen),
            nameof(NCharacterSelectScreen.SelectCharacter),
            [typeof(NCharacterSelectButton)]));
        assertions.True(
            "sakura_character_select_options_patch_owned_by_sakura",
            optionsPatchInfo?.Postfixes.Any(static patch =>
                patch.owner == SakuraHarmonyOwner
                && patch.PatchMethod.DeclaringType == typeof(SakuraCharacterSelectOptionsPatch)) == true);

        var patchInfo = Harmony.GetPatchInfo(AccessTools.Method(
            typeof(Creature),
            nameof(Creature.CreateVisuals),
            Type.EmptyTypes));
        assertions.True(
            "sakura_combat_art_player_visual_patch_owned_by_sakura",
            patchInfo?.Prefixes.Any(static patch => patch.owner == SakuraHarmonyOwner) == true);

        var slot = typeof(SakuraCombatArtPreference)
            .GetField("_runData", BindingFlags.NonPublic | BindingFlags.Static)
            ?.GetValue(null) as PlayerRunSavedData<SakuraCombatArtState>;
        assertions.True(
            "sakura_combat_art_per_player_slot_registered",
            slot is not null,
            "The combat_art_v1 per-player run-data slot was not registered.");

        var standardPlayer = Player.CreateForNewRun<ClassicSakura>(UnlockState.all, 101UL);
        var chibiPlayer = Player.CreateForNewRun<ClassicSakura>(UnlockState.all, 202UL);
        var runState = RunState.CreateForTest(
            players: [standardPlayer, chibiPlayer],
            seed: "SAKURA_COMBAT_ART_RUNTIME");
        slot!.Set(
            runState,
            standardPlayer.NetId,
            new SakuraCombatArtState { UseChibi = false });
        slot.Set(
            runState,
            chibiPlayer.NetId,
            new SakuraCombatArtState { UseChibi = true });

        assertions.Equal(
            "sakura_combat_art_standard_player_selection",
            false,
            SakuraCombatArtPreference.IsChibi(standardPlayer));
        assertions.Equal(
            "sakura_combat_art_chibi_player_selection",
            true,
            SakuraCombatArtPreference.IsChibi(chibiPlayer));

        return new
        {
            slot = SakuraCombatArtPreference.RunSavedDataKey,
            standard_player = standardPlayer.NetId,
            standard_use_chibi = SakuraCombatArtPreference.IsChibi(standardPlayer),
            chibi_player = chibiPlayer.NetId,
            chibi_use_chibi = SakuraCombatArtPreference.IsChibi(chibiPlayer)
        };
    }

    private static void InspectClearDressRig(RuntimeAssertionCollector assertions)
    {
        var character = ModelDb.Character<ClassicSakura>();
        var visuals = SakuraCombatVisuals.CreateSelected(character.CustomVisualsPath, false, false, false);
        var gameOverContainer = new Control();
        try
        {
            var body = visuals.GetNode<Sprite2D>("%Visuals");
            assertions.True("clear_dress_scale_and_foot",
                body.Scale.IsEqualApprox(Vector2.One * 0.25f)
                && Mathf.IsEqualApprox(body.Position.Y + 698f * body.Scale.Y, -22.56f));
            assertions.True("clear_dress_attached", SakuraStandeeIdleController.Attach(body));
            ((SceneTree)Engine.GetMainLoop()).Root.AddChild(visuals);
            var rig = body.GetNode<Node2D>($"{SakuraStandeeIdleController.NodeName}/Sakura");
            var player = rig.GetNode<AnimationPlayer>("AnimationPlayer");
            var animator = ((IModCreatureCombatAnimationStateMachineFactory)character)
                .TryCreateCombatAnimationStateMachine(visuals)
                ?? throw new InvalidOperationException("No Clear Dress state machine");
            void Tick(double seconds) => rig.Call("_process", seconds);

            var staff = rig.GetNode<Node2D>("Canvas/Staff");
            var rod = staff.GetNode<Sprite2D>("Rod");
            var farGrip = rig.GetNode<Sprite2D>("Canvas/Fingers");
            var nearGrip = rig.GetNode<Sprite2D>("Canvas/NearHand");
            bool RigidStaff()
            {
                var transform = staff.Transform;
                return transform.X.IsNormalized() && transform.Y.IsNormalized()
                    && Mathf.IsZeroApprox(transform.X.Dot(transform.Y))
                    && rod.Scale.IsEqualApprox(Vector2.One * 0.296f)
                    && rod.ToLocal(nearGrip.GlobalPosition).DistanceTo(new Vector2(588, 1750) + rod.Offset) < 0.01f
                    && staff.ToLocal(farGrip.GlobalPosition).DistanceTo(Vector2.Up * 128.37f) < 0.01f;
            }
            var liveBody = rig.GetNode<MeshInstance2D>("Canvas/Body");
            // Entry translates %Visuals by 16 px after tree entry. Check the rig
            // against its parent; the rest-to-floor transform is checked above.
            var legs = rig.GetNode<MeshInstance2D>("Canvas/Legs");
            var sole = body.ToLocal(legs.ToGlobal(new Vector2(512, 1517)));
            assertions.True("clear_dress_uniform_body", liveBody.GlobalScale.IsEqualApprox(Vector2.One * 0.25f)
                && legs.GlobalScale.IsEqualApprox(liveBody.GlobalScale)
                && sole.DistanceTo(Vector2.Down * 698f) < 0.01f, $"Scale {liveBody.GlobalScale}, sole {sole}");
            assertions.True("clear_dress_staff_grips", RigidStaff());

            assertions.True("clear_dress_idle", body.SelfModulate.A == 0 && player.CurrentAnimation == "idle_loop");
            var controller = body.GetNode<SakuraStandeeIdleController>(SakuraStandeeIdleController.NodeName);
            var face = (ShaderMaterial)liveBody.Material;
            float Iris() => face.GetShaderParameter("down").AsSingle();
            rig.Set("look_target", new Vector2(5500, 400));
            Tick(0.45);
            assertions.True("clear_dress_low_enemy", Iris() > 1f);
            body.FlipH = true;
            controller.ForceSyncFlip();
            rig.Set("look_target", new Vector2(3500, -1100));
            Tick(0.016);
            assertions.True("clear_dress_gaze_eases", Iris() > 0f);
            Tick(0.45);
            assertions.True("clear_dress_high_enemy_mirrored", Iris() < -1f);
            body.FlipH = false;
            controller.ForceSyncFlip();
            rig.Set("look_target", Vector2.Zero);
            Tick(0.6);
            assertions.True("clear_dress_gaze_neutral", Math.Abs(Iris()) < 0.5f);
            animator.SetTrigger("Attack");
            Tick(0.30);
            assertions.True("clear_dress_attack_owns_head", face.GetShaderParameter("idle_weight").AsSingle() == 0f);
            assertions.True("clear_dress_slow_windup", Math.Abs(player.CurrentAnimationPosition - 0.24) < 0.001);
            animator.SetTrigger("Attack");
            Tick(0.30);
            var tip = rod.ToGlobal(rod.Offset + new Vector2(588, 64));
            assertions.True("clear_dress_staff_contact", RigidStaff()
                && tip.DistanceTo(rig.GetNode<Node2D>("Canvas/card").GlobalPosition) < 0.05f
                && tip.DistanceTo(rig.GetNode<Node2D>("Canvas/spark").GlobalPosition) < 0.05f);
            assertions.True("clear_dress_burst_keeps_sweep",
                rig.GetNode<Node2D>("Canvas/spark").SelfModulate.A > 0
                && rig.GetNode<Sprite2D>("Canvas/card").SelfModulate.A > 0);
            Tick(0.40);
            assertions.True("clear_dress_slow_recovery", player.CurrentAnimation == "Attack");
            Tick(0.13);
            assertions.True("clear_dress_attack_recovers", player.CurrentAnimation == "idle_loop"
                && player.SpeedScale == 1f);
            animator.SetTrigger("Attack");
            Tick(0.75);
            animator.SetTrigger("Attack");
            Tick(0.12);
            assertions.True("clear_dress_recovery_can_restart", Math.Abs(player.CurrentAnimationPosition - 0.096) < 0.001);
            animator.SetTrigger("Hit");
            assertions.True("clear_dress_hit_interrupts", player.CurrentAnimation == "Hit" && player.SpeedScale == 1f);
            Tick(0.18);
            assertions.True("clear_dress_guard", RigidStaff()
                && face.GetShaderParameter("closure").AsSingle() > 0.95f
                && nearGrip.Position.Y < 560f);
            var raised = nearGrip.Position;
            animator.SetTrigger("Hit");
            Tick(0);
            assertions.True("clear_dress_guard_continues", nearGrip.Position.DistanceTo(raised) < 0.1f);
            Tick(0.03);
            assertions.True("clear_dress_repeat_hit",
                player.CurrentAnimation == "Hit" && player.CurrentAnimationPosition < 0.04);
            Tick(0.5);
            assertions.True("clear_dress_hit_recovers", player.CurrentAnimation == "idle_loop");
            animator.SetTrigger("Dead");
            Tick(0.05);
            assertions.True("clear_dress_recoil", rig.GetNode<Node2D>("Canvas").Visible);
            Tick(0.08);
            animator.SetTrigger("Hit");
            Tick(0.5);
            assertions.True("clear_dress_fallen_staff", rig.GetNode<Node2D>("Fallen/DreamStaff")
                .Scale.IsEqualApprox(Vector2.One / 3f));
            assertions.True("clear_dress_death_holds", rig.GetNode<Node2D>("Fallen").Visible
                && !rig.GetNode<Node2D>("Canvas").Visible);
            // NGameOverScreen moves the existing visuals above its backstop.
            ((SceneTree)Engine.GetMainLoop()).Root.AddChild(gameOverContainer);
            visuals.Reparent(gameOverContainer);
            assertions.True("clear_dress_game_over_only_fallen", body.SelfModulate.A == 0
                && rig.GetNode<Node2D>("Fallen").IsVisibleInTree()
                && !rig.GetNode<Node2D>("Canvas").Visible,
                $"static alpha={body.SelfModulate.A}, canvas={rig.GetNode<Node2D>("Canvas").Visible}, fallen={rig.GetNode<Node2D>("Fallen").Visible}");
            animator.SetTrigger("Revive");
            Tick(0.02);
            assertions.True("clear_dress_revives", player.CurrentAnimation == "idle_loop"
                && body.SelfModulate.A == 0 && rig.GetNode<Node2D>("Canvas").IsVisibleInTree()
                && !rig.GetNode<Node2D>("Fallen").Visible);
            animator.Dispose();
            controller.Free();
            assertions.True("clear_dress_detach_restores_static", body.SelfModulate.A == 1f);
        }
        finally
        {
            visuals.Free();
            gameOverContainer.Free();
        }
    }

    private static void InspectStandeeAnimationLifetime(RuntimeAssertionCollector assertions)
    {
        foreach (var id in new[] { FourthActFxId.WindWallShield, FourthActFxId.WindWallDeflect })
        {
            var visuals = SakuraStandeeVisuals.CreateFourthActEnemy(WindEnemyAssets.Windy, "Windy");
            try
            {
                var effect = ResourceLoader.Load<PackedScene>(FourthActFxScenes.PathFor(id)).Instantiate<Node2D>();
                visuals.GetNode<Marker2D>("%CenterPos").AddChild(effect);
                try
                {
                    ModCreatureVisualPlayback.TryPlayCue(visuals, null, "hurt");
                }
                finally
                {
                    effect.Free();
                }

                assertions.Check($"standee_hit_after_{id}_freed", () =>
                    ModCreatureVisualPlayback.TryPlayCue(visuals, null, "hurt"));
            }
            finally
            {
                visuals.Free();
            }
        }
    }

    private static object InspectFourthActMapCreation(RuntimeAssertionCollector assertions)
    {
        var fourthActSetting = SakuraModConfig.EnableFourthActBinding;
        var originalFourthActSetting = fourthActSetting.Read();
        fourthActSetting.Write(true);
        try
        {
            foreach (var mode in new[] { GameMode.Standard, GameMode.Blitz, GameMode.Dread })
            {
                var modeRun = RunState.CreateForTest(gameMode: mode,
                    players: [Player.CreateForNewRun<ClassicSakura>(UnlockState.all, 1UL)]);
                assertions.Equal($"fourth_act_entry_in_{mode}", mode == GameMode.Standard,
                    FourthActEntryRegistration.CanEnter(modeRun));
            }
        }
        finally
        {
            fourthActSetting.Write(originalFourthActSetting);
        }

        var runState = MegaCrit.Sts2.Core.Runs.RunState.CreateForTest(
            acts: [ModelDb.Act<SakuraFourthAct>()],
            seed: "SAKURA_WATER_ROUTE_RUNTIME");
        var map = runState.Act.CreateMap(runState, replaceTreasureWithElites: false);
        assertions.True("fourth_act_create_map_returns_custom_map", map is SakuraFourthActMap);
        var fourthActMap = (SakuraFourthActMap)map;
        // Wind/Water end at the dark endpoint; Fire/Earth end at the light endpoint,
        // so the map emits all four routes.
        assertions.Equal("fourth_act_complete_route_count", 4, fourthActMap.Routes.Count);

        var waterEliteCoord = fourthActMap.MerchantMapPoint.Children
            .Single(static point => point.coord.col == 2)
            .coord;
        runState.Map = new SavedActMap(SerializableActMap.FromActMap(map));
        InspectFourthActMapIcons(runState, assertions);
        assertions.True("fourth_act_water_coord_visited", runState.AddVisitedMapCoord(waterEliteCoord));
        var waterElite = SakuraFourthActEncounterDispatch.Resolve(runState, RoomType.Elite);
        assertions.True(
            "fourth_act_saved_map_dispatches_water_elite",
            waterElite is FreezeEncounter or RainEncounter,
            waterElite?.GetType().FullName ?? "No Water elite encounter resolved.");
        assertions.True(
            "fourth_act_dispatch_rejects_wrong_room_type",
            SakuraFourthActEncounterDispatch.Resolve(runState, RoomType.Boss) is null);
        InspectFourthActEndpointIcon(runState, "dark", assertions);
        return new
        {
            type = map.GetType().FullName,
            routes = fourthActMap.Routes.Count,
            water_elite = waterElite?.GetType().Name
        };
    }

    private static void InspectFourthActMapIcons(RunState runState, RuntimeAssertionCollector assertions)
    {
        var names = new[] { "windy", "watery", "firey", "earthy" };
        for (var index = 0; index < names.Length; index++)
        {
            var point = runState.Map.GetAllMapPoints()
                .Single(point => point.coord.col == index * 2 && point.coord.row == 3);
            var routeEncounter = SakuraFourthActMap.EncounterAt(FourthActRouteCatalog.Routes,
                point.coord, runState.Rng.Seed)!;
            var encounter = ModelDb.GetById<EncounterModel>(ModelDb.GetId(routeEncounter.EncounterType));
            var node = NBossMapPoint.Create(point, null!, encounter, runState);
            try
            {
                var icon = node.GetNode<TextureRect>("%PlaceholderImage");
                var outline = node.GetNode<TextureRect>("%PlaceholderOutline");
                AccessTools.Field(typeof(NBossMapPoint), "_placeholderImage").SetValue(node, icon);
                AccessTools.Field(typeof(NBossMapPoint), "_placeholderOutline").SetValue(node, outline);
                AccessTools.Method(typeof(NBossMapPoint), "RefreshColorInstantly").Invoke(node, null);
                assertions.Equal($"fourth_act_{names[index]}_map_icon",
                    $"res://SakuraMod/images/map/fourth_act/{names[index]}_icon.png", icon.Texture?.ResourcePath);
                assertions.True($"fourth_act_{names[index]}_map_outline", outline.Texture is not null);
                assertions.Equal($"fourth_act_{names[index]}_map_ink_color",
                    runState.Act.MapUntraveledColor,
                    icon.SelfModulate);
            }
            finally
            {
                node.Free();
            }
        }
        InspectFourthActEndpointIcon(runState, "light_dark", assertions);
        assertions.True("fourth_act_light_map_icon_available",
            ResourceLoader.Load<Texture2D>(FourthActEncounterAssets.LightBoss.RunHistoryIconPath!) is not null);
        assertions.True("fourth_act_light_map_outline_available",
            ResourceLoader.Load<Texture2D>(FourthActEncounterAssets.LightBoss.RunHistoryIconOutlinePath!) is not null);
    }

    private static void InspectFourthActEndpointIcon(RunState runState, string expected,
        RuntimeAssertionCollector assertions)
    {
        var node = NBossMapPoint.Create(runState.Map.BossMapPoint, null!, runState.Act.BossEncounter, runState);
        try
        {
            var icon = node.GetNode<TextureRect>("%PlaceholderImage");
            var outline = node.GetNode<TextureRect>("%PlaceholderOutline");
            AccessTools.Field(typeof(NBossMapPoint), "_placeholderImage").SetValue(node, icon);
            AccessTools.Field(typeof(NBossMapPoint), "_placeholderOutline").SetValue(node, outline);
            AccessTools.Method(typeof(NBossMapPoint), "RefreshColorInstantly").Invoke(node, null);
            assertions.Equal($"fourth_act_{expected}_endpoint_map_icon",
                $"res://SakuraMod/images/map/fourth_act/{expected}_icon.png", icon.Texture?.ResourcePath);
            assertions.True($"fourth_act_{expected}_endpoint_map_outline", outline.Texture is not null);
        }
        finally
        {
            node.Free();
        }
    }

    private static object InspectFourthActReward(RuntimeAssertionCollector assertions)
    {
        var player = Player.CreateForNewRun<ClassicSakura>(UnlockState.all, 303UL);
        var runState = RunState.CreateForTest(
            players: [player],
            acts: [ModelDb.Act<SakuraFourthAct>()],
            seed: "SAKURA_FOURTH_ACT_REWARD_RUNTIME");
        var before = player.Deck.Cards.OfType<SakuraFreeze>().Count();
        var room = new CombatRoom(ModelDb.GetById<EncounterModel>(ModelDb.GetId<FreezeEncounter>()).ToMutable(), runState);
        var ordinaryReward = new GoldReward(10, 10, player);
        List<Reward> rewards = [ordinaryReward];

        assertions.True(
            "fourth_act_reward_hook_registered",
            Hook.ModifyRewards(runState, player, rewards, room).Contains(runState.Act));
        var reward = rewards.OfType<CardReward>().Single();
        assertions.True("fourth_act_ordinary_rewards_preserved", rewards.Contains(ordinaryReward));
        assertions.Equal("fourth_act_freeze_reward_single_option", 1, reward.Cards.Count());
        assertions.True("fourth_act_freeze_reward_identity", reward.Cards.Single() is SakuraFreeze);
        assertions.True("fourth_act_freeze_reward_skippable", reward.CanSkip);
        assertions.Equal(
            "fourth_act_freeze_reward_not_added_to_deck",
            before,
            player.Deck.Cards.OfType<SakuraFreeze>().Count());

        room.MarkPreFinished();
        var savedRoom = room.ToSerializable();
        assertions.Equal("fourth_act_reward_not_stored_in_extra_rewards", 0, savedRoom.ExtraRewards.Count);
        var restoredRoom = CombatRoom.FromSerializable(savedRoom, runState);
        List<Reward> restoredRewards = [];
        Hook.ModifyRewards(runState, player, restoredRewards, restoredRoom).ToArray();
        assertions.True("fourth_act_freeze_reward_restored",
            restoredRewards.OfType<CardReward>().Single().Cards.Single() is SakuraFreeze);

        List<Reward> endpointRewards = [];
        assertions.True(
            "fourth_act_dark_reward_omitted",
            !runState.Act.TryModifyRewards(player, endpointRewards,
                new CombatRoom(ModelDb.GetById<EncounterModel>(ModelDb.GetId<DarkEncounter>()).ToMutable(), runState)));
        assertions.Equal("fourth_act_dark_rewards_empty", 0, endpointRewards.Count);
        assertions.True("fourth_act_custom_reward_sets_ignored",
            !runState.Act.TryModifyRewards(player, endpointRewards, null));

        return new
        {
            identity = SourceCardIdentity.Freeze.ToString(),
            options = reward.Cards.Count(),
            canSkip = reward.CanSkip,
            added = player.Deck.Cards.OfType<SakuraFreeze>().Count() - before
        };
    }

    private static object InspectFourthActSaveCompatibility(RuntimeAssertionCollector assertions)
    {
        var rooms = new SerializableRoomSet
        {
            EventIds = null!,
            NormalEncounterIds = null!,
            EliteEncounterIds = null!
        };
        var save = new SerializableActModel
        {
            Id = ModelDb.GetId<SakuraFourthAct>(),
            SerializableRooms = rooms
        };

        var restored = ActModel.FromSave(save);
        assertions.True("fourth_act_from_save_restores_model", restored is SakuraFourthAct);
        assertions.True("fourth_act_from_save_restores_events", rooms.EventIds is not null);
        assertions.True("fourth_act_from_save_restores_normal_encounters", rooms.NormalEncounterIds is not null);
        assertions.True("fourth_act_from_save_restores_elite_encounters", rooms.EliteEncounterIds is not null);

        var vanillaRooms = new SerializableRoomSet
        {
            EventIds = null!,
            NormalEncounterIds = null!,
            EliteEncounterIds = null!
        };
        SakuraFourthActSaveCompatibility.NormalizeFourthAct(new SerializableActModel
        {
            Id = ModelDb.GetId<Glory>(),
            SerializableRooms = vanillaRooms
        });
        assertions.True(
            "fourth_act_save_compatibility_ignores_vanilla",
            vanillaRooms.EventIds is null
            && vanillaRooms.NormalEncounterIds is null
            && vanillaRooms.EliteEncounterIds is null);

        return new
        {
            restored_type = restored.GetType().FullName,
            event_count = rooms.EventIds!.Count,
            normal_count = rooms.NormalEncounterIds!.Count,
            elite_count = rooms.EliteEncounterIds!.Count
        };
    }

    private static Dictionary<string, decimal> InspectFourthActMultiplayerScaling(
        RuntimeAssertionCollector assertions)
    {
        var method = AccessTools.Method(
            typeof(MultiplayerScalingModel),
            nameof(MultiplayerScalingModel.GetMultiplayerScaling),
            [typeof(EncounterModel), typeof(int)]);
        var patchInfo = Harmony.GetPatchInfo(method);
        assertions.True(
            "fourth_act_scaling_patch_owned_by_sakura",
            patchInfo?.Prefixes.Any(static patch => patch.owner == SakuraHarmonyOwner) == true);

        var elite = ModelDb.Encounter<FlyEncounter>();
        var boss = ModelDb.Encounter<WindyEncounter>();
        var values = new Dictionary<string, decimal>(StringComparer.Ordinal)
        {
            ["act_1_elite_two_players"] = Creature.ScaleHpForMultiplayer(100m, elite, 2, 0),
            ["act_2_elite_two_players"] = Creature.ScaleHpForMultiplayer(100m, elite, 2, 1),
            ["act_3_elite_two_players"] = Creature.ScaleHpForMultiplayer(100m, elite, 2, 2),
            ["act_3_boss_two_players"] = Creature.ScaleHpForMultiplayer(100m, boss, 2, 2),
            ["act_4_elite_two_players"] = Creature.ScaleHpForMultiplayer(100m, elite, 2, 3),
            ["act_4_boss_two_players"] = Creature.ScaleHpForMultiplayer(100m, boss, 2, 3),
            ["act_4_elite_solo"] = Creature.ScaleHpForMultiplayer(100m, elite, 1, 3)
        };

        assertions.Equal("act_1_multiplayer_hp", 220m, values["act_1_elite_two_players"]);
        assertions.Equal("act_2_multiplayer_hp", 240m, values["act_2_elite_two_players"]);
        assertions.Equal("act_3_elite_multiplayer_hp", 240m, values["act_3_elite_two_players"]);
        assertions.Equal("act_3_boss_multiplayer_hp", 260m, values["act_3_boss_two_players"]);
        assertions.Equal("act_4_elite_multiplayer_hp", 240m, values["act_4_elite_two_players"]);
        assertions.Equal("act_4_boss_multiplayer_hp", 260m, values["act_4_boss_two_players"]);
        assertions.Equal("act_4_solo_hp", 100m, values["act_4_elite_solo"]);
        return values;
    }

    private static Dictionary<string, string[]> InspectWindEncounterScenes(RuntimeAssertionCollector assertions)
    {
        var scenes = new Dictionary<string, string[]>(StringComparer.Ordinal);
        Inspect<FlyEncounter>("fly", ["CENTER"]);
        Inspect<IllusionEncounter>("illusion", ["LEFT", "CENTER", "RIGHT"]);
        Inspect<WindyEncounter>("windy", ["ATTENDANT", "BOSS"]);
        return scenes;

        void Inspect<TEncounter>(string name, string[] expectedSlots)
            where TEncounter : FourthActEncounterTemplate
        {
            var encounter = ModelDb.Encounter<TEncounter>();
            assertions.True($"wind_{name}_has_scene", encounter.HasScene);
            assertions.True(
                $"wind_{name}_declared_slots",
                expectedSlots.SequenceEqual(encounter.Slots),
                $"Expected [{string.Join(", ", expectedSlots)}], found [{string.Join(", ", encounter.Slots)}].");

            Control? scene = null;
            try
            {
                scene = encounter.CreateScene();
                var actualSlots = scene.GetChildren()
                    .OfType<Marker2D>()
                    .Select(static marker => marker.Name.ToString())
                    .ToArray();
                assertions.True(
                    $"wind_{name}_runtime_slots",
                    expectedSlots.SequenceEqual(actualSlots),
                    $"Expected [{string.Join(", ", expectedSlots)}], found [{string.Join(", ", actualSlots)}].");
                scenes[name] = actualSlots;
            }
            finally
            {
                scene?.Dispose();
            }
        }
    }

    private static Dictionary<string, string[]> InspectWindEncounterBackgrounds(
        RuntimeAssertionCollector assertions)
    {
        var mainScene = ResourceLoader.Load<PackedScene>(FourthActCombatBackgrounds.MainScenePath);
        assertions.True("wind_background_main_scene_loaded", mainScene is not null);
        using var mainSceneInstance = mainScene?.Instantiate();
        assertions.True(
            "wind_background_main_scene_type",
            mainSceneInstance is NCombatBackground,
            mainSceneInstance?.GetType().FullName ?? "Scene instantiation returned null.");

        var prepare = AccessTools.Method(
            typeof(ModEncounterTemplate),
            "PrepareProgrammaticCombatBackground");
        var consume = AccessTools.Method(
            typeof(ModEncounterTemplate),
            "ConsumeProgrammaticCombatBackgroundSlot");
        assertions.True("wind_background_prepare_method_resolved", prepare is not null);
        assertions.True("wind_background_consume_method_resolved", consume is not null);

        var snapshots = new Dictionary<string, string[]>(StringComparer.Ordinal);
        Inspect(ModelDb.Encounter<FlyEncounter>(), "fly");
        Inspect(ModelDb.Encounter<IllusionEncounter>(), "illusion");
        Inspect(ModelDb.Encounter<WindyEncounter>(), "windy");
        return snapshots;

        void Inspect(ModEncounterTemplate encounter, string name)
        {
            prepare!.Invoke(encounter, [ModelDb.Act<SakuraFourthAct>(), new Rng(0x53414B55u)]);
            var assets = consume!.Invoke(encounter, null) as BackgroundAssets;
            assertions.True($"wind_{name}_background_prepared", assets is not null);
            assertions.Equal(
                $"wind_{name}_background_scene",
                FourthActCombatBackgrounds.MainScenePath,
                assets?.BackgroundScenePath);
            assertions.True(
                $"wind_{name}_background_layers",
                assets?.BgLayers.SequenceEqual(FourthActCombatBackgrounds.WindRooftopLayers) == true,
                assets is null ? "No background assets." : string.Join(", ", assets.BgLayers));
            assertions.Equal<string?>($"wind_{name}_background_foreground", null, assets?.FgLayer);
            snapshots[name] = assets?.AssetPaths.ToArray() ?? [];
        }
    }

    private static Dictionary<string, string[]> InspectWaterEncounterBackgrounds(
        RuntimeAssertionCollector assertions)
    {
        var prepare = AccessTools.Method(
            typeof(ModEncounterTemplate),
            "PrepareProgrammaticCombatBackground");
        var consume = AccessTools.Method(
            typeof(ModEncounterTemplate),
            "ConsumeProgrammaticCombatBackgroundSlot");
        assertions.True("water_background_prepare_method_resolved", prepare is not null);
        assertions.True("water_background_consume_method_resolved", consume is not null);

        var snapshots = new Dictionary<string, string[]>(StringComparer.Ordinal);
        Inspect(ModelDb.Encounter<FreezeEncounter>(), "freeze");
        Inspect(ModelDb.Encounter<RainEncounter>(), "rain");
        Inspect(ModelDb.Encounter<WateryEncounter>(), "watery");
        return snapshots;

        void Inspect(ModEncounterTemplate encounter, string name)
        {
            prepare!.Invoke(encounter, [ModelDb.Act<SakuraFourthAct>(), new Rng(0x57415452u)]);
            var assets = consume!.Invoke(encounter, null) as BackgroundAssets;
            assertions.True($"water_{name}_background_prepared", assets is not null);
            assertions.Equal(
                $"water_{name}_background_scene",
                FourthActCombatBackgrounds.MainScenePath,
                assets?.BackgroundScenePath);
            assertions.True(
                $"water_{name}_background_layers",
                assets?.BgLayers.SequenceEqual(FourthActCombatBackgrounds.WaterAquariumLayers) == true,
                assets is null ? "No background assets." : string.Join(", ", assets.BgLayers));
            assertions.Equal<string?>($"water_{name}_background_foreground", null, assets?.FgLayer);
            snapshots[name] = assets?.AssetPaths.ToArray() ?? [];
        }
    }

    private static string[] InspectDarkEncounterScene(RuntimeAssertionCollector assertions)
    {
        var encounter = ModelDb.Encounter<DarkEncounter>();
        assertions.True("dark_has_scene", encounter.HasScene);
        assertions.True(
            "dark_declared_slots",
            encounter.Slots.SequenceEqual(["BOSS"]),
            $"Expected [BOSS], found [{string.Join(", ", encounter.Slots)}].");

        var prepare = AccessTools.Method(
            typeof(ModEncounterTemplate),
            "PrepareProgrammaticCombatBackground");
        var consume = AccessTools.Method(
            typeof(ModEncounterTemplate),
            "ConsumeProgrammaticCombatBackgroundSlot");
        assertions.True("dark_background_prepare_method_resolved", prepare is not null);
        assertions.True("dark_background_consume_method_resolved", consume is not null);
        prepare!.Invoke(encounter, [ModelDb.Act<SakuraFourthAct>(), new Rng(0x4441524Bu)]);
        var assets = consume!.Invoke(encounter, null) as BackgroundAssets;
        assertions.True("dark_background_prepared", assets is not null);
        assertions.Equal(
            "dark_background_scene",
            FourthActCombatBackgrounds.MainScenePath,
            assets?.BackgroundScenePath);
        assertions.True(
            "dark_background_layers",
            assets?.BgLayers.SequenceEqual(FourthActCombatBackgrounds.DarkShrineLayers) == true,
            assets is null ? "No background assets." : string.Join(", ", assets.BgLayers));
        assertions.Equal<string?>("dark_background_foreground", null, assets?.FgLayer);

        Control? scene = null;
        try
        {
            scene = encounter.CreateScene();
            var actualSlots = scene.GetChildren()
                .OfType<Marker2D>()
                .Select(static marker => marker.Name.ToString())
                .ToArray();
            assertions.True(
                "dark_runtime_slots",
                actualSlots.SequenceEqual(["BOSS"]),
                $"Expected [BOSS], found [{string.Join(", ", actualSlots)}].");
            return actualSlots;
        }
        finally
        {
            scene?.Dispose();
        }
    }

    private static string[] InspectLibraEncounterScene(RuntimeAssertionCollector assertions)
    {
        var encounter = ModelDb.Encounter<LibraEncounter>();
        assertions.True("libra_has_scene", encounter.HasScene);
        assertions.True("libra_declared_slots", encounter.Slots.SequenceEqual(["LEFT", "RIGHT"]));

        Control? scene = null;
        try
        {
            scene = encounter.CreateScene();
            var actualSlots = scene.GetChildren()
                .OfType<Marker2D>()
                .Select(static marker => marker.Name.ToString())
                .ToArray();
            assertions.True("libra_runtime_slots", actualSlots.SequenceEqual(["LEFT", "RIGHT"]));
            assertions.True(
                "libra_visual_controller_present",
                scene.GetNodeOrNull("SakuraLibraVisualController") is not null);
            assertions.Equal("libra_scene_width", 1920f, scene.CustomMinimumSize.X);
            assertions.Equal("libra_scene_height", 1080f, scene.CustomMinimumSize.Y);
            return actualSlots;
        }
        finally
        {
            scene?.Dispose();
        }
    }

    private static (int PatchedMethodCount, int PatchCount, int DuplicateCount) InspectSakuraPatches()
    {
        var entries = new List<string>();
        var patchedMethods = 0;
        foreach (var method in Harmony.GetAllPatchedMethods())
        {
            var info = Harmony.GetPatchInfo(method);
            if (info is null || !info.Owners.Contains(SakuraHarmonyOwner))
            {
                continue;
            }

            patchedMethods++;
            Add(entries, method, "prefix", info.Prefixes);
            Add(entries, method, "postfix", info.Postfixes);
            Add(entries, method, "transpiler", info.Transpilers);
            Add(entries, method, "finalizer", info.Finalizers);
        }

        var duplicateCount = entries.GroupBy(value => value, StringComparer.Ordinal).Sum(group => Math.Max(0, group.Count() - 1));
        return (patchedMethods, entries.Count, duplicateCount);

        static void Add(List<string> target, MethodBase original, string kind, IEnumerable<Patch> patches)
        {
            foreach (var patch in patches.Where(patch => patch.owner == SakuraHarmonyOwner))
            {
                target.Add($"{original.Module.ModuleVersionId}:{original.MetadataToken}:{kind}:" +
                           $"{patch.PatchMethod.Module.ModuleVersionId}:{patch.PatchMethod.MetadataToken}");
            }
        }
    }

    private static void InspectTomoyoAncientAvailability(RuntimeAssertionCollector assertions)
    {
        var method = AccessTools.Method(
            typeof(Hive),
            nameof(Hive.GetUnlockedAncients),
            [typeof(UnlockState)]);
        var patchInfo = Harmony.GetPatchInfo(method);
        var availabilityPatch = patchInfo?.Postfixes.SingleOrDefault(static patch =>
            patch.owner == SakuraHarmonyOwner
            && patch.PatchMethod.DeclaringType == typeof(TomoyoAncientAvailabilityPatch));
        assertions.True(
            "tomoyo_ancient_availability_patch_owned_by_sakura",
            availabilityPatch is not null);
        assertions.Equal(
            "tomoyo_ancient_availability_patch_runs_after_ritsulib",
            Priority.Last,
            availabilityPatch?.priority);

        var tomoyo = ModelDb.AncientEvent<ClassicTomoyoAncientCostumes>();
        var orobas = ModelDb.AncientEvent<Orobas>();
        AncientEventModel[] candidates = [orobas, tomoyo];
        var sakuraRun = RunState.CreateForTest(
            players: [Player.CreateForNewRun<ClassicSakura>(UnlockState.all, 303UL)],
            seed: "TOMOYO_SAKURA_RUNTIME");
        var regentRun = RunState.CreateForTest(
            players: [Player.CreateForNewRun<Regent>(UnlockState.all, 404UL)],
            seed: "TOMOYO_REGENT_RUNTIME");

        assertions.Equal(
            "tomoyo_ancient_available_for_sakura",
            1,
            TomoyoAncientAvailability.FilterForRun(candidates, sakuraRun).Count(static ancient =>
                ancient is ClassicTomoyoAncientCostumes));
        var regentCandidates = TomoyoAncientAvailability.FilterForRun(candidates, regentRun).ToArray();
        assertions.Equal(
            "tomoyo_ancient_unavailable_for_regent",
            0,
            regentCandidates.Count(static ancient => ancient is ClassicTomoyoAncientCostumes));
        assertions.Equal(
            "tomoyo_filter_preserves_other_ancients",
            1,
            regentCandidates.Count(static ancient => ancient is Orobas));
    }

    private static Dictionary<string, Dictionary<string, string>> InspectLocalization(RuntimeAssertionCollector assertions)
    {
        var originalLanguage = LocManager.Instance.Language;
        var snapshot = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
        try
        {
            foreach (var language in new[] { "eng", "zhs" })
            {
                LocManager.Instance.SetLanguage(language);
                var values = new Dictionary<string, string>(StringComparer.Ordinal);
                var localizationKeys = new (string Table, string Key)[]
                {
                             ("settings_ui", SakuraModConfig.VoiceTitleKey),
                             ("settings_ui", SakuraModConfig.VoiceDescriptionKey),
                             ("settings_ui", SakuraCharacterSelectOptionsPatch.CombatArtLabelKey),
                             ("settings_ui", SakuraCharacterSelectOptionsPatch.StandardKey),
                             ("settings_ui", SakuraCharacterSelectOptionsPatch.ChibiKey),
                             ("settings_ui", SakuraCharacterSelectOptionsPatch.CardBgmLabelKey),
                             ("settings_ui", SakuraCharacterSelectOptionsPatch.CardVfxLabelKey),
                             ("settings_ui", SakuraCharacterSelectOptionsPatch.VoiceOnKey),
                             ("settings_ui", SakuraCharacterSelectOptionsPatch.VoiceOffKey),
                             ("characters", "SAKURA_MOD_CHARACTER_CLASSIC_SAKURA.title"),
                             ("acts", "SAKURA_MOD_ACT_SAKURA_FOURTH_ACT.title"),
                             ("cards", "SAKURA_MOD_CARD_CLOW_SWORD.title"),
                             ("cards", "SAKURA_MOD_CARD_GROWING_MAGIC.title"),
                             ("cards", "SAKURA_MOD_CARD_ANOTHER_ME.title"),
                             ("relics", "SAKURA_MOD_RELIC_CLASSIC_SEALED_WAND_RELIC.title"),
                             ("powers", "SAKURA_MOD_POWER_CLASSIC_FIREY_POWER.title"),
                             ("powers", "SAKURA_MOD_POWER_ANOTHER_ME_POWER.title"),
                             ("powers", "SAKURA_MOD_POWER_ILLUSION_IDENTITY_POWER.title"),
                             ("powers", "SAKURA_MOD_POWER_WIND_BIND_POWER.title"),
                             ("powers", "SAKURA_MOD_POWER_WIND_WALL_POWER.title"),
                             ("cards", "SAKURA_MOD_CARD_MICRO_LIGHT.title"),
                             ("monsters", "SAKURA_MOD_MONSTER_DARK_MONSTER.name"),
                             ("powers", "SAKURA_MOD_POWER_DARKNESS_POWER.title"),
                             ("afflictions", "SAKURA_MOD_AFFLICTION_BURIED_AFFLICTION.title"),
                             ("afflictions", "SAKURA_MOD_AFFLICTION_FROZEN_AFFLICTION.title"),
                             ("afflictions", "SAKURA_MOD_AFFLICTION_SLEEPING_AFFLICTION.title")
                };
                foreach (var (table, key) in localizationKeys.Concat(
                             FourthActRouteCatalog.MonsterTypes.Select(static type =>
                                 ("monsters", $"{ModelDb.GetId(type).Entry}.name"))))
                {
                    var exists = LocString.Exists(table, key);
                    assertions.True($"localization_{language}_{table}_{key}_exists", exists);
                    if (!exists)
                    {
                        continue;
                    }

                    var value = new LocString(table, key).GetFormattedText();
                    var usable = !string.IsNullOrWhiteSpace(value)
                        && !value.Contains("MISSING", StringComparison.OrdinalIgnoreCase)
                        && !string.Equals(value, key, StringComparison.Ordinal);
                    assertions.True($"localization_{language}_{table}_{key}_usable", usable, value);
                    values[$"{table}/{key}"] = value;
                }

                snapshot[language] = values;
            }
        }
        finally
        {
            LocManager.Instance.SetLanguage(originalLanguage);
        }

        return snapshot;
    }

    private static Dictionary<string, string> InspectResources(RuntimeAssertionCollector assertions)
    {
        var resources = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["combat_scene"] = "res://SakuraMod/scenes/combat/sakura_element_state_hud.tscn",
            ["magic_charge_scene"] = SakuraMagicChargeHud.ScenePath,
            ["spell_turn_scene"] = SpellTurnTransformationVfx.ScenePath,
            ["aqua_phoenix_scene"] = AquaPhoenixVfx.ScenePath,
            ["aqua_phoenix_shader"] = AquaPhoenixVfx.ShaderPath,
            ["shade_ground_dragon_scene"] = ShadeGroundDragonVfx.ScenePath,
            ["shade_ground_dragon_shader"] = ShadeGroundDragonVfx.ShaderPath,
            ["character_scene"] = "res://SakuraMod/scenes/screens/char_select/sakura_character_select_background.tscn",
            ["rest_site_scene"] = "res://SakuraMod/scenes/rest_site/sakura_rest_site_character.tscn",
            ["texture"] = "res://SakuraMod/images/relics/sealed_wand.png",
            ["rest_site_sakura_open"] = "res://SakuraMod/images/charui/rest_site/sakura_open.png",
            ["rest_site_sakura_closed"] = "res://SakuraMod/images/charui/rest_site/sakura_closed.png",
            ["rest_site_kero"] = "res://SakuraMod/images/charui/rest_site/kero_sleeping.png",
            ["kero_combat_companion"] = SakuraKeroCombatCompanion.TexturePath,
            ["rest_site_staff"] = "res://SakuraMod/images/charui/rest_site/sakura_staff.png",
            ["spell_turn_texture"] = SpellTurnTransformationVfx.LuminPath,
            ["growing_magic_portrait"] = "res://SakuraMod/images/card_portraits/ancient/growing_magic.png",
            ["another_me_portrait"] = "res://SakuraMod/images/card_portraits/ancient/another_me.png",
            ["another_me_power_icon"] = "res://SakuraMod/images/powers/another_me.png",
            ["spell_turn_audio"] = SpellTurnTransformationVfx.TurnAudioPath,
            ["dark_standee"] = DarkEnemyAssets.Standee,
            ["dark_action"] = DarkEnemyAssets.Action,
            ["buried_affliction_overlay"] = BuriedAffliction.OverlayScenePath,
            ["frozen_affliction_overlay"] = FrozenAffliction.OverlayScenePath,
            ["sleeping_affliction_overlay"] = SleepingAffliction.OverlayScenePath,
            ["micro_light_portrait"] = "res://SakuraMod/images/cards/clear_cards/MICRO_LIGHT.png",
            ["dark_shrine_layer"] = FourthActCombatBackgrounds.DarkShrineLayerPath,
            ["eclipse_petal"] = FourthActCombatBackgrounds.EclipsePetalTexturePath,
            ["eclipse_shader"] = FourthActCombatBackgrounds.EclipseShaderPath
        };
        var modDirectory = Path.GetDirectoryName(typeof(MainFile).Assembly.Location)!;
        var externalAudio = new[] { AnotherMeBgmPlayback.RelativePath, SpellTurnBgmPlayback.RelativePath }
            .Concat(SpellReleaseBgmPlayback.RelativePaths)
            .Concat(SakuraVoiceLines.All.Select(static line => line.RelativePath));
        foreach (var relativePath in externalAudio)
        {
            var name = relativePath.Replace('/', '_');
            var path = Path.Combine(modDirectory, relativePath.Replace('/', Path.DirectorySeparatorChar));
            assertions.True($"external_audio_{name}_exists", File.Exists(path), path);
            using var stream = AudioStreamOggVorbis.LoadFromFile(path);
            assertions.True($"external_audio_{name}_duration", stream is not null && stream.GetLength() > 0d, path);
            assertions.True($"external_audio_{name}_not_packed",
                !ResourceLoader.Exists($"{MainFile.ResPath}/{relativePath}"), relativePath);
        }
        for (var index = 0; index < WindEnemyAssets.All.Count; index++)
            resources[$"wind_enemy_{index}"] = WindEnemyAssets.All[index];
        for (var index = 0; index < LibraEnemyAssets.All.Count; index++)
            resources[$"libra_enemy_{index}"] = LibraEnemyAssets.All[index];

        var windyAssets = ModelDb.Encounter<WindyEncounter>().AssetProfile;
        for (var index = 0; index < windyAssets.MapNodeAssetPaths!.Length; index++)
            resources[$"windy_map_node_{index}"] = windyAssets.MapNodeAssetPaths[index];
        resources["windy_run_history"] = windyAssets.RunHistoryIconPath!;
        resources["windy_run_history_outline"] = windyAssets.RunHistoryIconOutlinePath!;
        var darkAssets = ModelDb.Encounter<DarkEncounter>().AssetProfile;
        for (var index = 0; index < darkAssets.MapNodeAssetPaths!.Length; index++)
            resources[$"dark_map_node_{index}"] = darkAssets.MapNodeAssetPaths[index];
        resources["dark_run_history"] = darkAssets.RunHistoryIconPath!;
        resources["dark_run_history_outline"] = darkAssets.RunHistoryIconOutlinePath!;

        foreach (var (name, path) in resources)
        {
            assertions.True($"resource_{name}_exists", ResourceLoader.Exists(path), path);
            Godot.Resource? resource = null;
            try
            {
                resource = ResourceLoader.Load(path);
                assertions.True($"resource_{name}_loads", resource is not null, path);
            }
            finally
            {
                resource?.Dispose();
            }
        }

        var spellTurnScene = ResourceLoader.Load<PackedScene>(SpellTurnTransformationVfx.ScenePath);
        Control? classicTurnRoot = null;
        try
        {
            classicTurnRoot = spellTurnScene?.Instantiate<Control>();
            var mist = classicTurnRoot?.GetNodeOrNull<TextureRect>("%Mist");
            assertions.Equal<TextureRect.StretchModeEnum?>(
                "spell_turn_mist_keeps_native_silhouette_size",
                TextureRect.StretchModeEnum.KeepCentered,
                mist?.StretchMode);
        }
        finally
        {
            classicTurnRoot?.Dispose();
            spellTurnScene?.Dispose();
        }

        var aquaScene = ResourceLoader.Load<PackedScene>(AquaPhoenixVfx.ScenePath);
        Node2D? aquaRoot = null;
        Node2D? firstSplash = null;
        Node2D? secondSplash = null;
        try
        {
            aquaRoot = aquaScene?.Instantiate<Node2D>();
            assertions.True("aqua_phoenix_scene_instantiates", aquaRoot is not null, AquaPhoenixVfx.ScenePath);
            assertions.True(
                "aqua_phoenix_stable_back_buffer",
                aquaRoot?.GetNodeOrNull<BackBufferCopy>("StableCombatFrame")?.CopyMode
                    == BackBufferCopy.CopyModeEnum.Viewport);
            assertions.True(
                "aqua_phoenix_layers_are_scene_authored",
                aquaRoot?.GetNodeOrNull<Sprite2D>("Rear/Vortex")?.Texture is not null
                && aquaRoot.GetNodeOrNull<Sprite2D>("Wave")?.Texture is not null
                && aquaRoot.GetNodeOrNull<Sprite2D>("Rear/Bird")?.Texture is not null
                && aquaRoot.GetNodeOrNull<Sprite2D>("Splashes/RimeTemplate")?.Texture is not null
                && aquaRoot.GetNodeOrNull<ColorRect>("Reflection")?.Material is ShaderMaterial
                && aquaRoot.GetNodeOrNull<Node2D>("Ice") is not null);
            assertions.True(
                "aqua_water_sphere_is_retired",
                !ResourceLoader.Exists("res://SakuraMod/scenes/combat/card_vfx/aqua_water_sphere_vfx.tscn")
                && aquaRoot?.GetNodeOrNull<Node2D>("Spheres") is null);

            var template = aquaRoot?.GetNodeOrNull<Node2D>("Splashes/SplashTemplate");
            firstSplash = template?.Duplicate() as Node2D;
            secondSplash = template?.Duplicate() as Node2D;
            var firstBody = firstSplash as Sprite2D;
            var secondBody = secondSplash as Sprite2D;
            if (firstBody?.Material is ShaderMaterial firstSource)
                firstBody.Material = (ShaderMaterial)firstSource.Duplicate();
            if (secondBody?.Material is ShaderMaterial secondSource)
                secondBody.Material = (ShaderMaterial)secondSource.Duplicate();
            var firstMaterial = firstBody?.Material as ShaderMaterial;
            var secondMaterial = secondBody?.Material as ShaderMaterial;
            assertions.True(
                "aqua_splash_materials_are_independent",
                firstMaterial is not null
                && secondMaterial is not null
                && !ReferenceEquals(firstMaterial, secondMaterial));
            firstMaterial?.SetShaderParameter("beat", 1f);
            assertions.Equal(
                "aqua_splash_beat_parameter_is_independent",
                0f,
                secondMaterial?.GetShaderParameter("beat").AsSingle() ?? -1f);
        }
        finally
        {
            firstSplash?.Free();
            secondSplash?.Free();
            aquaRoot?.Free();
            aquaScene?.Dispose();
        }

        var shadeScene = ResourceLoader.Load<PackedScene>(ShadeGroundDragonVfx.ScenePath);
        Node2D? shadeRoot = null;
        try
        {
            shadeRoot = shadeScene?.Instantiate<Node2D>();
            assertions.True("shade_ground_dragon_scene_instantiates", shadeRoot is not null, ShadeGroundDragonVfx.ScenePath);
            var maskViewport = shadeRoot?.GetNodeOrNull<SubViewport>("MaskViewport");
            assertions.True(
                "shade_ground_dragon_mask_viewport_idles_transparent",
                maskViewport is { TransparentBg: true }
                && maskViewport.RenderTargetUpdateMode == SubViewport.UpdateMode.Disabled);
            var composite = shadeRoot?.GetNodeOrNull<Sprite2D>("Composite");
            assertions.True(
                "shade_ground_dragon_composite_ships_hidden",
                composite is { Visible: false, Material: ShaderMaterial material }
                && material.GetShaderParameter("opacity").AsSingle() == 0f);
        }
        finally
        {
            shadeRoot?.Free();
            shadeScene?.Dispose();
        }

        var magicChargeScene = ResourceLoader.Load<PackedScene>(SakuraMagicChargeHud.ScenePath);
        Control? magicChargeRoot = null;
        try
        {
            magicChargeRoot = magicChargeScene?.Instantiate<Control>();
            assertions.True(
                "magic_charge_scene_instantiates",
                magicChargeRoot is not null,
                SakuraMagicChargeHud.ScenePath);
            assertions.Equal("magic_charge_root_size", new Vector2(128f, 128f), magicChargeRoot?.Size ?? Vector2.Zero);
            assertions.Equal("magic_charge_root_scale", new Vector2(0.8f, 0.8f), magicChargeRoot?.Scale ?? Vector2.Zero);
            assertions.True("magic_charge_glow_node", magicChargeRoot?.GetNodeOrNull<TextureRect>("%Glow") is not null);
            assertions.True("magic_charge_emblem_node", magicChargeRoot?.GetNodeOrNull<TextureRect>("%Emblem") is not null);
            var chargeLiquid = magicChargeRoot?.GetNodeOrNull<TextureRect>("%ChargeLiquid");
            assertions.True("magic_charge_liquid_node", chargeLiquid is not null);
            assertions.True("magic_charge_liquid_texture", chargeLiquid?.Texture is not null);
            assertions.True("magic_charge_liquid_material", chargeLiquid?.Material is ShaderMaterial);
            assertions.Equal(
                "magic_charge_liquid_default_fill",
                0f,
                (chargeLiquid?.Material as ShaderMaterial)?.GetShaderParameter("fill_ratio").AsSingle() ?? -1f);
            assertions.True("magic_charge_amount_node", magicChargeRoot?.GetNodeOrNull<Label>("%Amount") is not null);
        }
        finally
        {
            magicChargeRoot?.Dispose();
            magicChargeScene?.Dispose();
        }

        var darkStageScene = ResourceLoader.Load<PackedScene>(FourthActCombatBackgrounds.DarkShrineLayerPath);
        Control? darkStageRoot = null;
        Control? secondDarkStageRoot = null;
        try
        {
            darkStageRoot = darkStageScene?.Instantiate<Control>();
            var overlay = darkStageRoot?.FindChild(
                FourthActCombatBackgrounds.EternalNightOverlayNodeName,
                recursive: true,
                owned: false) as TextureRect;
            var material = overlay?.Material as ShaderMaterial;
            assertions.True("dark_night_scene_instantiates", darkStageRoot is not null);
            assertions.True("dark_night_overlay_node", overlay is not null);
            assertions.True("dark_night_overlay_material", material is not null);
            assertions.True("dark_shrine_starts_visible", overlay?.Visible == true);
            assertions.Equal("dark_shrine_width", 2708, overlay?.Texture?.GetWidth() ?? -1);
            assertions.Equal("dark_shrine_height", 1328, overlay?.Texture?.GetHeight() ?? -1);
            foreach (var parameter in new[] { "night_2", "night_3", "night_4", "night_5", "sky", "moon" })
            {
                var texture = material?.GetShaderParameter(parameter).AsGodotObject() as Texture2D;
                assertions.Equal("dark_shrine_" + parameter + "_width", 2708, texture?.GetWidth() ?? -1);
                assertions.Equal("dark_shrine_" + parameter + "_height", 1328, texture?.GetHeight() ?? -1);
            }
            assertions.Equal(
                "dark_night_default_progress",
                0f,
                material?.GetShaderParameter(FourthActCombatBackgrounds.EternalNightProgressParameterName).AsSingle() ?? -1f);
            material?.SetShaderParameter(FourthActCombatBackgrounds.EternalNightProgressParameterName, 5f);

            secondDarkStageRoot = darkStageScene?.Instantiate<Control>();
            var secondOverlay = secondDarkStageRoot?.FindChild(
                FourthActCombatBackgrounds.EternalNightOverlayNodeName,
                recursive: true,
                owned: false) as TextureRect;
            assertions.Equal(
                "dark_night_scene_material_is_local",
                0f,
                (secondOverlay?.Material as ShaderMaterial)?
                    .GetShaderParameter(FourthActCombatBackgrounds.EternalNightProgressParameterName).AsSingle() ?? -1f);
        }
        finally
        {
            darkStageRoot?.Dispose();
            secondDarkStageRoot?.Dispose();
            darkStageScene?.Dispose();
        }

        NRestSiteCharacter? restSiteCharacter = null;
        try
        {
            const string restSiteScenePath =
                "res://SakuraMod/scenes/rest_site/sakura_rest_site_character.tscn";
            restSiteCharacter = RitsuGodotNodeFactories.CreateFromScenePath<NRestSiteCharacter>(restSiteScenePath);
            assertions.True("rest_site_scene_converts", restSiteCharacter is not null, restSiteScenePath);
            assertions.True(
                "rest_site_control_root",
                restSiteCharacter?.GetNodeOrNull<Control>("ControlRoot") is not null);
            assertions.True(
                "rest_site_hitbox",
                restSiteCharacter?.GetNodeOrNull<Control>("%Hitbox") is not null);
            assertions.True(
                "rest_site_thought_bubble_anchors",
                restSiteCharacter?.GetNodeOrNull<Control>("%ThoughtBubbleLeft") is not null
                && restSiteCharacter.GetNodeOrNull<Control>("%ThoughtBubbleRight") is not null);
            assertions.True(
                "rest_site_animation_layers",
                restSiteCharacter?.GetNodeOrNull<Sprite2D>("ControlRoot/Visuals/SakuraRoot/SakuraOpen")?.Texture is not null
                && restSiteCharacter.GetNodeOrNull<Sprite2D>("ControlRoot/Visuals/SakuraRoot/SakuraClosed")?.Texture is not null
                && restSiteCharacter.GetNodeOrNull<Sprite2D>("ControlRoot/Visuals/StaffRoot/Staff")?.Texture is not null
                && restSiteCharacter.GetNodeOrNull<Sprite2D>("ControlRoot/Visuals/KeroRoot/Kero")?.Texture is not null);
            var animationPlayer = restSiteCharacter?.GetNodeOrNull<AnimationPlayer>("ControlRoot/AnimationPlayer");
            assertions.True(
                "rest_site_animation_player",
                animationPlayer?.HasAnimation("rest_idle") == true);
            assertions.True(
                "rest_site_selection_reticle",
                restSiteCharacter?.FindChild("*Reticle*", recursive: true, owned: false) is not null);
        }
        finally
        {
            restSiteCharacter?.Dispose();
        }

        assertions.Equal(
            "runtime_test_resource_namespace_absent",
            false,
            ResourceLoader.Exists("res://SakuraMod.RuntimeTests/fixture.tscn"));
        assertions.Equal(
            "tests_resource_namespace_absent",
            false,
            ResourceLoader.Exists("res://tests/SakuraMod.RuntimeTests/fixture.tscn"));
        InspectSharedCelResourceRecovery(assertions);
        InspectCardPoolFrameMaterial(assertions);
        return resources;
    }

    private static void InspectCardPoolFrameMaterial(RuntimeAssertionCollector assertions)
    {
        var cardPool = ModelDb.CardPool<ClassicSakuraCardPool>();
        var frameMaterial = cardPool.FrameMaterial as ShaderMaterial;
        assertions.True(
            "classic_sakura_card_pool_frame_material_is_valid_shader",
            frameMaterial is not null
            && GodotObject.IsInstanceValid(frameMaterial)
            && frameMaterial.Shader is not null
            && GodotObject.IsInstanceValid(frameMaterial.Shader),
            cardPool.FrameMaterial?.GetType().Name);

        if (frameMaterial is null)
            return;

        var hue = frameMaterial.GetShaderParameter("h").AsSingle();
        var saturation = frameMaterial.GetShaderParameter("s").AsSingle();
        var value = frameMaterial.GetShaderParameter("v").AsSingle();
        assertions.True(
            "classic_sakura_card_pool_frame_material_not_colorless",
            saturation > 0.1f,
            $"h={hue}, s={saturation}, v={value}");
        assertions.True(
            "classic_sakura_card_pool_frame_material_hsv_values",
            Mathf.IsEqualApprox(hue, 0.95f)
            && Mathf.IsEqualApprox(saturation, 0.58f)
            && Mathf.IsEqualApprox(value, 1.35f),
            $"h={hue}, s={saturation}, v={value}");
    }

    private static void InspectSharedCelResourceRecovery(RuntimeAssertionCollector assertions)
    {
        var first = SakuraMagicCirclePresenter.LoadResources();
        assertions.True(
            "shared_cel_resources_initially_valid",
            GodotObject.IsInstanceValid(first.Shader)
            && GodotObject.IsInstanceValid(first.Ink)
            && GodotObject.IsInstanceValid(first.Knockout));

        first.Shader.Dispose();
        first.Ink.Dispose();
        first.Knockout.Dispose();
        assertions.True(
            "shared_cel_resources_disposed",
            !GodotObject.IsInstanceValid(first.Shader)
            && !GodotObject.IsInstanceValid(first.Ink)
            && !GodotObject.IsInstanceValid(first.Knockout));

        var recovered = SakuraMagicCirclePresenter.LoadResources();
        assertions.True(
            "shared_cel_resources_recovered",
            GodotObject.IsInstanceValid(recovered.Shader)
            && GodotObject.IsInstanceValid(recovered.Ink)
            && GodotObject.IsInstanceValid(recovered.Knockout));
        assertions.True(
            "shared_cel_resources_replace_disposed_instances",
            !ReferenceEquals(first.Shader, recovered.Shader)
            && !ReferenceEquals(first.Ink, recovered.Ink)
            && !ReferenceEquals(first.Knockout, recovered.Knockout));
    }

    private static Dictionary<string, string> InspectSettings(RuntimeAssertionCollector assertions)
    {
        var page = RitsuLibFramework.GetRegisteredModSettings().SingleOrDefault(candidate =>
            candidate.ModId == MainFile.ModId && candidate.Id == SakuraModConfig.PageId);
        assertions.True("settings_sakura_page_registered", page is not null, SakuraModConfig.PageId);

        var section = page?.Sections.SingleOrDefault(candidate => candidate.Id == SakuraModConfig.SectionId);
        assertions.True("settings_sakura_audio_section_registered", section is not null, SakuraModConfig.SectionId);

        var toggle = section?.Entries.OfType<ToggleModSettingsEntryDefinition>().SingleOrDefault(candidate =>
            candidate.Id == SakuraModConfig.VoiceToggleId);
        assertions.True("settings_sakura_voice_toggle_registered", toggle is not null, SakuraModConfig.VoiceToggleId);
        assertions.True(
            "settings_sakura_voice_binding_shared_with_character_select",
            ReferenceEquals(toggle?.Binding, SakuraModConfig.EnableSakuraVoiceBinding));
        assertions.True(
            "settings_sakura_voice_default_off",
            toggle?.Binding is IDefaultModSettingsValueBinding<bool> defaults && !defaults.CreateDefaultValue());
        assertions.Equal("settings_sakura_voice_binding_reads", false, toggle?.Binding.Read() ?? false);
        assertions.True(
            "settings_sakura_card_bgm_default_on",
            new SakuraModConfig().EnableCardBgm
            && SakuraModConfig.EnableCardBgmBinding is IDefaultModSettingsValueBinding<bool> cardBgmDefaults
            && cardBgmDefaults.CreateDefaultValue());
        assertions.Equal(
            "settings_sakura_card_bgm_binding_reads",
            true,
            SakuraModConfig.EnableCardBgmBinding.Read());
        assertions.True(
            "settings_sakura_card_vfx_default_on",
            new SakuraModConfig().EnableCardVfx
            && SakuraModConfig.EnableCardVfxBinding is IDefaultModSettingsValueBinding<bool> cardVfxDefaults
            && cardVfxDefaults.CreateDefaultValue());
        assertions.Equal(
            "settings_sakura_card_vfx_binding_reads",
            true,
            SakuraModConfig.EnableCardVfxBinding.Read());

        var gameplaySection = page?.Sections.SingleOrDefault(
            candidate => candidate.Id == SakuraModConfig.GameplaySectionId);
        assertions.True(
            "settings_sakura_gameplay_section_registered",
            gameplaySection is not null,
            SakuraModConfig.GameplaySectionId);

        var fourthActToggle = gameplaySection?.Entries
            .OfType<ToggleModSettingsEntryDefinition>()
            .SingleOrDefault(candidate => candidate.Id == SakuraModConfig.FourthActToggleId);
        assertions.True(
            "settings_sakura_fourth_act_toggle_registered",
            fourthActToggle is not null,
            SakuraModConfig.FourthActToggleId);
        assertions.True(
            "settings_sakura_fourth_act_default_off",
            fourthActToggle?.Binding is IDefaultModSettingsValueBinding<bool> fourthActDefaults
            && !fourthActDefaults.CreateDefaultValue());
        assertions.Equal(
            "settings_sakura_fourth_act_binding_reads",
            false,
            fourthActToggle?.Binding.Read() ?? true);

        return new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["page"] = page?.Id ?? string.Empty,
            ["section"] = section?.Id ?? string.Empty,
            ["toggle"] = toggle?.Id ?? string.Empty,
            ["card_bgm"] = SakuraModConfig.EnableCardBgmBinding.Read().ToString(),
            ["card_vfx"] = SakuraModConfig.EnableCardVfxBinding.Read().ToString(),
            ["gameplay_section"] = gameplaySection?.Id ?? string.Empty,
            ["fourth_act_toggle"] = fourthActToggle?.Id ?? string.Empty
        };
    }

    private static void AssertCardBundleAlignment(RuntimeAssertionCollector assertions)
    {
        var root = ((SceneTree)Engine.GetMainLoop()).Root;
        var bundle = NCardBundle.Create([
            ModelDb.Card<Bash>().ToMutable(),
            ModelDb.Card<ClowShield>().ToMutable(),
            ModelDb.Card<Gale>().ToMutable()
        ]) ?? throw new InvalidOperationException("Could not create the native card bundle.");
        root.AddChild(bundle);
        try
        {
            AssertCenters("initial");
            foreach (var card in bundle.RemoveCardNodes())
            {
                var holder = NPreviewCardHolder.Create(card, showHoverTips: false, scaleOnHover: false)
                    ?? throw new InvalidOperationException("Could not create the native preview holder.");
                root.AddChild(holder);
                holder.QueueFree();
                card.UpdateVisuals(PileType.None, CardPreviewMode.Normal);
            }
            bundle.ReAddCardNodes();
            AssertCenters("after_preview");
        }
        finally
        {
            bundle.QueueFree();
        }

        void AssertCenters(string stage)
        {
            var nativeCenter = CenterFromAnchor(bundle.CardNodes[0]);
            foreach (var card in bundle.CardNodes.Skip(1))
            {
                var center = CenterFromAnchor(card);
                assertions.True($"bundle_{stage}_{card.Model?.Id.Entry}_center",
                    center.DistanceTo(nativeCenter) < 0.5f,
                    $"Expected native offset {nativeCenter}; got {center}.");
            }
        }

        static Vector2 CenterFromAnchor(NCard card) =>
            card.GetTransform() * (card.Body.GetTransform() * (card.Body.Size * 0.5f)) - card.Position;
    }

    // Every registered Sakura card, canonical and upgraded, must resolve its full native hover-tip list
    // (ExtraHoverTips plus capability tips) and run asset paths through ModelDb.
    private static Dictionary<string, object> InspectCardHoverTipsAndAssets(RuntimeAssertionCollector assertions)
    {
        var result = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var type in SakuraContentRegistration.AllCardTypesForRegistration())
        {
            var canonical = ModelDb.GetById<CardModel>(ModelDb.GetId(type));
            assertions.Check($"card_hover_tips_{type.Name}", () =>
            {
                var entry = new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    ["tips"] = canonical.HoverTips.Select(static tip => tip.Id).ToArray(),
                    ["assets"] = canonical.RunAssetPaths.ToArray()
                };
                if (canonical.IsUpgradable)
                {
                    var upgraded = (CardModel)canonical.MutableClone();
                    upgraded.UpgradeInternal();
                    upgraded.FinalizeUpgradeInternal();
                    entry["upgraded_tips"] = upgraded.HoverTips.Select(static tip => tip.Id).ToArray();
                }
                result[type.FullName!] = entry;
            });
        }
        assertions.True("card_hover_tips_resolved", result.Count > 0, "No Sakura card hover tips were resolved.");
        return new Dictionary<string, object>(result, StringComparer.Ordinal);
    }

    private static Dictionary<string, string> InspectEnchantmentVisuals(RuntimeAssertionCollector assertions)
    {
        NCard? vanillaNode = null;
        NCard? classicNode = null;
        NCard? clearNode = null;
        NCard? reusedNode = null;
        try
        {
            vanillaNode = CreateAttachedEnchantedCard(ModelDb.Card<Bash>().ToMutable());
            var vanillaTabPosition = vanillaNode.EnchantmentTab.Position;
            var vanillaOverridePosition = vanillaNode.EnchantmentVfxOverride.Position;
            var vanillaOverrideSize = vanillaNode.EnchantmentVfxOverride.Size;
            var vanillaTabSnapshot = DescribeControl(vanillaNode.EnchantmentTab);
            var vanillaOverrideSnapshot = DescribeControl(vanillaNode.EnchantmentVfxOverride);

            classicNode = CreateAttachedThenEnchantCard(ModelDb.Card<ClowSword>().ToMutable());
            AssertEnchantmentLayout(
                assertions,
                "classic_live_change",
                classicNode,
                SakuraCardGeometry.ClassicLayout,
                vanillaTabPosition,
                vanillaOverridePosition,
                vanillaOverrideSize);
            classicNode.ActivateRewardScreenGlow();
            var classicTabSnapshot = DescribeControl(classicNode.EnchantmentTab);
            var classicOverrideSnapshot = DescribeControl(classicNode.EnchantmentVfxOverride);
            AssertEnchantmentLayout(
                assertions,
                "classic_reward_glow",
                classicNode,
                SakuraCardGeometry.ClassicLayout,
                vanillaTabPosition,
                vanillaOverridePosition,
                vanillaOverrideSize);

            clearNode = CreateAttachedThenEnchantCard(ModelDb.Card<Gale>().ToMutable());
            AssertEnchantmentLayout(
                assertions,
                "clear_live_change",
                clearNode,
                SakuraCardGeometry.ClearLayout,
                vanillaTabPosition,
                vanillaOverridePosition,
                vanillaOverrideSize);
            clearNode.ActivateRewardScreenGlow();
            var clearTabSnapshot = DescribeControl(clearNode.EnchantmentTab);
            var clearOverrideSnapshot = DescribeControl(clearNode.EnchantmentVfxOverride);
            AssertEnchantmentLayout(
                assertions,
                "clear_reward_glow",
                clearNode,
                SakuraCardGeometry.ClearLayout,
                vanillaTabPosition,
                vanillaOverridePosition,
                vanillaOverrideSize);

            ReleaseCard(classicNode);
            var releasedClassicNode = classicNode;
            classicNode = null;
            reusedNode = CreateAttachedCard(ModelDb.Card<Bash>().ToMutable());
            assertions.True(
                "enchantment_pool_reuses_classic_node",
                ReferenceEquals(releasedClassicNode, reusedNode),
                "Expected the LIFO NCard pool to return the just-released Classic card node.");
            assertions.Equal("enchantment_pool_clears_tab_visibility", false, reusedNode.EnchantmentTab.Visible);
            assertions.Equal("enchantment_pool_clears_vfx_visibility", false, reusedNode.EnchantmentVfxOverride.Visible);
            assertions.Equal("enchantment_pool_restores_vfx_position", vanillaOverridePosition, reusedNode.EnchantmentVfxOverride.Position);
            assertions.Equal("enchantment_pool_restores_vfx_size", vanillaOverrideSize, reusedNode.EnchantmentVfxOverride.Size);

            return new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["vanilla_tab_position"] = vanillaTabPosition.ToString(),
                ["vanilla_vfx_box"] = $"{vanillaOverridePosition}:{vanillaOverrideSize}",
                ["vanilla_tab"] = vanillaTabSnapshot,
                ["vanilla_vfx"] = vanillaOverrideSnapshot,
                ["classic_tab"] = classicTabSnapshot,
                ["classic_vfx"] = classicOverrideSnapshot,
                ["clear_tab"] = clearTabSnapshot,
                ["clear_vfx"] = clearOverrideSnapshot
            };
        }
        finally
        {
            ReleaseCard(reusedNode);
            ReleaseCard(clearNode);
            ReleaseCard(classicNode);
            ReleaseCard(vanillaNode);
        }
    }

    private static void AssertEnchantmentLayout(
        RuntimeAssertionCollector assertions,
        string layoutName,
        NCard card,
        SakuraCardLayoutGeometry geometry,
        Vector2 vanillaTabPosition,
        Vector2 vanillaOverridePosition,
        Vector2 vanillaOverrideSize)
    {
        var rootBox = new Rect2(
            (SakuraCardGeometry.VanillaLayoutSize - geometry.RootSize) * 0.5f,
            geometry.RootSize);
        var expectedTabPosition = SakuraCardGeometry.MapNativeCenteredOverlayPosition(vanillaTabPosition);
        var expectedOverridePosition = SakuraCardGeometry.MapNativeCenteredOverlayPosition(vanillaOverridePosition);

        assertions.Equal($"enchantment_{layoutName}_tab_visible", true, card.EnchantmentTab.Visible);
        assertions.Equal($"enchantment_{layoutName}_body_position", rootBox.Position, card.Body.Position);
        assertions.Equal($"enchantment_{layoutName}_body_size", rootBox.Size, card.Body.Size);
        assertions.Equal($"enchantment_{layoutName}_tab_position", expectedTabPosition, card.EnchantmentTab.Position);
        assertions.Equal($"enchantment_{layoutName}_vfx_position", expectedOverridePosition, card.EnchantmentVfxOverride.Position);
        assertions.Equal($"enchantment_{layoutName}_vfx_size", vanillaOverrideSize, card.EnchantmentVfxOverride.Size);
    }

    private static NCard CreateAttachedEnchantedCard(CardModel model)
    {
        CardCmd.Enchant<Sharp>(model, 1m);
        return CreateAttachedCard(model);
    }

    private static NCard CreateAttachedThenEnchantCard(CardModel model)
    {
        var card = CreateAttachedCard(model);
        CardCmd.Enchant<Sharp>(model, 1m);
        return card;
    }

    private static NCard CreateAttachedCard(CardModel model)
    {
        var card = NCard.Create(model) ?? throw new InvalidOperationException($"Could not create NCard for {model.Id}.");
        if (Engine.GetMainLoop() is not SceneTree tree)
            throw new InvalidOperationException("Godot main loop is not a SceneTree.");

        tree.Root.AddChild(card);
        card.UpdateVisuals(PileType.None, CardPreviewMode.Normal);
        return card;
    }

    private static void ReleaseCard(NCard? card)
    {
        if (card is null)
            return;

        card.GetParent()?.RemoveChild(card);
        NodePool.Free(card);
    }

    private static string DescribeControl(Control control) =>
        $"parent={control.GetParent()?.Name};pos={control.Position};global={control.GlobalPosition};" +
        $"size={control.Size};anchors=({control.AnchorLeft},{control.AnchorTop},{control.AnchorRight},{control.AnchorBottom});" +
        $"offsets=({control.OffsetLeft},{control.OffsetTop},{control.OffsetRight},{control.OffsetBottom})";

    private static string RequireModel(AbstractModel model) => model.Id.ToString();
}
