using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Runs.History;
using MegaCrit.Sts2.Core.Saves;
using SakuraMod.SakuraModCode.Character;
using STS2RitsuLib;
using STS2RitsuLib.Compat;
using STS2RitsuLib.Content;
using STS2RitsuLib.RunData;
using STS2RitsuLib.Settings;
using STS2RitsuLib.Telemetry;
using SakuraCharacterModel = SakuraMod.SakuraModCode.Character.ClassicSakura;

namespace SakuraMod.SakuraModCode.Telemetry;

internal static class SakuraTelemetry
{
    internal const string ApplicantId = MainFile.ModId;
    internal const string RunHistoryRequestId = "run_history";
    internal const string BalanceRunContributionId = "balance_run";
    internal const string EndpointUrl = "https://telemetry.cyb1.org/v1/ritsulib/batch";
    internal const string PublicWriteCredential = "sakuramod-balance-v2";

    private const string DisplayName = "SakuraMod";
    private const string ConsentDescriptionKey = "SAKURAMOD-TELEMETRY_CONSENT.description";
    private const string ConsentDescriptionFallback = "Sends your completed Standard- and Dread-mode run history for Kinomoto Sakura and the vanilla characters in solo and multiplayer games, your card choices and their definitions, aggregate card draw counts, an opaque run key, exact ascension and party size, SakuraMod version, and loaded gameplay Mod ids/versions for balance diagnostics. Vanilla character runs serve as the balance baseline. Multiplayer reports contain only your player data and join the same balance statistics. SakuraMod adds no card-play data, card text, local path, or personal identifier.";
    internal const string RunHistoryEventName = "run_history.completed";
    internal const string RunSavedDataKey = "balance_run_v1";

    internal static readonly string SakuraCharacterEntry =
        ModContentRegistry.GetCompoundId(MainFile.ModId, "CHARACTER", SakuraCharacterModel.CharacterId);

    // Vanilla characters report as the balance baseline (ADR 0058). These are
    // ModelId entries, not type references, so one build covers 0.111.1 and
    // 0.114.0 (FOOL). Other Mod characters stay excluded; a new vanilla
    // character needs an entry here.
    internal static readonly IReadOnlySet<string> VanillaCharacterEntries = new HashSet<string>(StringComparer.Ordinal)
    {
        "IRONCLAD", "SILENT", "REGENT", "NECROBINDER", "DEFECT", "FOOL"
    };

    private static RunSavedData<BalanceRunIdentity>? _runData;
    private static bool _registered;

    public static void Register()
    {
        if (_registered)
            return;

        try
        {
            _runData = RitsuLibFramework.GetRunSavedDataStore(MainFile.ModId).Register(
                RunSavedDataKey,
                BalanceRunIdentity.Create,
                new RunSavedDataOptions
                {
                    SchemaVersion = 1,
                    WritePolicy = RunSavedDataWritePolicy.WhenSet
                });
            SakuraTelemetryPlayerReport.Register();
            RitsuLibFramework.SubscribeLifecycle<RunSavedDataLobbyStagingEvent>(
                static evt =>
                {
                    if (evt.IsHost && evt.Reason == RunSavedDataLobbyStagingReason.Committing)
                        _runData.Lobby.Set(evt.Lobby, BalanceRunIdentity.Create());
                }, replayCurrentState: false);
            RitsuLibFramework.RegisterTelemetryContributionProvider(new SakuraBalanceRunContributionProvider());
            RitsuLibFramework.RegisterTelemetryApplicant(CreateApplicant());
            SakuraTelemetryRunHooks.Register();
            _registered = true;
            SakuraTelemetryCoverage.TryCaptureSessionStarted();
        }
        catch (Exception exception)
        {
            MainFile.Logger.Warn($"SakuraMod telemetry registration failed: {exception.Message}");
        }
    }

    internal static TelemetryApplicant CreateApplicant() =>
        CreateApplicant(CreateAdapter());

    internal static TelemetryApplicant CreateApplicant(ITelemetryAdapter adapter) =>
        new()
        {
            ApplicantId = ApplicantId,
            OwnerModId = MainFile.ModId,
            DisplayName = DisplayName,
            Adapter = adapter,
            Requests =
            [
                TelemetryRequest.RunHistoryFiltered(
                    ModSettingsText.LocString("settings_ui", ConsentDescriptionKey, ConsentDescriptionFallback),
                    captureFilter: ShouldCaptureBalanceTelemetry,
                    sharedContributionSubscriptions: [BalanceRunContributionId])
            ]
        };

