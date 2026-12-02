using System.Text.Json;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using SakuraMod.SakuraModCode;
using SakuraMod.SakuraModCode.Cards;
using SakuraMod.SakuraModCode.Character;
using SakuraMod.SakuraModCode.FourthAct.Routing;
using SakuraMod.SakuraModCode.FourthAct.Dark.Encounters;
using SakuraMod.SakuraModCode.FourthAct.Water.Encounters;
using SakuraMod.SakuraModCode.FourthAct.Fire;
using SakuraMod.SakuraModCode.FourthAct.Fire.Encounters;
using SakuraMod.SakuraModCode.FourthAct.Earth;
using SakuraMod.SakuraModCode.FourthAct.Earth.Encounters;
using SakuraMod.SakuraModCode.FourthAct.Wind;
using SakuraMod.SakuraModCode.FourthAct.Wind.Encounters;
using STS2RitsuLib.Settings;
using STS2RitsuLib.Scaffolding.Content;

public sealed class FourthActRoutingSuite
{
    [Fact]
    public void ProductionCatalogEmitsTheCompleteWindWaterFireAndEarthRoutes()
    {
        var resolution = FourthActRouteCatalog.Resolve();
        Assert.Equal(
            [SakuraElement.Wind, SakuraElement.Water, SakuraElement.Fire, SakuraElement.Earth],
            resolution.CompleteRoutes.Select(static route => route.Element));
        Assert.Equal(FourthActEndpoint.Dark, resolution.CompleteRoutes[0].Endpoint.Endpoint);
        Assert.Equal(typeof(DarkEncounter), resolution.CompleteRoutes[0].Endpoint.EncounterType);
        Assert.Equal(FourthActEndpoint.Dark, resolution.CompleteRoutes[1].Endpoint.Endpoint);
        Assert.Equal(typeof(DarkEncounter), resolution.CompleteRoutes[1].Endpoint.EncounterType);
        Assert.Equal(FourthActEndpoint.Light, resolution.CompleteRoutes[2].Endpoint.Endpoint);
        Assert.Equal(typeof(LightEncounter), resolution.CompleteRoutes[2].Endpoint.EncounterType);
        Assert.Equal(FourthActEndpoint.Light, resolution.CompleteRoutes[3].Endpoint.Endpoint);
        Assert.Equal(typeof(LightEncounter), resolution.CompleteRoutes[3].Endpoint.EncounterType);
        Assert.True(FourthActEntryRegistration.CanRegister(resolution));
        Assert.Equal(
            [
                typeof(FlyEncounter), typeof(IllusionEncounter), typeof(WindyEncounter), typeof(DarkEncounter),
                typeof(FreezeEncounter), typeof(RainEncounter), typeof(WateryEncounter),
                typeof(SwordEncounter), typeof(LibraEncounter), typeof(FireyEncounter), typeof(LightEncounter),
                typeof(ShadowEncounter), typeof(WoodEncounter), typeof(EarthyEncounter)
            ],
            resolution.CompleteEncounterTypes);
    }

    [Fact]
    public void ProductionMapDispatchesDeterministicRouteEncounters()
    {
        var routes = FourthActRouteCatalog.Resolve().CompleteRoutes;
        var windElite = new MapCoord { col = 0, row = 2 };
        var waterElite = new MapCoord { col = 2, row = 2 };
        var waterBoss = new MapCoord { col = 2, row = 3 };

        Assert.Equal(
            SakuraFourthActMap.EncounterAt(routes, waterElite, 123)?.EncounterType,
            SakuraFourthActMap.EncounterAt(routes, waterElite, 123)?.EncounterType);
        Assert.Contains(
            SakuraFourthActMap.EncounterAt(routes, windElite, 123)?.EncounterType,
            new[] { typeof(FlyEncounter), typeof(IllusionEncounter) });
        Assert.Contains(
            SakuraFourthActMap.EncounterAt(routes, waterElite, 123)?.EncounterType,
            new[] { typeof(FreezeEncounter), typeof(RainEncounter) });
        Assert.Equal(
            typeof(WateryEncounter),
            SakuraFourthActMap.EncounterAt(routes, waterBoss, 123)?.EncounterType);
        Assert.Equal(
            [typeof(FreezeEncounter), typeof(RainEncounter)],
            Enumerable.Range(0, 128)
                .Select(seed => SakuraFourthActMap.EncounterAt(routes, waterElite, (uint)seed)!.EncounterType)
                .Distinct()
                .OrderBy(static type => type.Name));
    }

