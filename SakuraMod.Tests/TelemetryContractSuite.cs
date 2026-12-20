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
            runHistoryRequest.Description.Contains("starting deck, card choices, relics, ascension", StringComparison.Ordinal)
            && runHistoryRequest.Description.Contains("Contains no personal information", StringComparison.Ordinal),
            "Expected the single authorization disclosure to list the collected run data and exclude personal information.");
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
            !runHistoryRequest.CaptureFilter!(new TelemetryCaptureContext(
                "sakuramod.session.started",
                SakuraTelemetry.RunHistoryRequestId,
                TelemetryDataCategory.RunHistory,
                "applicant")),
            "Expected the capture filter to reject the retired session marker.");
        RegressionTestHarness.Require(
            runHistoryRequest.CaptureFilter!(new TelemetryCaptureContext(
                SakuraTelemetryCoverage.EventName,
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
            SakuraTelemetry.CreateAdapter() is SakuraHttpTelemetryAdapter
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
        var legacy = LoadContractFixture("balance_run_v4.json");
        var generated = legacy["usage"]![0]!.DeepClone();
        generated["id"] = "COMBAT_ONLY";
        generated["provenance"] = "generated";
        legacy["usage"]!.AsArray().Add(generated);
        var identity = legacy.Deserialize<BalanceRunIdentity>()!;
        Assert.True(identity.IsValid());
        Assert.Equal(fixtureChecksum, identity.ContextChecksum);
        var saved = JsonSerializer.SerializeToNode(identity)!;
        Assert.Null(saved["usage"]);
        Assert.Equal("Windy", Assert.Single(saved["deck_evidence"]!.AsArray())!["id"]!.GetValue<string>());
        var report = SakuraTelemetryReport.Build(identity, null, _ => null);
        Assert.True(JsonNode.DeepEquals(report, LoadContractFixture("balance_run_v4_minimal.json")));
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
            !SakuraTelemetryCardClassifier.TryClassifyOwner(typeof(SakuraTelemetryRun), out _, out _),
            "Expected telemetry classification to exclude unknown ownership.");
    }

    [Fact]
    public void TelemetryFailuresAreContained()
    {
        Exception? capturedTelemetryFailure = null;
        RegressionTestHarness.Require(
            !SakuraTelemetry.TryExecute(
                static () => throw new InvalidOperationException("expected test failure"),
                exception => capturedTelemetryFailure = exception)
            && capturedTelemetryFailure is InvalidOperationException,
            "Expected telemetry failures to be contained and reported without escaping into gameplay.");
    }

    [Theory]
    [InlineData("started", 1)]
    [InlineData("terminal_attempted", 3)]
    public void CoverageEmissionMatchesLifecycleContractAndConsent(string stage, int partySize)
    {
        var client = new RecordingTelemetryClient();
        var identity = new BalanceRunIdentity { RunKey = FixtureContext().RunKey };
        Assert.False(SakuraTelemetryCoverage.CaptureIfEnabled(client, identity,
            stage, "Standard", partySize));
        Assert.Empty(client.Captured);

        client.Enabled = true;
        Assert.True(SakuraTelemetryCoverage.CaptureIfEnabled(client, identity,
            stage, "Standard", partySize));
        var captured = Assert.Single(client.Captured);
        Assert.Equal(SakuraTelemetryCoverage.EventName, captured.EventName);
        Assert.Equal(SakuraTelemetry.RunHistoryRequestId, captured.RequestId);
        Assert.True(JsonNode.DeepEquals(captured.Payload, LoadContractFixture($"balance_run_coverage_{stage}_v3.json")));
        Assert.NotNull(captured.Properties);
        Assert.Equal("player", captured.Properties["report_scope"]);
        Assert.Equal(partySize, captured.Properties["party_player_count"]);
    }

    [Fact]
    public void StartedIsCapturedOnceAcrossReloadsWithoutSuppressingTerminalAttempts()
    {
        var client = new RecordingTelemetryClient { Enabled = true };
        var legacy = new JsonObject { ["run_key"] = FixtureContext().RunKey }.Deserialize<BalanceRunIdentity>()!;
        Assert.True(SakuraTelemetryCoverage.CaptureIfEnabled(client, legacy, "started", "Standard", 1));
        Assert.True(SakuraTelemetryCoverage.CaptureIfEnabled(client, legacy, "terminal_attempted", "Standard", 1));

        var restored = JsonSerializer.Deserialize<BalanceRunIdentity>(JsonSerializer.Serialize(legacy))!;
        Assert.False(SakuraTelemetryCoverage.CaptureIfEnabled(client, restored, "started", "Standard", 1));
        Assert.True(SakuraTelemetryCoverage.CaptureIfEnabled(client, restored, "terminal_attempted", "Standard", 1));
        Assert.True(SakuraTelemetryCoverage.CaptureIfEnabled(client, BalanceRunIdentity.Create(), "started", "Standard", 1));
        Assert.Equal(4, client.Captured.Count);
    }

    private static JsonNode LoadContractFixture(string name) =>
        JsonNode.Parse(File.ReadAllText(RegressionTestHarness.FindRepoFile(
            $"tools/telemetry-ingestion/internal/contracts/testdata/{name}")))!;

    private sealed class RecordingTelemetryClient : ITelemetryClient
    {
        public bool Enabled { get; set; }
        public List<(string EventName, string RequestId, JsonNode Payload, IReadOnlyDictionary<string, object?>? Properties)> Captured { get; } = [];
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
            Captured.Add((eventName, requestId, payload, properties));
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

    [Fact]
    public void RunIdentityCreatesRfc9562Version7AndAcceptsLegacyVersion4()
    {
        var identity = BalanceRunIdentity.Create();
        Assert.True(identity.IsValid());
        Assert.Equal(36, identity.RunKey.Length);
        Assert.True(Guid.TryParseExact(identity.RunKey, "D", out var parsed));
        Assert.Equal(7, parsed.Version);
        Assert.Equal(0b10, parsed.ToByteArray(bigEndian: true)[8] >> 6);

        var legacy = new BalanceRunIdentity { RunKey = Guid.NewGuid().ToString("D") };
        Assert.True(legacy.IsValid());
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