    internal static ITelemetryAdapter CreateAdapter() =>
        new InstallTokenHttpTelemetryAdapter(
            EndpointUrl,
            PublicWriteCredential,
            ApplicantId,
            new GodotInstallTokenStore(),
            HttpClientTelemetryTransport.Shared,
            static message => MainFile.Logger.Warn(message));

    internal static bool ShouldCaptureBalanceTelemetry(TelemetryCaptureContext context)
    {
        if (context.SourceData is RunEndedEvent runEndedEvent)
            return runEndedEvent.Run.Players.Count == 1 && IsTelemetrySerializableRun(runEndedEvent.Run);
        if (context.SourceData is not null)
            return false;
        return context.EventName == RunHistoryEventName
            ? SakuraTelemetryTerminalCapture.IsCapturingTerminal
            : context.EventName is SakuraTelemetryCoverage.SessionStartedEventName
                or SakuraTelemetryCoverage.CoverageEventName;
    }

    internal static bool IsTelemetrySerializableRun(SerializableRun? run) =>
        IsTelemetrySerializableRun(run, LocalContext.NetId);

    internal static bool IsTelemetrySerializableRun(SerializableRun? run, ulong? localPlayerId) =>
        run is { IsCustomGame: false, Players.Count: > 0 }
        && IsTelemetryGameMode(run.GameMode)
        && IsTelemetryCharacterId((localPlayerId is { } id
            ? run.Players.FirstOrDefault(player => player.NetId == id)
            : run.Players.Count == 1 ? run.Players[0] : null)?.CharacterId);

    internal static bool IsEligibleRun(RunState? runState) =>
        runState is { IsCustomGame: false, Players.Count: > 0 }
        && IsTelemetryGameMode(runState.GameMode)
        && IsTelemetryCharacterId(LocalPlayer(runState)?.Character.Id);

    internal const string DreadGameModeName = "Dread";

    // Public 0.107 has no GameMode.Dread and reuses its ordinal for Custom, so match the name.
    internal static bool IsTelemetryGameMode(GameMode gameMode) =>
        gameMode == GameMode.Standard || gameMode.ToString() == DreadGameModeName;

    internal static Player? LocalPlayer(RunState runState) =>
        LocalContext.NetId is { } id ? runState.Players.FirstOrDefault(player => player.NetId == id)
            : runState.Players.Count == 1 ? runState.Players[0] : null;

    internal static bool IsTelemetryCharacterId(ModelId? characterId) =>
        IsTelemetryCharacterIdEntry(characterId?.Entry);

    internal static bool IsTelemetryCharacterIdEntry(string? characterEntry) =>
        IsSakuraCharacterIdEntry(characterEntry)
        || characterEntry is not null && VanillaCharacterEntries.Contains(characterEntry);

    internal static bool IsSakuraCharacterIdEntry(string? characterEntry) =>
        characterEntry == SakuraCharacterEntry;

    internal static BalanceRunIdentity? ResolveRunData(RunState runState)
    {
        if (_runData is null || !IsEligibleRun(runState))
            return null;

        if (runState.Players.Count > 1)
        {
            // The host stages only an opaque team key; each consenting client owns its counters locally.
            if (_runData.TryGet(runState, out var team) && team.IsValid())
                return SakuraTelemetryPlayerReport.Resolve(team.RunKey, LocalPlayer(runState)!.NetId);
            MainFile.Logger.Warn("Multiplayer telemetry has no saved team identity; start a new multiplayer run to enable capture.");
            return null;
        }

        if (_runData.TryGet(runState, out var existing))
            return existing.IsValid() ? existing : null;

        var created = BalanceRunIdentity.Create();
        _runData.Set(runState, created);
        return created;
    }

    internal static void PersistRunData(RunState runState, BalanceRunIdentity data)
    {
        if (runState.Players.Count > 1)
        {
            SakuraTelemetryPlayerReport.Persist(data);
            return;
        }
        if (_runData is not null)
            _runData.Set(runState, data);
    }

