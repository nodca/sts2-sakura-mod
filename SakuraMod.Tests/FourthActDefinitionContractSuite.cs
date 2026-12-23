using System.Reflection;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.Rooms;
using SakuraMod.SakuraModCode.Cards;
using SakuraMod.SakuraModCode.Character;
using SakuraMod.SakuraModCode.Events;
using SakuraMod.SakuraModCode.FourthAct;
using SakuraMod.SakuraModCode.FourthAct.Dark.Encounters;
using SakuraMod.SakuraModCode.FourthAct.Earth.Encounters;
using SakuraMod.SakuraModCode.FourthAct.Fire;
using SakuraMod.SakuraModCode.FourthAct.Fire.Encounters;
using SakuraMod.SakuraModCode.FourthAct.Fire.Models;
using SakuraMod.SakuraModCode.FourthAct.Routing;
using SakuraMod.SakuraModCode.FourthAct.Visuals;
using SakuraMod.SakuraModCode.FourthAct.Visuals.Presentation;
using MegaCrit.Sts2.Core.Settings;
using SakuraMod.SakuraModCode.FourthAct.Water.Encounters;
using SakuraMod.SakuraModCode.FourthAct.Wind.Encounters;
using SakuraMod.SakuraModCode.FourthAct.Water.Models;
using STS2RitsuLib.Scaffolding.Content;

// One contract over every fourth-act definition: route membership, encounter invariants,
// backgrounds, registration and move presentations. Element suites keep only element rules.
public sealed class FourthActDefinitionContractSuite
{
    public static TheoryData<Type> EncounterTypes()
    {
        var data = new TheoryData<Type>();
        foreach (var type in FourthActRouteCatalog.EncounterTypes)
            data.Add(type);
        return data;
    }

    // The sealed-card event creates The Nothing directly, outside the route registry.
    public static TheoryData<Type> MonsterTypes()
    {
        var data = new TheoryData<Type>();
        foreach (var type in FourthActRouteCatalog.MonsterTypes.Append(typeof(ClassicTheNothingMonster)))
            data.Add(type);
        return data;
    }

    [Fact]
    public void RoutesKeepTheApprovedEncountersRewardsAndEndpoints()
    {
        static object Shape(FourthActRouteDefinition route) => (
            route.Element,
            string.Join(",", route.EliteCandidates.Select(static e => $"{e.EncounterType.Name}:{e.RewardIdentity}")),
            $"{route.ElementalBoss.EncounterType.Name}:{route.ElementalBoss.RewardIdentity}",
            $"{route.Endpoint.Endpoint}:{route.Endpoint.EncounterType.Name}");

        Assert.Equal(
        [
            (SakuraElement.Wind, "FlyEncounter:Fly,IllusionEncounter:Illusion", "WindyEncounter:Windy", "Dark:DarkEncounter"),
            (SakuraElement.Water, "FreezeEncounter:Freeze,RainEncounter:Rain", "WateryEncounter:Watery", "Dark:DarkEncounter"),
            (SakuraElement.Fire, "SwordEncounter:Sword,LibraEncounter:Libra", "FireyEncounter:Firey", "Light:LightEncounter"),
            (SakuraElement.Earth, "ShadowEncounter:Shadow,WoodEncounter:Wood", "EarthyEncounter:Earthy", "Light:LightEncounter")
        ], FourthActRouteCatalog.Routes.Select(Shape));
        Assert.True(FourthActRouteCatalog.IsEndpointEncounter(new DarkEncounter()));
        Assert.True(FourthActRouteCatalog.IsEndpointEncounter(new LightEncounter()));
        Assert.False(FourthActRouteCatalog.IsEndpointEncounter(new FireyEncounter()));
    }

