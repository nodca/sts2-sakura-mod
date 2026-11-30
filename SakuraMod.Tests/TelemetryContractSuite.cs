using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.Saves;
using STS2RitsuLib;
using STS2RitsuLib.Compat;
using STS2RitsuLib.Telemetry;
using SakuraMod.SakuraModCode.Cards;
using SakuraMod.SakuraModCode.Character;
using SakuraMod.SakuraModCode.Telemetry;
using SakuraMod.SakuraModCode;
using System.Reflection;
using System.Text.Json.Nodes;
using System.Text.Json;
using VanillaStrikeIronclad = MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad;

public sealed class TelemetryContractSuite
{
    [Fact]
    public void MainMenuAbandonReadsAttachedIdentityAndClearsCaptureScopeOnFailure()
    {
        var context = FixtureContext();
        var identity = new BalanceRunIdentity
        {
            RunKey = context.RunKey, Context = context,
            ContextChecksum = SakuraTelemetryContract.ContextChecksum(context)
        };
        var entry = new JsonObject
        {
            ["schema"] = 1, ["kind"] = "run", ["data"] = JsonSerializer.SerializeToNode(identity)
        };
        var assembly = typeof(RitsuLibFramework).Assembly;
        var documentType = assembly.GetType("STS2RitsuLib.RunData.RunSavedDataDocument", true)!;
        var document = Activator.CreateInstance(documentType)!;
        documentType.GetMethod("SetRaw")!.Invoke(document, [MainFile.ModId, SakuraTelemetry.RunSavedDataKey, entry]);
        var run = new SerializableRun();
        assembly.GetType("STS2RitsuLib.RunData.RunSavedDataRuntime", true)!
            .GetMethod("AttachDocument")!.Invoke(null, [run, document]);
        var restored = SakuraTelemetryTerminalCapture.ReadSavedIdentity(run);
        Assert.Equal(identity.ContextChecksum, restored?.ContextChecksum);
        Assert.Null(SakuraTelemetryTerminalCapture.ReadSavedIdentity(new SerializableRun()));
        var capture = new TelemetryCaptureContext(SakuraTelemetry.RunHistoryEventName,
            SakuraTelemetry.RunHistoryRequestId, TelemetryDataCategory.RunHistory, "manual", null);
        Assert.False(SakuraTelemetry.ShouldCaptureBalanceTelemetry(capture));
        Assert.Throws<JsonException>(() => SakuraTelemetryTerminalCapture.WithTerminalContribution(restored!, () =>
        {
            Assert.True(SakuraTelemetry.ShouldCaptureBalanceTelemetry(capture));
            Assert.Equal(identity.RunKey,
                SakuraTelemetryTerminalCapture.BuildTerminalContribution()!["run_key"]!.GetValue<string>());
            throw new JsonException("serialization failed");
        }));
        Assert.False(SakuraTelemetry.ShouldCaptureBalanceTelemetry(capture));
        Assert.Null(SakuraTelemetryTerminalCapture.BuildTerminalContribution());
        entry["data"]!["context_checksum"] = "sha256:changed";
        Assert.Null(SakuraTelemetryTerminalCapture.ReadSavedIdentityEntry(entry));
        entry["schema"] = 2;
        Assert.Null(SakuraTelemetryTerminalCapture.ReadSavedIdentityEntry(entry));
    }

