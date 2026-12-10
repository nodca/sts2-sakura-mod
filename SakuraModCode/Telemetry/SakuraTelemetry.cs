using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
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
    private const string ConsentDescriptionFallback = "Sends run records: starting deck, card choices, relics, ascension, and SakuraMod and gameplay Mod versions. Used only for balance tuning. Contains no personal information.";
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
            SakuraTelemetryRuns.Register();
            _registered = true;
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
        new SakuraHttpTelemetryAdapter(
            EndpointUrl,
            PublicWriteCredential,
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
            : context.EventName == SakuraTelemetryCoverage.EventName;
    }

    internal static bool IsTelemetrySerializableRun(SerializableRun? run) =>
        IsTelemetrySerializableRun(run, LocalContext.NetId);

    internal static bool IsTelemetrySerializableRun(SerializableRun? run, ulong? localPlayerId) =>
        run is { IsCustomGame: false, Players.Count: > 0 }
        && IsTelemetryGameMode(run.GameMode)
        && IsTelemetryCharacterId((localPlayerId is { } id
            ? run.Players.FirstOrDefault(player => player.NetId == id)
            : run.Players.Count == 1 ? run.Players[0] : null)?.CharacterId);

    internal const string DreadGameModeName = "Dread";

    // Public 0.107 has no GameMode.Dread and reuses its ordinal for Custom, so match the name.
    internal static bool IsTelemetryGameMode(GameMode gameMode) =>
        gameMode == GameMode.Standard || gameMode.ToString() == DreadGameModeName;

    internal static Player? LocalPlayer(RunState runState) =>
        LocalPlayer(runState, LocalContext.NetId);

    internal static Player? LocalPlayer(RunState runState, ulong? playerId) =>
        playerId is { } id ? runState.Players.FirstOrDefault(player => player.NetId == id)
            : runState.Players.Count == 1 ? runState.Players[0] : null;

    internal static bool IsTelemetryCharacterId(ModelId? characterId) =>
        IsTelemetryCharacterIdEntry(characterId?.Entry);

    internal static bool IsTelemetryCharacterIdEntry(string? characterEntry) =>
        IsSakuraCharacterIdEntry(characterEntry)
        || characterEntry is not null && VanillaCharacterEntries.Contains(characterEntry);

    internal static bool IsSakuraCharacterIdEntry(string? characterEntry) =>
        characterEntry == SakuraCharacterEntry;

    internal static BalanceRunIdentity? ResolveRunData(RunState runState, ulong reportingPlayerId)
    {
        if (_runData is null)
            return null;

        if (runState.Players.Count > 1)
        {
            // The host stages only an opaque team key; each consenting client keeps its report state locally.
            if (_runData.TryGet(runState, out var team) && team.IsValid())
                return SakuraTelemetryPlayerReport.Resolve(team.RunKey, reportingPlayerId);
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

internal static class SakuraTelemetryRuns
{
    private static readonly ConditionalWeakTable<RunState, SakuraTelemetryRun> Runs = new();
    private static SakuraTelemetryRun? _activeRun;
    private static bool _registered;

    public static void Register()
    {
        if (_registered)
            return;

        RitsuLibFramework.SubscribeLifecycle<RunStartedEvent>(
            static evt => Activate(evt.RunState, isNewRun: true),
            replayCurrentState: false);
        RitsuLibFramework.SubscribeLifecycle<RunLoadedEvent>(
            static evt => Activate(evt.RunState, isNewRun: false),
            replayCurrentState: false);
        RitsuLibFramework.SubscribeLifecycle<RunEndedEvent>(
            static evt => SakuraTelemetry.TryExecute(
                () => _activeRun?.CaptureMultiplayerEnd(evt),
                exception => SakuraTelemetry.LogCaptureFailure("multiplayer completion", exception)),
            replayCurrentState: false);
        _registered = true;
    }

    internal static bool CanObserveRewards(RunState runState) =>
        Runs.TryGetValue(runState, out var run) && run.CanObserveRewards;

    internal static void RecordRewardChoices(RunState runState, IReadOnlyList<SakuraTelemetryRewardChoice> choices)
    {
        if (Runs.TryGetValue(runState, out var run)) run.RecordRewardChoices(choices);
    }

    internal static JsonNode? BuildActiveContribution(JsonNode? basePayload) =>
        _activeRun?.BuildContribution(basePayload);

    internal static void ObserveTerminal(RunState? runState)
    {
        if (runState is not null && Runs.TryGetValue(runState, out var run))
            run.ObserveTerminal();
    }

    private static void Activate(RunState runState, bool isNewRun)
    {
        try
        {
            // RitsuLib publishes new/load during initialization. Native Launch
            // sets LocalContext.NetId later, but the net service is already bound.
            var player = SakuraTelemetry.LocalPlayer(runState, RunManager.Instance.NetService?.NetId);
            if (runState.IsCustomGame || !SakuraTelemetry.IsTelemetryGameMode(runState.GameMode)
                || player is null || !SakuraTelemetry.IsTelemetryCharacterId(player.Character.Id))
            {
                _activeRun = null;
                return;
            }

            var run = Runs.GetValue(runState, state => new SakuraTelemetryRun(state, player));
            run.Activate(isNewRun);
            _activeRun = run;
        }
        catch (Exception exception)
        {
            _activeRun = null;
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
                : SakuraTelemetryRuns.BuildActiveContribution(context.BasePayload);
        }
        catch (Exception exception)
        {
            SakuraTelemetry.LogCaptureFailure("run history contribution", exception);
            return null;
        }
    }
}

internal sealed class SakuraTelemetryRun(RunState runState, Player reportingPlayer)
{
    private BalanceRunIdentity? _runData;
    private bool _activated;
    private bool _terminalCoverageSent;
    private HashSet<(int Floor, bool IsHistory, int Index)>? _observedRewardPositions;

    internal void Activate(bool isNewRun)
    {
        if (_activated)
            return;

        _activated = true;
        var client = RitsuLibFramework.GetTelemetryClient(SakuraTelemetry.ApplicantId);
        if (!client.IsEnabled(SakuraTelemetry.RunHistoryRequestId)
            || SakuraTelemetry.ResolveRunData(runState, reportingPlayer.NetId) is not { } data)
            return;

        if (isNewRun && data.DeckEvidence is null)
            SakuraTelemetry.TryExecute(
                () => data.DeckEvidence = StartingDeck(),
                exception => SakuraTelemetry.LogCaptureFailure("starting deck", exception));

        data.Context ??= SakuraTelemetry.BuildRunContext(runState, data.RunKey);
        data.ContextChecksum = SakuraTelemetryContract.ContextChecksum(data.Context);
        SakuraTelemetry.PersistRunData(runState, data);
        _runData = data;
        EmitCoverage(SakuraTelemetryCoverage.StageStarted);
    }

    private IReadOnlyList<SakuraTelemetryCardInfo> StartingDeck()
    {
        var cards = new Dictionary<SakuraTelemetryCardReference, SakuraTelemetryCardInfo>();
        foreach (var card in reportingPlayer.Deck.Cards)
        {
            if (SakuraTelemetryCardClassifier.TryClassify(card, out var info))
                cards.TryAdd(new(info.CardId, info.UpgradeLevel), info);
        }
        return cards.Values.ToArray();
    }

    internal bool CanObserveRewards => _runData is not null
        && RitsuLibFramework.GetTelemetryClient(SakuraTelemetry.ApplicantId).IsEnabled(SakuraTelemetry.RunHistoryRequestId);

    internal void CaptureMultiplayerEnd(RunEndedEvent evt)
    {
        if (_runData is null || runState.Players.Count <= 1
            || !SakuraTelemetry.IsTelemetrySerializableRun(evt.Run, reportingPlayer.NetId)) return;
        SakuraTelemetryTerminalCapture.CapturePlayerRun(evt.Run, _runData,
            reportingPlayer.NetId, evt.IsVictory, evt.IsAbandoned,
            "multiplayer_run_ended");
    }

    internal void RecordRewardChoices(IReadOnlyList<SakuraTelemetryRewardChoice> choices)
    {
        if (choices.Count == 0 || !CanObserveRewards || _runData is null) return;
        if (MergeRewardChoices(_runData, choices, _observedRewardPositions ??= []))
            SakuraTelemetry.PersistRunData(runState, _runData);
    }

    internal static bool MergeRewardChoices(BalanceRunIdentity runData, IReadOnlyList<SakuraTelemetryRewardChoice> choices,
        HashSet<(int Floor, bool IsHistory, int Index)>? seen = null)
    {
        if (choices.Count == 0) return false;
        var storedChoices = runData.RewardChoices ??= [];
        seen ??= [];
        if (seen.Count == 0)
            foreach (var existing in storedChoices) seen.Add(Position(existing));

        var added = false;
        foreach (var choice in choices)
        {
            // Nested rewards keep the evidence first recorded at a native history position.
            var key = Position(choice);
            if (seen.Contains(key)) continue;
            if (storedChoices.Count >= 4096)
                throw new InvalidOperationException("Reward telemetry reached its bounded observation limit.");
            storedChoices.Add(choice);
            seen.Add(key);
            added = true;
        }
        return added;

        static (int Floor, bool IsHistory, int Index) Position(SakuraTelemetryRewardChoice choice) =>
            choice.HistoryIndex >= 0 ? (choice.Floor, true, choice.HistoryIndex) : (choice.Floor, false, choice.GainedIndex);
    }

    internal JsonNode? BuildContribution(JsonNode? basePayload) =>
        _runData is { } data ? SakuraTelemetryReport.Build(data, basePayload) : null;

    internal void ObserveTerminal()
    {
        if (_terminalCoverageSent || _runData is null)
            return;

        _terminalCoverageSent = true;
        EmitCoverage(SakuraTelemetryCoverage.StageTerminalAttempted);
    }

    private void EmitCoverage(string stage)
    {
        if (_runData is not { } data)
            return;

        SakuraTelemetry.TryExecute(
            () => SakuraTelemetryCoverage.CaptureIfEnabled(
                RitsuLibFramework.GetTelemetryClient(SakuraTelemetry.ApplicantId),
                data.RunKey, stage, runState.GameMode.ToString(), runState.Players.Count),
            exception => SakuraTelemetry.LogCaptureFailure("coverage " + stage, exception));
    }
}