    internal static SakuraTelemetryRunContext BuildRunContext(RunState runState, string runKey)
    {
        var mods = SakuraTelemetryContract.GameplayMods(RitsuModManager.GetKnownMods());
        return new SakuraTelemetryRunContext(
            SakuraTelemetryContract.Version,
            runKey,
            SakuraTelemetryContract.SakuraModVersion(mods),
            runState.AscensionLevel,
            1,
            runState.GameMode.ToString(),
            mods);
    }

    internal static void LogCaptureFailure(string phase, Exception exception) =>
        MainFile.Logger.Warn($"SakuraMod telemetry {phase} capture failed: {exception.Message}");

    internal static bool TryExecute(Action action, Action<Exception> onFailure)
    {
        try
        {
            action();
            return true;
        }
        catch (Exception exception)
        {
            try
            {
                onFailure(exception);
            }
            catch
            {
                // Telemetry diagnostics must not turn an optional capture failure into a gameplay failure.
            }
            return false;
        }
    }
}

internal static class SakuraTelemetryRunHooks
{
    private const string RunHookId = "SakuraMod.Telemetry.Run";
    private static readonly ConditionalWeakTable<RunState, SakuraTelemetryRunHook> Hooks = new();
    private static SakuraTelemetryRunHook? _activeHook;
    private static bool _registered;

    public static void Register()
    {
        if (_registered)
            return;

        ModHelper.SubscribeForRunStateHooks(
            RunHookId,
            HooksForRunState);
        RitsuLibFramework.SubscribeLifecycle<RunStartedEvent>(
            static evt => Activate(evt.RunState),
            replayCurrentState: false);
        RitsuLibFramework.SubscribeLifecycle<RunLoadedEvent>(
            static evt => Activate(evt.RunState),
            replayCurrentState: false);
        RitsuLibFramework.SubscribeLifecycle<RunEndedEvent>(
            static evt => SakuraTelemetry.TryExecute(
                () => _activeHook?.CaptureMultiplayerEnd(evt),
                exception => SakuraTelemetry.LogCaptureFailure("multiplayer completion", exception)),
            replayCurrentState: false);
        _registered = true;
    }

    internal static bool CanObserveRewards(RunState runState) =>
        Hooks.TryGetValue(runState, out var hook) && hook.CanObserveRewards;

    internal static void RecordRewardChoices(RunState runState, IReadOnlyList<SakuraTelemetryRewardChoice> choices)
    {
        if (Hooks.TryGetValue(runState, out var hook)) hook.RecordRewardChoices(choices);
    }

    internal static JsonNode? BuildActiveContribution(JsonNode? basePayload) =>
        _activeHook?.BuildContribution(basePayload);

    internal static void ObserveTerminal(RunState? runState)
    {
        if (runState is not null && Hooks.TryGetValue(runState, out var hook))
            hook.ObserveTerminal();
    }

    private static IEnumerable<AbstractModel> HooksForRunState(RunState runState)
    {
        Activate(runState);
        return _activeHook is null ? [] : [_activeHook];
    }

    private static void Activate(RunState runState)
    {
        SakuraTelemetryRunHook? hook = null;
        try
        {
            if (!SakuraTelemetry.IsEligibleRun(runState))
            {
                _activeHook = null;
                return;
            }

            hook = Hooks.GetValue(runState, SakuraTelemetryRunHook.CreateForRun);
            _activeHook = hook;
            hook.Activate();
        }
        catch (Exception exception)
        {
            hook?.Disable();
            _activeHook = null;
            SakuraTelemetry.LogCaptureFailure("run activation", exception);
        }
    }
}

internal sealed class SakuraBalanceRunContributionProvider : ITelemetryContributionProvider
{
    public string ContributorModId => MainFile.ModId;
    public string ContributionId => SakuraTelemetry.BalanceRunContributionId;
    public TelemetryDataCategory Category => TelemetryDataCategory.RunHistory;
    public TelemetryContributionVisibility Visibility => TelemetryContributionVisibility.PrivateToApplicant;

    public JsonNode? Build(TelemetryContributionContext context)
    {
        if (context.ApplicantId != SakuraTelemetry.ApplicantId
            || context.RequestId != SakuraTelemetry.RunHistoryRequestId
            || context.EventName != SakuraTelemetry.RunHistoryEventName)
            return null;

        try
        {
            return SakuraTelemetryTerminalCapture.IsCapturingTerminal
                ? SakuraTelemetryTerminalCapture.BuildTerminalContribution(context.BasePayload)
                : SakuraTelemetryRunHooks.BuildActiveContribution(context.BasePayload);
        }
        catch (Exception exception)
        {
            SakuraTelemetry.LogCaptureFailure("run history contribution", exception);
            return null;
        }
    }
}