    [Fact]
    public void SerializedRunFilterAcceptsOnlyStandardAndDreadSakuraAndVanillaRuns()
    {
        RegressionTestHarness.Require(
            SakuraTelemetry.SakuraCharacterEntry == "SAKURA_MOD_CHARACTER_CLASSIC_SAKURA"
            && !SakuraTelemetry.IsSakuraCharacterIdEntry(ClassicSakura.CharacterId)
            && !SakuraTelemetry.IsSakuraCharacterIdEntry("SakuraMod"),
            "Expected Sakura telemetry serialized character filter to accept only the registered host entry.");
        RegressionTestHarness.Require(
            !SakuraTelemetry.IsSakuraCharacterIdEntry("IRONCLAD"),
            "Expected the Sakura character filter to exclude vanilla character ids.");
        RegressionTestHarness.Require(
            new[] { "IRONCLAD", "SILENT", "REGENT", "NECROBINDER", "DEFECT", "FOOL" }
                .All(SakuraTelemetry.IsTelemetryCharacterIdEntry)
            && SakuraTelemetry.IsTelemetryCharacterIdEntry(SakuraTelemetry.SakuraCharacterEntry)
            && !SakuraTelemetry.IsTelemetryCharacterIdEntry("OTHER_MOD_CHARACTER")
            && !SakuraTelemetry.IsTelemetryCharacterIdEntry("ironclad")
            && !SakuraTelemetry.IsTelemetryCharacterIdEntry(null),
            "Expected telemetry to admit Sakura and the listed vanilla characters only (ADR 0058).");
        RegressionTestHarness.Require(
            SakuraTelemetry.IsTelemetrySerializableRun(new SerializableRun
            {
                GameMode = GameMode.Standard,
                Players =
                [
                    new SerializablePlayer
                    {
                        CharacterId = new ModelId("CHARACTER", SakuraTelemetry.SakuraCharacterEntry)
                    }
                ]
            }),
            "Expected Sakura telemetry run-history filter to accept serialized Kinomoto Sakura runs.");
        RegressionTestHarness.Require(
            !SakuraTelemetry.IsTelemetrySerializableRun(new SerializableRun
            {
                GameMode = GameMode.Standard,
                Players =
                [
                    new SerializablePlayer
                    {
                        CharacterId = new ModelId("CHARACTER", "SakuraMod")
                    }
                ]
            }),
            "Expected Sakura telemetry run-history filter to reject the retired Clear Sakura id.");
        RegressionTestHarness.Require(
            !SakuraTelemetry.IsTelemetrySerializableRun(new SerializableRun
            {
                GameMode = GameMode.Standard,
                Players =
                [
                    new SerializablePlayer
                    {
                        CharacterId = new ModelId("CHARACTER", "OTHER_MOD_CHARACTER")
                    }
                ]
            })
            && SakuraTelemetry.IsTelemetrySerializableRun(new SerializableRun
            {
                GameMode = GameMode.Standard,
                Players =
                [
                    new SerializablePlayer
                    {
                        CharacterId = new ModelId("CHARACTER", "FOOL")
                    }
                ]
            }),
            "Expected the run-history filter to accept vanilla runs and reject other Mod characters.");
        RegressionTestHarness.Require(
            !SakuraTelemetry.IsTelemetrySerializableRun(new SerializableRun
            {
                GameMode = GameMode.Daily,
                Players =
                [
                    new SerializablePlayer
                    {
                        CharacterId = new ModelId("CHARACTER", SakuraTelemetry.SakuraCharacterEntry)
                    }
                ]
            })
            && !SakuraTelemetry.IsTelemetrySerializableRun(new SerializableRun
            {
                GameMode = GameMode.Standard,
                IsCustomGame = true,
                Players =
                [
                    new SerializablePlayer
                    {
                        CharacterId = new ModelId("CHARACTER", SakuraTelemetry.SakuraCharacterEntry)
                    }
                ]
            }),
            "Expected Sakura telemetry to reject Daily and Custom Sakura runs.");
        RegressionTestHarness.Require(
            SakuraTelemetry.IsTelemetryGameMode(GameMode.Standard)
            && !SakuraTelemetry.IsTelemetryGameMode(GameMode.Daily)
            && !SakuraTelemetry.IsTelemetryGameMode(GameMode.None),
            "Expected only Standard and Dread game modes to be eligible for telemetry.");
        // GameMode.Dread exists only from STS2 0.113; public builds keep the ordinal for Custom.
        if (Enum.TryParse<GameMode>(SakuraTelemetry.DreadGameModeName, out var dread))
            RegressionTestHarness.Require(
                SakuraTelemetry.IsTelemetryGameMode(dread)
                && SakuraTelemetry.IsTelemetrySerializableRun(new SerializableRun
                {
                    GameMode = dread,
                    Players =
                    [
                        new SerializablePlayer
                        {
                            CharacterId = new ModelId("CHARACTER", SakuraTelemetry.SakuraCharacterEntry)
                        }
                    ]
                }, null),
                "Expected Sakura telemetry to accept Dread Sakura runs.");
    }