    [Fact]
    public void EndpointDispatchFollowsTheRouteTheRunWalked()
    {
        var routes = FourthActRouteCatalog.Resolve().CompleteRoutes;
        var bossCoord = new MapCoord { col = 3, row = 5 };

        Assert.Equal(typeof(DarkEncounter),
            SakuraFourthActMap.EndpointEncounterAt(routes, bossCoord, [new MapCoord { col = 0, row = 4 }]));
        Assert.Equal(typeof(DarkEncounter),
            SakuraFourthActMap.EndpointEncounterAt(routes, bossCoord, [new MapCoord { col = 2, row = 4 }]));
        Assert.Equal(typeof(LightEncounter),
            SakuraFourthActMap.EndpointEncounterAt(routes, bossCoord, [new MapCoord { col = 4, row = 4 }]));
        Assert.Equal(typeof(LightEncounter),
            SakuraFourthActMap.EndpointEncounterAt(routes, bossCoord, [new MapCoord { col = 6, row = 4 }]));
        Assert.Equal(typeof(LightEncounter),
            SakuraFourthActMap.EndpointEncounterAt(routes, bossCoord,
            [
                new MapCoord { col = 0, row = 2 },
                new MapCoord { col = 4, row = 3 },
                new MapCoord { col = 6, row = 4 }
            ]));
        Assert.Null(SakuraFourthActMap.EndpointEncounterAt(routes, bossCoord, Array.Empty<MapCoord>()));
        Assert.Null(SakuraFourthActMap.EndpointEncounterAt(
            routes, new MapCoord { col = 4, row = 3 }, [new MapCoord { col = 4, row = 3 }]));
    }

    [Fact]
    public void MapIconsFollowBranchCoordinatesAndTheRestoredEndpointRoute()
    {
        var routes = FourthActRouteCatalog.Resolve().CompleteRoutes;
        var endpoint = new MapCoord { col = 3, row = 5 };
        var expected = new[] { "windy", "watery", "firey", "earthy" };
        for (var route = 0; route < expected.Length; route++)
        {
            var branchBoss = new MapCoord { col = route * 2, row = 3 };
            var icon = SakuraFourthActMapIcons.Resolve(routes, MapPointType.Boss, branchBoss, endpoint, []);
            Assert.EndsWith($"/{expected[route]}_icon.png", icon!.RunHistoryIconPath);

            // This is the same persisted coordinate history used after SavedActMap restoration.
            var finalIcon = SakuraFourthActMapIcons.Resolve(routes, MapPointType.Boss, endpoint, endpoint,
                [new MapCoord { col = route * 2, row = 4 }]);
            Assert.EndsWith(route < 2 ? "/dark_icon.png" : "/light_icon.png", finalIcon!.RunHistoryIconPath);
        }
        Assert.EndsWith("/light_dark_icon.png",
            SakuraFourthActMapIcons.Resolve(routes, MapPointType.Boss, endpoint, endpoint, [])!.RunHistoryIconPath);
        Assert.Null(SakuraFourthActMapIcons.Resolve(routes, MapPointType.Elite,
            new MapCoord { col = 0, row = 2 }, endpoint, []));
        Assert.Null(SakuraFourthActMapIcons.Resolve(routes, MapPointType.Boss,
            new MapCoord { col = 1, row = 3 }, endpoint, []));
    }