    [Fact]
    public void RouteRewardsMatchTheirElement()
    {
        foreach (var route in FourthActRouteCatalog.Routes)
        foreach (var encounter in route.EliteCandidates.Append(route.ElementalBoss))
        {
            var type = SakuraSourceCardRules.ClowTypeFor(encounter.RewardIdentity);
            Assert.NotNull(type);
            var card = Assert.IsAssignableFrom<SakuraSourceCard>(Activator.CreateInstance(type));
            Assert.True(card.Elements.HasElement(route.Element), $"{encounter.RewardIdentity}: {route.Element}");
        }
    }

    [Theory]
    [MemberData(nameof(EncounterTypes))]
    public void EncountersAreRewardlessFourthActRoomsWithASceneAndBackground(Type encounterType)
    {
        var encounter = Assert.IsAssignableFrom<FourthActEncounterTemplate>(Activator.CreateInstance(encounterType));
        var isElite = FourthActRouteCatalog.Routes
            .Any(route => route.EliteCandidates.Any(elite => elite.EncounterType == encounterType));
        Assert.Equal(isElite ? RoomType.Elite : RoomType.Boss, encounter.RoomType);
        Assert.False(encounter.ShouldGiveRewards);
        Assert.True(encounter.IsValidForAct(new SakuraFourthAct()));
        Assert.False(encounter.IsValidForAct(new Glory()));
        Assert.True(encounter.HasScene);
        Assert.NotEmpty(encounter.Slots);
        Assert.Equal(encounter.Slots.Count, encounter.Slots.Distinct().Count());
        Assert.NotEmpty(encounter.MonsterTypes);
        Assert.All(encounter.MonsterTypes, static type => Assert.True(typeof(FourthActMonsterTemplate).IsAssignableFrom(type)));
        if (!isElite)
            RequireResource(encounter.AssetProfile.RunHistoryIconPath!);
        RequireBackground(encounter.CombatBackground);
    }

    [Fact]
    public void TheNothingUsesTheSameBackgroundDefinitions() =>
        RequireBackground(ClassicTheNothingEncounter.SealBackground);

    [Fact]
    public void SlotLayoutsKeepTheirNativeSlotNames()
    {
        Assert.Equal(["CENTER"], new FlyEncounter().Slots);
        Assert.Equal(["LEFT", "CENTER", "RIGHT"], new IllusionEncounter().Slots);
        Assert.Equal(["ATTENDANT", "BOSS"], new WindyEncounter().Slots);
        Assert.Equal(["LEFT", "RIGHT"], new LibraEncounter().Slots);
        Assert.Equal(["BOSS"], new DarkEncounter().Slots);
        Assert.Equal(["BOSS"], new EarthyEncounter().Slots);
        Assert.Equal(["BOSS"], new WateryEncounter().Slots);
    }

    [Fact]
    public void EveryFourthActMonsterIsRegisteredThroughARouteEncounter()
    {
        var declared = typeof(FourthActMonsterTemplate).Assembly.GetTypes()
            .Where(static type => !type.IsAbstract && typeof(FourthActMonsterTemplate).IsAssignableFrom(type)
                && type != typeof(ClassicTheNothingMonster))
            .OrderBy(static type => type.Name, StringComparer.Ordinal);
        Assert.Equal(declared, FourthActRouteCatalog.MonsterTypes.OrderBy(static type => type.Name, StringComparer.Ordinal));
    }

    [Theory]
    [MemberData(nameof(MonsterTypes))]
    public void MonstersHaveLocalizedNamesInEveryLocale(Type monsterType)
    {
        var entry = monsterType == typeof(ClassicTheNothingMonster)
            ? ModelDb.GetEntry(monsterType)
            : RegressionTestHarness.RegisteredModelEntry(monsterType);
        foreach (var locale in new[] { "eng", "zhs", "jpn" })
        {
            var monsters = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, System.Text.Json.JsonElement>>(
                File.ReadAllText(RegressionTestHarness.FindRepoFile($"SakuraMod/localization/{locale}/monsters.json")))!;
            Assert.True(monsters.ContainsKey($"{entry}.name"), $"{locale}: {entry}.name");
        }
    }