    [Fact]
    public void ApplicantConsentAndPublicAdapterContractRemainStable()
    {
        var telemetryApplicant = SakuraTelemetry.CreateApplicant(new DisabledTelemetryAdapter("test"));
        var runHistoryRequest = telemetryApplicant.Requests.Single(request => request.RequestId == SakuraTelemetry.RunHistoryRequestId);
        var sakuraRun = new SerializableRun
        {
            GameMode = GameMode.Standard,
            Players =
            [
                new SerializablePlayer
                {
                    CharacterId = new ModelId("CHARACTER", SakuraTelemetry.SakuraCharacterEntry)
                }
            ]
        };
        var vanillaRun = new SerializableRun
        {
            GameMode = GameMode.Standard,
            Players =
            [
                new SerializablePlayer
                {
                    CharacterId = new ModelId("CHARACTER", "IRONCLAD")
                }
            ]
        };
        var otherModRun = new SerializableRun
        {
            GameMode = GameMode.Standard,
            Players =
            [
                new SerializablePlayer
                {
                    CharacterId = new ModelId("CHARACTER", "OTHER_MOD_CHARACTER")
                }
            ]
        };
        RegressionTestHarness.Require(
            typeof(SakuraTelemetryRunHook).GetConstructor(Type.EmptyTypes) is not null
            && Activator.CreateInstance(typeof(SakuraTelemetryRunHook)) is SakuraTelemetryRunHook
            && typeof(SakuraTelemetryRunHook).GetConstructor(
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                binder: null,
                [typeof(RunState)],
                modifiers: null) is null,
            "Expected the telemetry run hook to expose only ModelDb-compatible construction.");
        RegressionTestHarness.Require(telemetryApplicant.ApplicantId == MainFile.ModId, "Expected Sakura telemetry applicant id to match the mod id.");
        RegressionTestHarness.Require(telemetryApplicant.OwnerModId == MainFile.ModId, "Expected Sakura telemetry owner mod id to match the mod id.");
        RegressionTestHarness.Require(telemetryApplicant.Requests.Count == 1, "Expected the correlated balance dataset to require one atomic authorization.");
        RegressionTestHarness.Require(
            runHistoryRequest.Category == TelemetryDataCategory.RunHistory,
            "Expected the single authorization to target run-history data.");
        RegressionTestHarness.Require(
            runHistoryRequest.CaptureFilter is not null,
            "Expected the single authorization to include a capture filter.");
        RegressionTestHarness.Require(
            runHistoryRequest.ContributionSubscriptions.Contains(SakuraTelemetry.BalanceRunContributionId),
            "Expected the single authorization to include the private balance contribution.");
        RegressionTestHarness.Require(
            runHistoryRequest.DescriptionText is not null,
            "Expected the single authorization to include localized disclosure text.");
        RegressionTestHarness.Require(
            runHistoryRequest.Description.Contains("Standard- and Dread-mode run history for Kinomoto Sakura and the vanilla characters", StringComparison.Ordinal),
            "Expected the single authorization disclosure to name Kinomoto Sakura and the vanilla characters.");
        RegressionTestHarness.Require(
            runHistoryRequest.CaptureFilter!(new TelemetryCaptureContext(
                SakuraTelemetry.RunHistoryEventName,
                SakuraTelemetry.RunHistoryRequestId,
                TelemetryDataCategory.RunHistory,
                "run_history",
                new RunEndedEvent(sakuraRun, IsVictory: true, IsAbandoned: false, DateTimeOffset.UnixEpoch))),
            "Expected the capture filter to accept Standard Sakura run-history events.");
        RegressionTestHarness.Require(
            !runHistoryRequest.CaptureFilter!(new TelemetryCaptureContext(
                SakuraTelemetry.RunHistoryEventName,
                SakuraTelemetry.RunHistoryRequestId,
                TelemetryDataCategory.RunHistory,
                "run_history",
                new RunEndedEvent(otherModRun, IsVictory: true, IsAbandoned: false, DateTimeOffset.UnixEpoch))),
            "Expected the capture filter to reject other Mod characters' run-history events.");
        RegressionTestHarness.Require(
            runHistoryRequest.CaptureFilter!(new TelemetryCaptureContext(
                SakuraTelemetry.RunHistoryEventName,
                SakuraTelemetry.RunHistoryRequestId,
                TelemetryDataCategory.RunHistory,
                "run_history",
                new RunEndedEvent(vanillaRun, IsVictory: true, IsAbandoned: false, DateTimeOffset.UnixEpoch))),
            "Expected the capture filter to accept vanilla run-history events.");
        RegressionTestHarness.Require(
            runHistoryRequest.CaptureFilter!(new TelemetryCaptureContext(
                SakuraTelemetryCoverage.SessionStartedEventName,
                SakuraTelemetry.RunHistoryRequestId,
                TelemetryDataCategory.RunHistory,
                "applicant")),
            "Expected the capture filter to accept the authorized session started coverage event.");
        RegressionTestHarness.Require(
            runHistoryRequest.CaptureFilter!(new TelemetryCaptureContext(
                SakuraTelemetryCoverage.CoverageEventName,
                SakuraTelemetry.RunHistoryRequestId,
                TelemetryDataCategory.RunHistory,
                "applicant")),
            "Expected the capture filter to accept the authorized run coverage event.");
        RegressionTestHarness.Require(
            !runHistoryRequest.CaptureFilter!(new TelemetryCaptureContext(
                "unrelated",
                SakuraTelemetry.RunHistoryRequestId,
                TelemetryDataCategory.RunHistory,
                "applicant")),
            "Expected the capture filter to reject unrelated events.");
        using (var englishSettings = JsonDocument.Parse(File.ReadAllText(RegressionTestHarness.FindRepoFile(
                   "SakuraMod/localization/eng/settings_ui.json"))))
        using (var chineseSettings = JsonDocument.Parse(File.ReadAllText(RegressionTestHarness.FindRepoFile(
                   "SakuraMod/localization/zhs/settings_ui.json"))))
        {
            const string consentKey = "SAKURAMOD-TELEMETRY_CONSENT.description";
            RegressionTestHarness.Require(
                englishSettings.RootElement.TryGetProperty(consentKey, out var englishConsent),
                "Expected an English telemetry authorization disclosure to exist.");
            RegressionTestHarness.Require(
                chineseSettings.RootElement.TryGetProperty(consentKey, out var chineseConsent),
                "Expected a Simplified Chinese telemetry authorization disclosure to exist.");
            RegressionTestHarness.Require(
                !string.IsNullOrWhiteSpace(englishConsent.GetString()),
                "Expected the English telemetry authorization disclosure to be non-empty.");
            RegressionTestHarness.Require(
                !string.IsNullOrWhiteSpace(chineseConsent.GetString()),
                "Expected the Simplified Chinese telemetry authorization disclosure to be non-empty.");
            RegressionTestHarness.Require(
                englishConsent.GetString() != chineseConsent.GetString(),
                "Expected the English and Simplified Chinese telemetry disclosures to differ.");
        }
        RegressionTestHarness.Require(
            SakuraTelemetry.CreateAdapter() is InstallTokenHttpTelemetryAdapter
            && SakuraTelemetry.PublicWriteCredential == "sakuramod-balance-v2",
            "Expected the bundled public write credential to enable telemetry without player configuration.");
    }

