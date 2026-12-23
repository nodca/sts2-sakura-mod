using SakuraMod.TestProtocol;
using static SakuraMod.TestProtocol.SakuraMultiplayerScenarios;

namespace SakuraMod.RuntimeTests;

internal static class MultiplayerScenarioDispatcher
{
    private delegate Task<Dictionary<string, object?>> ExecuteScenario(
        SakuraTestRequest request,
        SakuraRuntimeEnvironment environment,
        RuntimeAssertionCollector assertions);

    private static readonly Lazy<Dictionary<string, ExecuteScenario>> Bindings = new(CreateBindings);

    public static async Task<(
        SakuraRuntimeEnvironment Environment,
        Dictionary<string, object?> Snapshots,
        List<string> Artifacts)> ExecuteAsync(
        SakuraTestRequest request,
        RuntimeAssertionCollector assertions)
    {
        var bindings = Bindings.Value;
        var environment = RuntimeEnvironmentCapture.Capture(request, assertions);
        RuntimeTestHost.WriteCheckpoint(
            request,
            "environment_verified",
            "Loaded runtime identities were verified before multiplayer setup.");
        if (!bindings.TryGetValue(request.ScenarioId, out var execute))
            throw new NotSupportedException(
                $"Multiplayer scenario '{request.ScenarioId}' is not implemented by this host.");

        var snapshots = await execute(request, environment, assertions);
        var artifacts = Directory.Exists(request.Multiplayer!.CoordinationRoot)
            ? Directory.EnumerateFiles(request.Multiplayer.CoordinationRoot)
                .Order(StringComparer.Ordinal)
                .ToList()
            : [];
        return (environment, snapshots, artifacts);
    }

    private static Dictionary<string, ExecuteScenario> CreateBindings()
    {
        var bindings = new Dictionary<string, ExecuteScenario>(StringComparer.Ordinal)
        {
            { ClowDefensivePowers, ClowDefensivePowersMultiplayerScenario.ExecuteAsync },
            { ClowSweetPartyEffect, ClowSweetPartyEffectMultiplayerScenario.ExecuteAsync },
            { ClowSilentHost, ClowDefensivePowerFocusedMultiplayerScenario.ExecuteAsync },
            { ClowSilentClient, ClowDefensivePowerFocusedMultiplayerScenario.ExecuteAsync },
            { ClowShieldHost, ClowDefensivePowerFocusedMultiplayerScenario.ExecuteAsync },
            { ClowShieldClient, ClowDefensivePowerFocusedMultiplayerScenario.ExecuteAsync },
            { ClowShieldWard, ClowDefensivePowerFocusedMultiplayerScenario.ExecuteAsync },
            { ClowTwinPlayCount, ClowTwinPlayCountMultiplayerScenario.ExecuteAsync },
            { KindnessExhaustReturn, KindnessExhaustReturnMultiplayerScenario.ExecuteAsync },
            { KindnessDreamAppearSync, KindnessDreamAppearMultiplayerScenario.ExecuteAsync },
            { SealedWandCharge, SealedWandChargeMultiplayerScenario.ExecuteAsync },
            { TurnEndDamageSync, TurnEndDamageSyncMultiplayerScenario.ExecuteAsync },
            { RepairJumpMirror, RepairJumpMirrorMultiplayerScenario.ExecuteAsync },
            { RepairJumpMirrorForeseer, RepairJumpMirrorMultiplayerScenario.ExecuteAsync },
            { RepairJumpMirrorThreePlayer, RepairJumpMirrorMultiplayerScenario.ExecuteAsync },
            { RepairJumpMirrorThreePlayerForeseer, RepairJumpMirrorMultiplayerScenario.ExecuteAsync },
            { RepairJumpMirrorThreePlayerKitLib, RepairJumpMirrorMultiplayerScenario.ExecuteAsync },
            { RepairJumpMirrorThreePlayerForeseerKitLib, RepairJumpMirrorMultiplayerScenario.ExecuteAsync },
            { RepairJumpMirrorThreePlayerRace, RepairJumpMirrorMultiplayerScenario.ExecuteAsync },
            { RepairJumpMirrorThreePlayerForeseerRace, RepairJumpMirrorMultiplayerScenario.ExecuteAsync },
            { RepairJumpMirrorThreePlayerChoiceRace, RepairJumpMirrorMultiplayerScenario.ExecuteAsync },
            { ThreePlayerDefensivePowers, ClowDefensivePowersMultiplayerScenario.ExecuteAsync },
            { ThreePlayerDeckLoad, ThreePlayerDeckLoadMultiplayerScenario.ExecuteAsync },
            { ThreePlayerMirrorCopy, ThreePlayerMirrorCopyMultiplayerScenario.ExecuteAsync },
        };

        var missing = All.Except(bindings.Keys, StringComparer.Ordinal).ToArray();
        var unknown = bindings.Keys.Except(All, StringComparer.Ordinal).ToArray();
        if (missing.Length != 0 || unknown.Length != 0)
            throw new InvalidOperationException(
                $"Invalid multiplayer scenario bindings. Missing: [{string.Join(", ", missing)}]. "
                + $"Unknown: [{string.Join(", ", unknown)}].");

        return bindings;
    }
}