    [Fact]
    public void RouteRewardIdentityComesFromTheActualEncounter()
    {
        Assert.Equal(SourceCardIdentity.Fly,
            FourthActRouteCatalog.RewardEncounterFor(typeof(FlyEncounter))?.RewardIdentity);
        Assert.Equal(SourceCardIdentity.Freeze,
            FourthActRouteCatalog.RewardEncounterFor(typeof(FreezeEncounter))?.RewardIdentity);
        Assert.Equal(SourceCardIdentity.Watery,
            FourthActRouteCatalog.RewardEncounterFor(typeof(WateryEncounter))?.RewardIdentity);
        Assert.Equal(SourceCardIdentity.Sword,
            FourthActRouteCatalog.RewardEncounterFor(typeof(SwordEncounter))?.RewardIdentity);
        Assert.Equal(SourceCardIdentity.Libra,
            FourthActRouteCatalog.RewardEncounterFor(typeof(LibraEncounter))?.RewardIdentity);
        Assert.Equal(SourceCardIdentity.Firey,
            FourthActRouteCatalog.RewardEncounterFor(typeof(FireyEncounter))?.RewardIdentity);
        Assert.Equal(SourceCardIdentity.Shadow,
            FourthActRouteCatalog.RewardEncounterFor(typeof(ShadowEncounter))?.RewardIdentity);
        Assert.Equal(SourceCardIdentity.Wood,
            FourthActRouteCatalog.RewardEncounterFor(typeof(WoodEncounter))?.RewardIdentity);
        Assert.Equal(SourceCardIdentity.Earthy,
            FourthActRouteCatalog.RewardEncounterFor(typeof(EarthyEncounter))?.RewardIdentity);
        // Endpoint encounters are not reward encounters.
        Assert.Null(FourthActRouteCatalog.RewardEncounterFor(typeof(DarkEncounter)));
        Assert.Null(FourthActRouteCatalog.RewardEncounterFor(typeof(LightEncounter)));
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, true, false)]
    [InlineData(true, false, false)]
    [InlineData(true, true, true)]
    public void FourthActEntryRequiresBothTheHostSettingAndASakuraHost(
        bool fourthActEnabled,
        bool isSakuraHost,
        bool expected) =>
        Assert.Equal(expected, FourthActEntryRegistration.CanEnter(fourthActEnabled, isSakuraHost));

    [Fact]
    public void FourthActEntryUsesTheHostCharacterAndPreservesTheHostDecisionInSaveData()
    {
        var saved = JsonSerializer.Serialize(new FourthActEntryState { HostNetId = 42, Enabled = true });
        var entry = JsonSerializer.Deserialize<FourthActEntryState>(saved)!;
        Assert.Equal(42UL, entry.HostNetId);
        Assert.True(FourthActEntryRegistration.CanEnter(entry.Enabled, new ClassicSakura()));
        Assert.False(FourthActEntryRegistration.CanEnter(entry.Enabled, new Ironclad()));
        Assert.False(FourthActEntryRegistration.CanEnter(false, new ClassicSakura()));
        Assert.False(FourthActEntryRegistration.CanEnter(entry.Enabled, (CharacterModel?)null));
    }

    [Fact]
    public void FourthActIsNonRandomAndEncountersAreScopedToIt()
    {
        var act = new SakuraFourthAct();
        Assert.Equal(3, act.Index);
        Assert.False(act.IsDefault);
        Assert.False(act.AllowInRandomActList);

        Assert.All(new ModEncounterTemplate[]
        {
            new FlyEncounter(), new IllusionEncounter(), new WindyEncounter(),
            new FreezeEncounter(), new RainEncounter(), new WateryEncounter(),
            new SwordEncounter(), new LibraEncounter(), new FireyEncounter(), new LightEncounter(),
            new ShadowEncounter(), new WoodEncounter(), new EarthyEncounter(), new DarkEncounter()
        }, encounter =>
        {
            Assert.True(encounter.IsValidForAct(act));
            Assert.False(encounter.IsValidForAct(new Glory()));
        });
    }

    [Fact]
    public void MapFactoryInterceptsOnlyTheFourthAct()
    {
        Assert.True(SakuraFourthActMapFactory.TryCreate(new SakuraFourthAct(), out var fourthActMap));
        Assert.IsType<SakuraFourthActMap>(fourthActMap);
        Assert.False(SakuraFourthActMapFactory.TryCreate(new Glory(), out var vanillaMap));
        Assert.Null(vanillaMap);
    }

    [Theory]
    [InlineData(true, true, false, 2, 3, true)]
    [InlineData(false, true, false, 2, 3, false)]
    [InlineData(true, false, false, 2, 3, false)]
    [InlineData(true, true, true, 2, 3, false)]
    [InlineData(true, true, false, 1, 3, false)]
    [InlineData(true, true, false, 2, 4, false)]
    public void RunTransitionOnlyAppendsTheMissingSakuraFourthSlot(
        bool hasCompleteRoute,
        bool canEnterFourthAct,
        bool currentRoomIsVictoryRoom,
        int currentActIndex,
        int actCount,
        bool expected) =>
        Assert.Equal(
            expected,
            SakuraFourthActRunTransition.ShouldAppendSlot(
                hasCompleteRoute,
                canEnterFourthAct,
                currentRoomIsVictoryRoom,
                currentActIndex,
                actCount));

    [Theory]
    [InlineData(true, true, true, 2, 3, true)]
    [InlineData(true, true, true, 2, 4, false)]
    [InlineData(true, true, false, 2, 3, false)]
    [InlineData(true, false, true, 2, 3, false)]
    [InlineData(false, true, true, 2, 3, false)]
    [InlineData(true, true, true, 1, 3, false)]
    public void TerminalEndpointsRouteTheFinalFourthActToTheArchitect(
        bool isSakuraFourthAct,
        bool isDarkEncounter,
        bool isBossRoom,
        int currentActIndex,
        int actCount,
        bool expected)
    {
        ActModel act = isSakuraFourthAct ? new SakuraFourthAct() : new Glory();
        EncounterModel encounter = isDarkEncounter ? new DarkEncounter() : new WindyEncounter();
        var current = new MapCoord { col = 0, row = 3 };
        var boss = new MapCoord { col = 0, row = 3 };

        Assert.Equal(
            expected,
            SakuraFourthActTerminalTransition.ShouldRouteToArchitect(
                act,
                encounter,
                shouldGiveRewards: false,
                isBossRoom ? RoomType.Boss : RoomType.Elite,
                currentActIndex,
                actCount,
                current,
                boss));

        if (expected)
        {
            Assert.True(SakuraFourthActTerminalTransition.ShouldRouteToArchitect(
                new SakuraFourthAct(),
                new LightEncounter(),
                shouldGiveRewards: false,
                RoomType.Boss,
                currentActIndex: 2,
                actCount: 3,
                current,
                boss));
        }
    }

    [Fact]
    public void TerminalDarkRejectsRewardGivingOrNonTerminalCoordinates()
    {
        var act = new SakuraFourthAct();
        var encounter = new DarkEncounter();
        var boss = new MapCoord { col = 0, row = 3 };

        Assert.False(SakuraFourthActTerminalTransition.ShouldRouteToArchitect(
            act,
            encounter,
            shouldGiveRewards: true,
            RoomType.Boss,
            currentActIndex: 2,
            actCount: 3,
            currentMapCoord: boss,
            bossMapCoord: boss));
        Assert.False(SakuraFourthActTerminalTransition.ShouldRouteToArchitect(
            act,
            encounter,
            shouldGiveRewards: false,
            RoomType.Boss,
            currentActIndex: 2,
            actCount: 3,
            currentMapCoord: new MapCoord { col = 1, row = 3 },
            bossMapCoord: boss));
    }

    [Fact]
    public void FourthActSettingUsesOneDefaultOffRitsuToggle()
    {
        var page = SakuraModConfig.BuildSettingsPageForTests();
        var section = Assert.Single(
            page.Sections,
            static section => section.Id == SakuraModConfig.GameplaySectionId);
        var toggle = Assert.IsType<ToggleModSettingsEntryDefinition>(Assert.Single(section.Entries));
        var defaultBinding = Assert.IsAssignableFrom<IDefaultModSettingsValueBinding<bool>>(toggle.Binding);

        Assert.False(new SakuraModConfig().EnableFourthAct);
        Assert.Equal(SakuraModConfig.FourthActToggleId, toggle.Id);
        Assert.False(defaultBinding.CreateDefaultValue());

        foreach (var locale in new[] { "eng", "zhs", "jpn" })
        {
            var relativePath = $"SakuraMod/localization/{locale}/settings_ui.json";
            var settings = JsonSerializer.Deserialize<Dictionary<string, string>>(
                File.ReadAllText(RegressionTestHarness.FindRepoFile(relativePath)))
                ?? throw new InvalidOperationException($"Could not parse {relativePath}.");
            Assert.False(string.IsNullOrWhiteSpace(settings[SakuraModConfig.FourthActTitleKey]));
            Assert.False(string.IsNullOrWhiteSpace(settings[SakuraModConfig.FourthActDescriptionKey]));
        }
    }

    [Fact]
    public void FourthActTitleIsLocalizedInAllSupportedLocales()
    {
        const string key = "SAKURA_MOD_ACT_SAKURA_FOURTH_ACT.title";
        Assert.Contains(key, File.ReadAllText(RegressionTestHarness.FindRepoFile(
            "SakuraMod/localization/eng/acts.json")));
        Assert.Contains(key, File.ReadAllText(RegressionTestHarness.FindRepoFile(
            "SakuraMod/localization/zhs/acts.json")));
        Assert.Contains(key, File.ReadAllText(RegressionTestHarness.FindRepoFile(
            "SakuraMod/localization/jpn/acts.json")));
    }

    [Fact]
    public void CompletenessUsesEncounterRoomTypesAndAuthoritativeCardElements()
    {
        var complete = Route(SakuraElement.Wind, SourceCardIdentity.Fly, SourceCardIdentity.Windy);
        var wrongElement = Route(SakuraElement.Water, SourceCardIdentity.Fly, SourceCardIdentity.Windy);
        var missingEndpoint = new FourthActRouteDefinition(
            SakuraElement.Wind,
            FourthActRouteCatalog.Wind.EliteCandidates,
            FourthActRouteCatalog.Wind.ElementalBoss,
            new(FourthActEndpoint.Dark, null));

        Assert.True(FourthActRouteResolver.Resolve([complete]).HasCompleteRoutes);
        Assert.False(FourthActRouteResolver.Resolve([wrongElement]).HasCompleteRoutes);
        Assert.False(FourthActRouteResolver.Resolve([missingEndpoint]).HasCompleteRoutes);
    }

    [Fact]
    public void RouteDefinitionDefersResolutionUntilTheRuntimeSeam()
    {
        var route = Route(SakuraElement.Wind, SourceCardIdentity.Fly, SourceCardIdentity.Windy);
        var unresolved = new FourthActRouteResolutionContext(
            static _ => null,
            static _ => null);
        var resolved = new FourthActRouteResolutionContext(
            static encounterType => encounterType == typeof(FlyEncounter)
                ? RoomType.Elite
                : encounterType == typeof(WindyEncounter)
                    ? RoomType.Boss
                    : null,
            static identity => identity is SourceCardIdentity.Fly or SourceCardIdentity.Windy
                ? SakuraElementSet.Wind
                : null);

        Assert.Empty(FourthActRouteResolver.Resolve([route], unresolved).CompleteRoutes);
        var successfulResolution = FourthActRouteResolver.Resolve([route], resolved);
        Assert.Single(successfulResolution.CompleteRoutes);
        Assert.Empty(successfulResolution.Diagnostics);
    }

    [Fact]
    public void RouteResolutionReportsIncompleteRouteDiagnostics()
    {
        var route = new FourthActRouteDefinition(
            SakuraElement.Water,
            [new(typeof(FlyEncounter), SourceCardIdentity.Fly)],
            null,
            new(FourthActEndpoint.Dark, null));
        var resolution = FourthActRouteResolver.Resolve(
            [route],
            new FourthActRouteResolutionContext(
                static _ => RoomType.Elite,
                static _ => SakuraElementSet.Wind));

        Assert.Empty(resolution.CompleteRoutes);
        Assert.Contains(resolution.Diagnostics, diagnostic => diagnostic.Code == "elite-element-mismatch");
        Assert.Contains(resolution.Diagnostics, diagnostic => diagnostic.Code == "elemental-boss-missing");
        Assert.Contains(resolution.Diagnostics, diagnostic => diagnostic.Code == "endpoint-missing");
    }

    [Fact]
    public void CompleteRoutesHaveStableElementOrder()
    {
        var routes = new[]
        {
            Route(SakuraElement.Earth, SourceCardIdentity.Earthy, SourceCardIdentity.Earthy),
            Route(SakuraElement.Fire, SourceCardIdentity.Firey, SourceCardIdentity.Firey),
            Route(SakuraElement.Water, SourceCardIdentity.Watery, SourceCardIdentity.Watery),
            Route(SakuraElement.Wind, SourceCardIdentity.Fly, SourceCardIdentity.Windy)
        };

        Assert.Equal(
            [SakuraElement.Wind, SakuraElement.Water, SakuraElement.Fire, SakuraElement.Earth],
            FourthActRouteCatalog.CompleteRoutesFrom(routes).Select(static route => route.Element));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void NativeMapForkMatchesCompleteRouteCount(int routeCount)
    {
        var routes = new[]
        {
            Route(SakuraElement.Wind, SourceCardIdentity.Fly, SourceCardIdentity.Windy),
            Route(SakuraElement.Water, SourceCardIdentity.Watery, SourceCardIdentity.Watery),
            Route(SakuraElement.Fire, SourceCardIdentity.Firey, SourceCardIdentity.Firey),
            Route(SakuraElement.Earth, SourceCardIdentity.Earthy, SourceCardIdentity.Earthy)
        };
        var map = new SakuraFourthActMap(routes.Take(routeCount));

        Assert.Equal(MapPointType.Ancient, map.StartingMapPoint.PointType);
        Assert.Equal(MapPointType.Shop, map.MerchantMapPoint.PointType);
        Assert.Equal(routeCount, map.MerchantMapPoint.Children.Count);
        Assert.Equal(routeCount == 1 ? 1 : routeCount * 2 - 1, map.GetColumnCount());
        Assert.All(map.MerchantMapPoint.Children, elite =>
        {
            Assert.Equal(MapPointType.Elite, elite.PointType);
            var elementalBoss = Assert.Single(elite.Children);
            Assert.Equal(MapPointType.Boss, elementalBoss.PointType);
            var restSite = Assert.Single(elementalBoss.Children);
            Assert.Equal(MapPointType.RestSite, restSite.PointType);
            Assert.Same(map.BossMapPoint, Assert.Single(restSite.Children));
            Assert.NotNull(map.RouteAt(restSite.coord));
        });
    }

    [Fact]
    public void MapRejectsZeroIncompleteOrExcessRoutes()
    {
        var complete = Route(SakuraElement.Wind, SourceCardIdentity.Fly, SourceCardIdentity.Windy);

        Assert.Throws<ArgumentException>(() => new SakuraFourthActMap([]));
        var incomplete = new[]
        {
            new FourthActRouteDefinition(
                SakuraElement.Wind,
                FourthActRouteCatalog.Wind.EliteCandidates,
                FourthActRouteCatalog.Wind.ElementalBoss,
                new(FourthActEndpoint.Dark, null))
        };
        Assert.Throws<ArgumentException>(() => new SakuraFourthActMap(incomplete));
        Assert.Throws<ArgumentException>(() => new SakuraFourthActMap(Enumerable.Repeat(complete, 5)));
    }

    [Fact]
    public void NativeSerializationRoundTripPreservesTheFork()
    {
        var map = new SakuraFourthActMap(
        [
            Route(SakuraElement.Wind, SourceCardIdentity.Fly, SourceCardIdentity.Windy),
            Route(SakuraElement.Water, SourceCardIdentity.Watery, SourceCardIdentity.Watery)
        ]);

        var restored = new SavedActMap(SerializableActMap.FromActMap(map));
        var merchant = restored.GetPoint(map.MerchantMapPoint.coord)!;

        Assert.Equal(MapPointType.Shop, merchant.PointType);
        Assert.Equal(2, merchant.Children.Count);
        Assert.All(merchant.Children, elite =>
        {
            var elementalBoss = Assert.Single(elite.Children);
            var restSite = Assert.Single(elementalBoss.Children);
            Assert.Same(restored.BossMapPoint, Assert.Single(restSite.Children));
        });
    }

    [Fact]
    public void SaveCompatibilityNormalizesOmittedFourthActRoomCollections()
    {
        var rooms = new SerializableRoomSet
        {
            EventIds = null!,
            NormalEncounterIds = null!,
            EliteEncounterIds = null!
        };

        SakuraFourthActSaveCompatibility.NormalizeRoomCollections(rooms);

        Assert.Empty(rooms.EventIds);
        Assert.Empty(rooms.NormalEncounterIds);
        Assert.Empty(rooms.EliteEncounterIds);
    }

    private static FourthActRouteDefinition Route(
        SakuraElement element,
        SourceCardIdentity eliteIdentity,
        SourceCardIdentity bossIdentity) =>
        new(
            element,
            [new(typeof(FlyEncounter), eliteIdentity)],
            new(typeof(WindyEncounter), bossIdentity),
            new(FourthActEndpoint.Dark, typeof(WindyEncounter)));
}