    [Fact]
    public void ClientJsonAndChecksumMatchServerContractFixtures()
    {
        var fixtureContext = FixtureContext();
        var fixtureChecksum = SakuraTelemetryContract.ContextChecksum(fixtureContext);
        RegressionTestHarness.Require(
            fixtureChecksum == "sha256:3584344b761506a123720124c2cb4cc45b7c6374c49508c054caa2075a36f839",
            $"Expected the client context checksum to match the server's canonical v2 fixture; got {fixtureChecksum}.");
        RegressionTestHarness.Require(
            JsonNode.DeepEquals(
                JsonSerializer.SerializeToNode(fixtureContext),
                JsonNode.Parse(File.ReadAllText(RegressionTestHarness.FindRepoFile(
                    "tools/telemetry-ingestion/internal/contracts/testdata/balance_run_context_v2.json")))),
            "Expected the client run-context JSON to match the server fixture field-for-field.");
        var legacy = JsonNode.Parse(File.ReadAllText(RegressionTestHarness.FindRepoFile(
            "tools/telemetry-ingestion/internal/contracts/testdata/balance_run_v2.json")))!;
        var identity = new BalanceRunIdentity
        {
            RunKey = fixtureContext.RunKey, Context = fixtureContext, ContextChecksum = fixtureChecksum,
            Usage = legacy["usage"]!.Deserialize<SakuraTelemetryUsageRow[]>()!
        };
        var reportFixture = JsonNode.Parse(File.ReadAllText(RegressionTestHarness.FindRepoFile(
            "tools/telemetry-ingestion/internal/contracts/testdata/balance_run_v4.json")))!;
        identity.RewardChoices = reportFixture["reward_choices"]!.Deserialize<List<SakuraTelemetryRewardChoice>>()!;
        Assert.True(JsonNode.DeepEquals(SakuraTelemetryReport.Build(identity, null, _ => null),
            JsonNode.Parse(File.ReadAllText(RegressionTestHarness.FindRepoFile(
                "tools/telemetry-ingestion/internal/contracts/testdata/balance_run_v4.json")))));
        RegressionTestHarness.Require(
            JsonNode.DeepEquals(
                SakuraTelemetryCoverage.BuildSessionStartedPayload("0.9.0"),
                JsonNode.Parse(File.ReadAllText(RegressionTestHarness.FindRepoFile(
                    "tools/telemetry-ingestion/internal/contracts/testdata/session_started_v2.json")))),
            "Expected the client session-started JSON to match the server fixture field-for-field.");
        var startedCoverage = new SakuraTelemetryCoverageAccumulator();
        RegressionTestHarness.Require(
            JsonNode.DeepEquals(
                SakuraTelemetryCoverage.BuildCoveragePayload(
                    fixtureContext.RunKey,
                    SakuraTelemetryCoverage.StageStarted,
                    gameMode: "Standard",
                    playerCount: 1,
                    sakuraPlayerCount: 1,
                    startedCoverage),
                JsonNode.Parse(File.ReadAllText(RegressionTestHarness.FindRepoFile(
                    "tools/telemetry-ingestion/internal/contracts/testdata/balance_run_coverage_started_v2.json")))),
            "Expected the client run-coverage JSON to match the started fixture field-for-field.");
    }