    [Theory]
    [MemberData(nameof(MonsterTypes))]
    public void EveryMoveStateDeclaresItsPresentation(Type monsterType)
    {
        var monster = (FourthActMonsterTemplate)Activator.CreateInstance(monsterType)!;
        var declared = monster.Moves.Select(static move => move.Id).ToArray();
        Assert.Equal(declared.Length, declared.Distinct(StringComparer.Ordinal).Count());
        var states = ((MonsterMoveStateMachine)monsterType
                .GetMethod("GenerateMoveStateMachine", BindingFlags.Instance | BindingFlags.NonPublic)!
                .Invoke(monster, null)!)
            .States.Values.OfType<MoveState>().Select(static move => move.StateId);
        Assert.All(states, state => Assert.Contains(state, declared));
    }

    public static TheoryData<Type> RiggedMonsters()
    {
        var data = new TheoryData<Type>();
        foreach (var type in FourthActRouteCatalog.MonsterTypes.Append(typeof(ClassicTheNothingMonster)))
            if (Activator.CreateInstance(type) is FourthActMonsterTemplate { RigScene: not null })
                data.Add(type);
        return data;
    }

    // Only the Libra pans are still drawn from a picture; a rig draws the whole enemy itself.
    [Fact]
    public void EveryMonsterButTheLibraPansIsDrawnByItsRig()
    {
        foreach (var type in FourthActRouteCatalog.MonsterTypes.Append(typeof(ClassicTheNothingMonster)))
        {
            var monster = (FourthActMonsterTemplate)Activator.CreateInstance(type)!;
            Assert.Equal(type == typeof(LibraPanMonster), monster.CustomVisualsPath is not null);
        }
    }

    // A picture left here ships in the package, so it must be a rig's paint or a Libra part.
    [Fact]
    public void EveryShippedMonsterPictureIsDrawn()
    {
        var actor = RegressionTestHarness.FindRepoFile("SakuraMod/scenes/vfx/fourth_act/common/rig.gd");
        var scenes = Path.GetDirectoryName(Path.GetDirectoryName(actor))!;
        var mod = Path.GetFullPath(Path.Combine(scenes, "../../.."));
        var painted = string.Concat(Directory.EnumerateFiles(scenes, "actor.gd", SearchOption.AllDirectories)
            .Select(File.ReadAllText));
        foreach (var file in Directory.EnumerateFiles(Path.Combine(mod, "images/monsters/fourth_act"), "*.png",
                     SearchOption.AllDirectories))
        {
            var path = "res://SakuraMod/" + Path.GetRelativePath(mod, file).Replace('\\', '/');
            Assert.True(LibraEnemyAssets.All.Contains(path) || painted.Contains(path, StringComparison.Ordinal), path);
        }
    }

    [Theory]
    [MemberData(nameof(RiggedMonsters))]
    public void RigSupportsDeclaredMovesAndPresentationProtocol(Type type)
    {
        var monster = (FourthActMonsterTemplate)Activator.CreateInstance(type)!;
        var scene = Assert.IsType<string>(monster.RigScene);
        RequireResource(scene);
        var folder = Path.GetDirectoryName(RepoPath(scene))!;
        var script = File.ReadAllText(Path.Combine(folder, "actor.gd"));
        var protocol = script;
        var visited = new HashSet<string>();
        while (protocol.StartsWith("extends \"res://", StringComparison.Ordinal))
        {
            var parent = protocol.Split('"', 3)[1];
            Assert.True(visited.Add(parent), $"Circular rig inheritance: {parent}");
            protocol = File.ReadAllText(RepoPath(parent));
        }
        Assert.Contains("var fast_cast", protocol);
        foreach (var method in new[] { "begin", "contact", "finish", "windup_seconds", "cast_contact", "launch_origin",
                     "owns_travel", "owns_impact", "owns_cues", "cue_resource", "persists_after_death", "style_impact" })
            Assert.Contains($"func {method}(", protocol);

        var model = type.Name[..^"Monster".Length] + ".glb";
        Assert.Contains(model, script);
        var clips = GlbContractHelper.SkinnedClipDurations(Path.Combine(folder, model));
        foreach (var clip in monster.Moves.Select(m => m.Presentation.RigClip).OfType<string>()
                     .Concat(["Idle", "Hit", "Death"]))
            Assert.Contains(clip, clips.Keys);
        // Freeze enters its death on frame 6.
        var skipped = monster is FreezeMonster ? 6 / 24f : 0f;
        Assert.Equal(clips["Death"] - skipped, monster.DeathAnimLengthOverride, 0.001f);
    }

