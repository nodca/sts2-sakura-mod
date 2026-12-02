using System.Reflection;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Rooms;
using SakuraMod.SakuraModCode.Cards;
using SakuraMod.SakuraModCode.Character;
using SakuraMod.SakuraModCode.Events;
using SakuraMod.SakuraModCode.FourthAct;
using SakuraMod.SakuraModCode.FourthAct.Dark.Encounters;
using SakuraMod.SakuraModCode.FourthAct.Earth.Encounters;
using SakuraMod.SakuraModCode.FourthAct.Fire.Encounters;
using SakuraMod.SakuraModCode.FourthAct.Routing;
using SakuraMod.SakuraModCode.FourthAct.Visuals;
using SakuraMod.SakuraModCode.FourthAct.Water.Encounters;
using SakuraMod.SakuraModCode.FourthAct.Wind.Encounters;
using STS2RitsuLib.Scaffolding.Content;

// One contract over every fourth-act definition: route membership, encounter invariants,
// backgrounds, registration and move presentations. Element suites keep only element rules.
public sealed class FourthActDefinitionContractSuite
{
    public static TheoryData<Type> EncounterTypes()
    {
        var data = new TheoryData<Type>();
        foreach (var type in FourthActRouteCatalog.EncounterTypes(FourthActRouteCatalog.DraftRoutes))
            data.Add(type);
        return data;
    }

    public static TheoryData<Type> RouteMonsterTypes()
    {
        var data = new TheoryData<Type>();
        foreach (var type in FourthActRouteCatalog.MonsterTypes)
            data.Add(type);
        return data;
    }

    // Route monsters plus The Nothing, which shares the monster template but registers elsewhere.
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
            $"{route.ElementalBoss!.EncounterType.Name}:{route.ElementalBoss.RewardIdentity}",
            $"{route.Endpoint.Endpoint}:{route.Endpoint.EncounterType!.Name}");

        Assert.Equal(
        [
            (SakuraElement.Wind, "FlyEncounter:Fly,IllusionEncounter:Illusion", "WindyEncounter:Windy", "Dark:DarkEncounter"),
            (SakuraElement.Water, "FreezeEncounter:Freeze,RainEncounter:Rain", "WateryEncounter:Watery", "Dark:DarkEncounter"),
            (SakuraElement.Fire, "SwordEncounter:Sword,LibraEncounter:Libra", "FireyEncounter:Firey", "Light:LightEncounter"),
            (SakuraElement.Earth, "ShadowEncounter:Shadow,WoodEncounter:Wood", "EarthyEncounter:Earthy", "Light:LightEncounter")
        ], FourthActRouteCatalog.DraftRoutes.Select(Shape));
        Assert.True(FourthActRouteCatalog.IsEndpointEncounter(new DarkEncounter()));
        Assert.True(FourthActRouteCatalog.IsEndpointEncounter(new LightEncounter()));
        Assert.False(FourthActRouteCatalog.IsEndpointEncounter(new FireyEncounter()));
    }

    [Theory]
    [MemberData(nameof(EncounterTypes))]
    public void EncountersAreRewardlessFourthActRoomsWithASceneAndBackground(Type encounterType)
    {
        var encounter = Assert.IsAssignableFrom<FourthActEncounterTemplate>(Activator.CreateInstance(encounterType));
        var isElite = FourthActRouteCatalog.DraftRoutes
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
    [MemberData(nameof(RouteMonsterTypes))]
    public void MonstersHaveLocalizedNamesInEveryLocale(Type monsterType)
    {
        var entry = RegressionTestHarness.RegisteredModelEntry(monsterType);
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