    [Fact]
    public void GameplayEnvironmentAndCardOwnershipAreMinimizedAndDeterministic()
    {
        var gameplayMods = SakuraTelemetryContract.GameplayMods(
        [
            new RitsuModInfo("Disabled", "Secret name", "author", "9", RitsuModLoadState.Disabled, RitsuModSource.SteamWorkshop, true, "/private/path.dll", "9", [], 123),
            new RitsuModInfo("Cosmetic", "Secret name", "author", "2", RitsuModLoadState.Loaded, RitsuModSource.ModsDirectory, false, "/private/path.dll", "2", []),
            new RitsuModInfo("SakuraMod", "Secret name", "author", "0.9.0", RitsuModLoadState.Loaded, RitsuModSource.ModsDirectory, true, "/private/path.dll", "2", []),
            new RitsuModInfo("STS2-RitsuLib", "Secret name", "author", "0.4.54", RitsuModLoadState.Loaded, RitsuModSource.ModsDirectory, true, "/private/path.dll", "2", [])
        ]);
        RegressionTestHarness.Require(
            gameplayMods.SequenceEqual(
            [
                new SakuraTelemetryGameplayMod("STS2-RitsuLib", "0.4.54"),
                new SakuraTelemetryGameplayMod("SakuraMod", "0.9.0")
            ]),
            "Expected gameplay environment telemetry to retain only sorted loaded gameplay Mod ids and versions.");

        RegressionTestHarness.Require(
            SakuraTelemetryCardClassifier.TryClassifyOwner(typeof(ClowSword), out var clowCategory, out var clowOwner),
            "Expected telemetry classification to classify Clow cards.");
        RegressionTestHarness.Require(
            clowCategory == "clow",
            "Expected Clow Sword to classify as clow.");
        RegressionTestHarness.Require(
            clowOwner == MainFile.ModId,
            "Expected Clow Sword ownership to resolve to the mod id.");
        RegressionTestHarness.Require(
            SakuraTelemetryCardClassifier.TryClassifyOwner(typeof(SpellSeal), out var spellCategory, out _),
            "Expected telemetry classification to classify Spell cards.");
        RegressionTestHarness.Require(
            spellCategory == "spell",
            "Expected Spell Seal to classify as spell.");
        RegressionTestHarness.Require(
            SakuraTelemetryCardClassifier.TryClassifyOwner(typeof(VanillaStrikeIronclad), out var vanillaCategory, out var vanillaOwner),
            "Expected telemetry classification to classify vanilla cards.");
        RegressionTestHarness.Require(
            vanillaCategory == "vanilla",
            "Expected Strike Ironclad to classify as vanilla.");
        RegressionTestHarness.Require(
            vanillaOwner == "vanilla",
            "Expected Strike Ironclad ownership to resolve to vanilla.");
        RegressionTestHarness.Require(
            !SakuraTelemetryCardClassifier.TryClassifyOwner(typeof(SakuraTelemetryRunHook), out _, out _),
            "Expected telemetry classification to exclude unknown ownership.");
    }