    // Vanilla stops time only on a boss's signature single heavy blow; keep hit stop that rare.
    [Fact]
    public void HitStopIsReservedForSignatureSingleHeavyBlows()
    {
        var hitStops = new List<string>();
        foreach (var monsterType in FourthActRouteCatalog.MonsterTypes.Append(typeof(ClassicTheNothingMonster)))
        {
            var monster = (FourthActMonsterTemplate)Activator.CreateInstance(monsterType)!;
            var states = ((MonsterMoveStateMachine)monsterType
                    .GetMethod("GenerateMoveStateMachine", BindingFlags.Instance | BindingFlags.NonPublic)!
                    .Invoke(monster, null)!)
                .States.Values.OfType<MoveState>().ToDictionary(static move => move.StateId);
            foreach (var move in monster.Moves.Where(static move => move.Presentation.HitStop))
            {
                Assert.Equal(ShakeStrength.Strong, move.Presentation.Shake);
                var intents = states[move.Id].Intents;
                Assert.Single(intents.OfType<SingleAttackIntent>());
                Assert.Empty(intents.OfType<MultiAttackIntent>());
                hitStops.Add($"{monsterType.Name}.{move.Id}");
            }
        }

        Assert.Equal(["DarkMonster.ULTIMATE", "EarthyMonster.LANDSLIDE", "WindyMonster.HEAVY_GALE"],
            hitStops.Order(StringComparer.Ordinal));
    }

    // Instant waits for nothing, so it stops for nothing; Fast keeps vanilla's short stop.
    [Fact]
    public void HitStopFollowsFastMode()
    {
        Assert.Null(FourthActMoveFx.HitStopFor(FastModeType.Instant));
        Assert.Equal((ShakeStrength.Weak, ShakeDuration.Short), FourthActMoveFx.HitStopFor(FastModeType.Fast));
        Assert.Equal((ShakeStrength.Strong, ShakeDuration.Normal), FourthActMoveFx.HitStopFor(FastModeType.Normal));
    }

    // Trauma sits on top of the native damage punch: graded, and never past Medium (the cap).
    [Fact]
    public void PerHitTraumaStaysGradedAndBelowTheCap()
    {
        Assert.Null(FourthActMoveFx.TraumaFor(ShakeStrength.None));
        var graded = new[] { ShakeStrength.VeryWeak, ShakeStrength.Weak, ShakeStrength.Medium, ShakeStrength.Strong }
            .Select(static strength => FourthActMoveFx.TraumaFor(strength)!.Value).ToArray();
        Assert.Equal(graded.Order(), graded);
        Assert.All(graded, static trauma => Assert.True(trauma <= ShakeStrength.Medium));
    }

    private static void RequireBackground(SakuraCombatBackground background)
    {
        Assert.NotEmpty(background.Layers);
        foreach (var layer in background.Layers)
            RequireResource(layer);
        if (background.PaintingNodeName is { } painting)
            Assert.Contains(background.Layers, layer =>
                File.ReadAllText(RepoPath(layer)).Contains($"[node name=\"{painting}\"", StringComparison.Ordinal));
    }

    private static void RequireResource(string resourcePath) =>
        Assert.True(File.Exists(RepoPath(resourcePath)), $"Missing resource {resourcePath}.");

    private static string RepoPath(string resourcePath) =>
        RegressionTestHarness.FindRepoFile(resourcePath["res://".Length..]);
}
