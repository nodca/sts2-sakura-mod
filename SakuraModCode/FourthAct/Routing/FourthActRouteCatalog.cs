using MegaCrit.Sts2.Core.Models;
using SakuraMod.SakuraModCode.Cards;
using SakuraMod.SakuraModCode.Character;
using SakuraMod.SakuraModCode.FourthAct.Dark.Encounters;
using SakuraMod.SakuraModCode.FourthAct.Earth.Encounters;
using SakuraMod.SakuraModCode.FourthAct.Fire.Encounters;
using SakuraMod.SakuraModCode.FourthAct.Water.Encounters;
using SakuraMod.SakuraModCode.FourthAct.Wind.Encounters;

namespace SakuraMod.SakuraModCode.FourthAct.Routing;

// The four elemental routes: which encounters each offers, the Source Card each reward grants,
// and the endpoint it leads to. Monster registration reads the monsters those encounters declare.
public static class FourthActRouteCatalog
{
    internal static FourthActRouteDefinition Wind { get; } = new(
        SakuraElement.Wind,
        [new(typeof(FlyEncounter), SourceCardIdentity.Fly), new(typeof(IllusionEncounter), SourceCardIdentity.Illusion)],
        new(typeof(WindyEncounter), SourceCardIdentity.Windy),
        new(FourthActEndpoint.Dark, typeof(DarkEncounter)));

    internal static FourthActRouteDefinition Water { get; } = new(
        SakuraElement.Water,
        [new(typeof(FreezeEncounter), SourceCardIdentity.Freeze), new(typeof(RainEncounter), SourceCardIdentity.Rain)],
        new(typeof(WateryEncounter), SourceCardIdentity.Watery),
        new(FourthActEndpoint.Dark, typeof(DarkEncounter)));

    internal static FourthActRouteDefinition Fire { get; } = new(
        SakuraElement.Fire,
        [new(typeof(SwordEncounter), SourceCardIdentity.Sword), new(typeof(LibraEncounter), SourceCardIdentity.Libra)],
        new(typeof(FireyEncounter), SourceCardIdentity.Firey),
        new(FourthActEndpoint.Light, typeof(LightEncounter)));

    internal static FourthActRouteDefinition Earth { get; } = new(
        SakuraElement.Earth,
        [new(typeof(ShadowEncounter), SourceCardIdentity.Shadow), new(typeof(WoodEncounter), SourceCardIdentity.Wood)],
        new(typeof(EarthyEncounter), SourceCardIdentity.Earthy),
        new(FourthActEndpoint.Light, typeof(LightEncounter)));

    internal static IReadOnlyList<FourthActRouteDefinition> DraftRoutes { get; } = [Wind, Water, Fire, Earth];

    public static IReadOnlyList<FourthActRouteDefinition> CompleteRoutes =>
        Resolve().CompleteRoutes;

    public static IReadOnlyList<Type> CompleteEncounterTypes =>
        Resolve().CompleteEncounterTypes;

    // The canonical model once ModelDb is ready; a fresh instance during registration and tests.
    internal static EncounterModel? EncounterModelOf(Type encounterType) =>
        ModelDb.GetByIdOrNull<EncounterModel>(ModelDb.GetId(encounterType))
        ?? Activator.CreateInstance(encounterType) as EncounterModel;

    // Dark or Light: whichever encounters the routes name as their endpoint.
    internal static bool IsEndpointEncounter(EncounterModel? encounter) =>
        encounter is not null
        && DraftRoutes.Any(route => route.Endpoint.EncounterType == encounter.GetType());

    // Every encounter the routes name: elites, bosses and endpoints alike.
    internal static IEnumerable<Type> EncounterTypes(IEnumerable<FourthActRouteDefinition> routes) =>
        routes.SelectMany(static route => route.EliteCandidates
                .Select(static encounter => encounter.EncounterType)
                .Concat(route.ElementalBoss is { } boss ? [boss.EncounterType] : [])
                .Concat(route.Endpoint.EncounterType is { } endpoint ? [endpoint] : []))
            .Distinct();

    // Monster types the route encounters declare, summons included, for registration.
    public static IReadOnlyList<Type> MonsterTypes =>
        EncounterTypes(DraftRoutes)
            .Select(EncounterModelOf)
            .OfType<FourthActEncounterTemplate>()
            .SelectMany(static encounter => encounter.MonsterTypes)
            .Distinct()
            .ToArray();

    internal static FourthActRouteResolution Resolve() =>
        FourthActRouteResolver.Resolve(DraftRoutes);

    internal static FourthActRouteEncounter? RewardEncounterFor(Type encounterType) =>
        Resolve().CompleteRoutes
            .SelectMany(static route => route.EliteCandidates
                .Append(route.ElementalBoss
                    ?? throw new InvalidOperationException("A complete fourth-act route requires an elemental boss.")))
            .FirstOrDefault(encounter => encounter.EncounterType == encounterType);

    public static IReadOnlyList<FourthActRouteDefinition> CompleteRoutesFrom(
        IEnumerable<FourthActRouteDefinition> routes) =>
        FourthActRouteResolver.Resolve(routes).CompleteRoutes;
}