    [Fact]
    public void UsagePersistenceAndFailureContainmentRemainStable()
    {
        var fixtureContext = FixtureContext();
        var usageCard = new SakuraTelemetryCardInfo("Windy", 0, "Common", "Skill", "1", "clow", MainFile.ModId);
        var deckInstance = new object();
        var generatedInstance = new object();
        var usage = new SakuraTelemetryUsageAccumulator();
        usage.BeginCombat([(deckInstance, usageCard)]);
        usage.RecordDraw(deckInstance, usageCard);
        usage.RecordGenerated(generatedInstance, usageCard);
        usage.RecordDraw(generatedInstance, usageCard);
        var usageRows = usage.Snapshot();
        var deckUsage = usageRows.Single(row => row.Provenance == "deck_owned");
        var generatedUsage = usageRows.Single(row => row.Provenance == "generated");
        RegressionTestHarness.Require(
            deckUsage.DrawCount == 1,
            "Expected deck-owned usage telemetry to count one draw.");
        RegressionTestHarness.Require(
            deckUsage.CombatsSeen == 1,
            "Expected deck-owned usage telemetry to count one combat.");
        RegressionTestHarness.Require(
            generatedUsage.GeneratedCount == 1,
            "Expected generated usage telemetry to count one generation.");
        RegressionTestHarness.Require(
            generatedUsage.DrawCount == 1,
            "Expected generated usage telemetry to count one draw.");
        RegressionTestHarness.Require(
            generatedUsage.CombatsSeen == 1,
            "Expected generated usage telemetry to count one combat.");
        var serializedUsage = JsonSerializer.Serialize(usageRows);
        RegressionTestHarness.Require(
            !serializedUsage.Contains("play", StringComparison.OrdinalIgnoreCase)
            && !serializedUsage.Contains("execution", StringComparison.OrdinalIgnoreCase),
            "Expected v2 usage telemetry to omit all card-play fields.");

        var persistedRunData = BalanceRunIdentity.Create();
        persistedRunData.Context = fixtureContext with { RunKey = persistedRunData.RunKey };
        persistedRunData.ContextChecksum = SakuraTelemetryContract.ContextChecksum(persistedRunData.Context);
        persistedRunData.Usage = usageRows;
        var restoredRunData = JsonSerializer.Deserialize<BalanceRunIdentity>(JsonSerializer.Serialize(persistedRunData));
        RegressionTestHarness.Require(
            restoredRunData is not null,
            "Expected the run data to deserialize after the save-data JSON round trip.");
        RegressionTestHarness.Require(
            restoredRunData!.IsValid(),
            "Expected the restored run data to remain valid.");
        RegressionTestHarness.Require(
            restoredRunData!.RunKey == persistedRunData.RunKey,
            "Expected the stable run key to survive the round trip.");
        RegressionTestHarness.Require(
            restoredRunData!.ContextChecksum == persistedRunData.ContextChecksum,
            "Expected the context checksum to survive the round trip.");
        RegressionTestHarness.Require(
            restoredRunData!.Usage.Count == 2,
            "Expected the aggregate usage to survive the round trip.");
        Exception? capturedTelemetryFailure = null;
        RegressionTestHarness.Require(
            !SakuraTelemetry.TryExecute(
                static () => throw new InvalidOperationException("expected test failure"),
                exception => capturedTelemetryFailure = exception)
            && capturedTelemetryFailure is InvalidOperationException,
            "Expected telemetry failures to be contained and reported without escaping into gameplay.");
    }