internal sealed class SakuraTelemetryRunHook : AbstractModel
{
    private RunState? _runState;
    private SakuraTelemetryUsageAccumulator _usage = new();
    private BalanceRunIdentity? _runData;
    private SakuraTelemetryRunContext? _context;
    private SakuraTelemetryCoverageAccumulator _coverage = new();
    private bool _activated;
    private bool _captureBalance;
    private bool _terminalCoverageSent;

    // ModelDb constructs every mod-owned AbstractModel through a public parameterless constructor.
    public SakuraTelemetryRunHook()
    {
    }

    internal static SakuraTelemetryRunHook CreateForRun(RunState runState)
    {
        var hook = (SakuraTelemetryRunHook)ModelDb
            .GetById<SakuraTelemetryRunHook>(ModelDb.GetId<SakuraTelemetryRunHook>())
            .MutableClone();
        hook._runState = runState;
        return hook;
    }

    public override bool ShouldReceiveCombatHooks => true;

    private RunState BoundRunState => _runState
        ?? throw new InvalidOperationException("The canonical telemetry hook is not bound to a run.");

    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _runState = null;
        _usage = new SakuraTelemetryUsageAccumulator();
        _runData = null;
        _context = null;
        _coverage = new SakuraTelemetryCoverageAccumulator();
        _activated = false;
        _captureBalance = false;
        _terminalCoverageSent = false;
    }

    internal void Activate()
    {
        if (_activated)
            return;

        _activated = true;
        var client = RitsuLibFramework.GetTelemetryClient(SakuraTelemetry.ApplicantId);
        _captureBalance = client.IsEnabled(SakuraTelemetry.RunHistoryRequestId);
        if (!_captureBalance)
            return;

        _runData = SakuraTelemetry.ResolveRunData(BoundRunState);
        if (_runData is null)
        {
            _captureBalance = false;
            return;
        }

        _usage.Restore(_runData.Usage);
        _context = _runData.Context ?? SakuraTelemetry.BuildRunContext(BoundRunState, _runData.RunKey);
        _runData.Context = _context;
        _runData.ContextChecksum = SakuraTelemetryContract.ContextChecksum(_context);
        SakuraTelemetry.PersistRunData(BoundRunState, _runData);
        SakuraTelemetryCoverage.TryCaptureSessionStarted();
        EmitCoverage(SakuraTelemetryCoverage.StageStarted);
    }

    internal void Disable()
    {
        _captureBalance = false;
    }

    public override Task BeforeCombatStart()
    {
        Guard("combat start", () =>
        {
            if (!_captureBalance)
                return;

            var deck = SakuraTelemetry.LocalPlayer(BoundRunState)!.Deck.Cards
                .Select(static card => SakuraTelemetryCardClassifier.TryClassify(card, out var info)
                    ? (Valid: true, Instance: (object)card, Card: info)
                    : default)
                .Where(static item => item.Valid)
                .Select(static item => (item.Instance, item.Card));
            _usage.BeginCombat(deck);
        });
        return Task.CompletedTask;
    }

    public override Task AfterCardGeneratedForCombat(CardModel card, Player? creator)
    {
        Guard("card generated", () =>
        {
            if (_captureBalance && IsLocalCard(card) && SakuraTelemetryCardClassifier.TryClassify(card, out var info))
                _usage.RecordGenerated(card, info);
        });
        return Task.CompletedTask;
    }

    public override Task AfterCardDrawn(PlayerChoiceContext choiceContext, CardModel card, bool fromHandDraw)
    {
        Guard("card draw", () =>
        {
            if (_captureBalance && IsLocalCard(card) && SakuraTelemetryCardClassifier.TryClassify(card, out var info))
                _usage.RecordDraw(card, info);
        });
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        Guard("combat end", () =>
        {
            if (!_captureBalance || _runData is null)
                return;

            _usage.EndCombat();
            _runData.Usage = _usage.Snapshot();
            SakuraTelemetry.PersistRunData(BoundRunState, _runData);
        });
        return Task.CompletedTask;
    }

    internal bool CanObserveRewards => _captureBalance && _runData is not null
        && RitsuLibFramework.GetTelemetryClient(SakuraTelemetry.ApplicantId).IsEnabled(SakuraTelemetry.RunHistoryRequestId);

    private bool IsLocalCard(CardModel card) =>
        card.Owner == SakuraTelemetry.LocalPlayer(BoundRunState);

    internal void CaptureMultiplayerEnd(RunEndedEvent evt)
    {
        if (!_captureBalance || _runData is null || BoundRunState.Players.Count <= 1
            || !SakuraTelemetry.IsTelemetrySerializableRun(evt.Run)) return;
        _runData.Usage = _usage.Snapshot();
        SakuraTelemetry.PersistRunData(BoundRunState, _runData);
        SakuraTelemetryTerminalCapture.CapturePlayerRun(evt.Run, _runData,
            SakuraTelemetry.LocalPlayer(BoundRunState)!.NetId, evt.IsVictory, evt.IsAbandoned,
            "multiplayer_run_ended");
    }

    internal void RecordRewardChoices(IReadOnlyList<SakuraTelemetryRewardChoice> choices)
    {
        if (!CanObserveRewards || _runData is null) return;
        _runData.RewardChoices ??= [];
        foreach (var choice in choices)
        {
            // Nested native rewards may resolve while an outer reward awaits selection.
            // A history position already observed by the inner reward keeps its evidence.
            if (_runData.RewardChoices.Any(existing => existing.Floor == choice.Floor
                    && (choice.HistoryIndex >= 0
                        ? existing.HistoryIndex == choice.HistoryIndex
                        : existing.HistoryIndex < 0 && existing.GainedIndex == choice.GainedIndex))) continue;
            if (_runData.RewardChoices.Count >= 4096)
                throw new InvalidOperationException("Reward telemetry reached its bounded observation limit.");
            _runData.RewardChoices.Add(choice);
        }
        SakuraTelemetry.PersistRunData(BoundRunState, _runData);
    }

    internal JsonNode? BuildContribution(JsonNode? basePayload)
    {
        if (!_captureBalance || _runData is null || _context is null)
            return null;

        _runData.Usage = _usage.Snapshot();
        SakuraTelemetry.PersistRunData(BoundRunState, _runData);
        var currentVersion = SakuraTelemetryContract.SakuraModVersion(
            SakuraTelemetryContract.GameplayMods(RitsuModManager.GetKnownMods()));
        var contribution = SakuraTelemetryReport.Build(_runData, basePayload,
            reference => _context.SakuraModVersion == currentVersion ? SakuraTelemetryReport.Resolve(reference) : null,
            includeCatalogCards: true);
        return contribution;
    }

    internal void ObserveTerminal()
    {
        if (_terminalCoverageSent || !_captureBalance || _runData is null)
            return;

        _terminalCoverageSent = true;
        EmitCoverage(SakuraTelemetryCoverage.StageTerminalAttempted);
        _runData.Usage = _usage.Snapshot();
        SakuraTelemetry.PersistRunData(BoundRunState, _runData);
    }

    private void EmitCoverage(string stage)
    {
        if (_runData is null)
            return;

        SakuraTelemetry.TryExecute(
            () =>
            {
                var client = RitsuLibFramework.GetTelemetryClient(SakuraTelemetry.ApplicantId);
                SakuraTelemetryCoverage.CaptureIfEnabled(
                    client,
                    SakuraTelemetryCoverage.CoverageEventName,
                    SakuraTelemetryCoverage.BuildCoveragePayload(
                        _runData.RunKey,
                        stage,
                        BoundRunState.GameMode.ToString(),
                        1, 1, _coverage),
                    properties: new Dictionary<string, object?>
                    {
                        ["report_scope"] = "player", ["party_player_count"] = BoundRunState.Players.Count
                    });
            },
            exception =>
            {
                _coverage.RecordFailure(SakuraTelemetryCoverage.ClassifyFailure(exception));
                SakuraTelemetry.LogCaptureFailure("coverage " + stage, exception);
            });
    }

    private static void Guard(string phase, Action action)
        => SakuraTelemetry.TryExecute(action, exception => SakuraTelemetry.LogCaptureFailure(phase, exception));
}