    [Fact]
    public void CoverageEmissionIsConsentGatedAndContainsLifecycleCounters()
    {
        var disabled = new RecordingTelemetryClient { Enabled = false };
        RegressionTestHarness.Require(
            SakuraTelemetryCoverage.CaptureIfEnabled(
                disabled,
                SakuraTelemetryCoverage.SessionStartedEventName,
                SakuraTelemetryCoverage.BuildSessionStartedPayload("0.9.0"))
            == false
            && disabled.Captured.Count == 0,
            "Expected coverage capture to emit nothing when run_history is not enabled.");

        var enabled = new RecordingTelemetryClient { Enabled = true };
        var accumulator = new SakuraTelemetryCoverageAccumulator();
        accumulator.RecordFailure(CoverageFailureKind.Unknown);
        RegressionTestHarness.Require(
            SakuraTelemetryCoverage.CaptureIfEnabled(
                enabled,
                SakuraTelemetryCoverage.CoverageEventName,
                SakuraTelemetryCoverage.BuildCoveragePayload(
                    "018f6b8d-78ef-7a63-8f4a-4d663f3f0e61",
                    SakuraTelemetryCoverage.StageTerminalAttempted,
                    gameMode: "Standard",
                    playerCount: 1,
                    sakuraPlayerCount: 1,
                    accumulator))
            &&
            enabled.Captured.Count == 1
            && enabled.Captured[0].EventName == SakuraTelemetryCoverage.CoverageEventName,
            "Expected enabled coverage capture to send one run coverage event.");

        var payload = enabled.Captured[0].Payload!.AsObject();
        RegressionTestHarness.Require(
            payload["stage"]!.GetValue<string>() == SakuraTelemetryCoverage.StageTerminalAttempted
            && payload["expected"]!["completed"]!.GetValue<int>() == 1
            && payload["expected"]!["reward_offers"] is null
            && payload["last_offer_sequence"] is null
            && payload["captured"]!["completed"]!.GetValue<int>() == 0
            && payload["capture_failure_counts"]!["unknown"]!.GetValue<int>() == 1,
            "Expected coverage lifecycle counters to record expected, captured, and bounded failure counts.");
        RegressionTestHarness.Require(
            !payload.ToJsonString().Contains("card_id", StringComparison.Ordinal)
            && !payload.ToJsonString().Contains("exception", StringComparison.Ordinal),
            "Expected coverage payloads to omit card identity and unrestricted exception text.");
        RegressionTestHarness.Require(
            SakuraTelemetryCoverage.ClassifyFailure(new JsonException("bad json")) == CoverageFailureKind.Serialization
            && SakuraTelemetryCoverage.ClassifyFailure(new InvalidOperationException("other")) == CoverageFailureKind.Unknown,
            "Expected coverage failures to stay in bounded reason codes.");
        Exception? contained = null;
        RegressionTestHarness.Require(
            !SakuraTelemetry.TryExecute(
                static () => throw new InvalidOperationException("coverage boom"),
                exception => contained = exception)
            && contained is InvalidOperationException,
            "Expected coverage capture failures to stay contained.");
    }

    private sealed class RecordingTelemetryClient : ITelemetryClient
    {
        public bool Enabled { get; set; }
        public List<(string EventName, JsonNode? Payload)> Captured { get; } = [];
        public string ApplicantId => MainFile.ModId;
        public bool IsEnabled(string requestId) => Enabled && requestId == SakuraTelemetry.RunHistoryRequestId;
        public void Capture(string eventName, string requestId, IReadOnlyDictionary<string, object?>? properties = null)
        {
        }
        public void CapturePayload(
            string eventName,
            string requestId,
            JsonNode payload,
            IReadOnlyDictionary<string, object?>? properties = null)
        {
            Captured.Add((eventName, payload));
        }
        public void CaptureException(Exception exception, IReadOnlyDictionary<string, object?>? properties = null)
        {
        }
    }

    [Fact]
    public void UnicodeChecksumMatchesSharedReceiverFixture()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(RegressionTestHarness.FindRepoFile(
            "tools/telemetry-ingestion/internal/contracts/testdata/context_checksum_unicode_v2.json")));
        var context = JsonSerializer.Deserialize<SakuraTelemetryRunContext>(document.RootElement.GetProperty("context").GetRawText())!;
        var expected = document.RootElement.GetProperty("checksum").GetString();
        Assert.Equal(expected, SakuraTelemetryContract.ContextChecksum(context));
        Assert.Equal(expected, SakuraTelemetryContract.ContextChecksum(context with { GameplayMods = context.GameplayMods.Reverse().ToArray() }));
    }

    private static SakuraTelemetryRunContext FixtureContext() => new(
        BalanceContractVersion: SakuraTelemetryContract.Version,
        RunKey: "018f6b8d-78ef-7a63-8f4a-4d663f3f0e61",
        SakuraModVersion: "0.9.0",
        Ascension: 90,
        PlayerCount: 1,
        GameMode: "Standard",
        GameplayMods:
        [
            new SakuraTelemetryGameplayMod("SakuraMod", "0.9.0"),
            new SakuraTelemetryGameplayMod("STS2-RitsuLib", "0.4.54")
        ]);

}
