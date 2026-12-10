using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using SakuraMod.SakuraModCode.Telemetry;
using STS2RitsuLib.Telemetry;

public sealed class TelemetryDeliverySuite
{
    private const string Credential = "sakuramod-balance-v2";
    private static readonly TelemetryApplicant Applicant = new()
    {
        ApplicantId = "SakuraMod", OwnerModId = "SakuraMod", DisplayName = "SakuraMod", Adapter = null!
    };

    private static TelemetryEnvelope Envelope(string name, string value = "abc", DateTimeOffset? timestamp = null) => new()
    {
        ApplicantId = "SakuraMod", EventName = name, RequestId = "run_history",
        Category = TelemetryDataCategory.RunHistory,
        TimestampUtc = timestamp ?? DateTimeOffset.UtcNow,
        Payload = new JsonObject { ["value"] = value }
    };

    private static SakuraHttpTelemetryAdapter Adapter(Transport transport, List<string>? diagnostics = null) =>
        new("https://example.test/v1/ritsulib/batch", Credential, transport, message => diagnostics?.Add(message));

    [Fact]
    public async Task BatchesBoundActualEscapedUtf8BytesAndPreserveOrder()
    {
        var transport = new Transport();
        var events = Enumerable.Range(0, 4).Select(i => Envelope($"event{i}", new string('\u754c', 50_000))).ToArray();
        Assert.True((await Adapter(transport).SendAsync(Applicant, events, TestContext.Current.CancellationToken)).Success);
        Assert.Equal(2, transport.Bodies.Count);
        Assert.All(transport.Bodies, body => Assert.InRange(Encoding.UTF8.GetByteCount(body), 1, SakuraHttpTelemetryAdapter.MaxBatchBytes));
        Assert.Equal(events.Select(e => e.EventName), transport.Bodies.SelectMany(EventNames));
    }

    [Fact]
    public async Task SmallEventsAlsoRespectReceiverCountLimit()
    {
        var transport = new Transport();
        Assert.True((await Adapter(transport).SendAsync(Applicant,
            Enumerable.Range(0, 501).Select(i => Envelope($"event{i}")).ToArray(), TestContext.Current.CancellationToken)).Success);
        Assert.Equal([500, 1], transport.Bodies.Select(body => EventNames(body).Length));
    }

    [Fact]
    public async Task ReceiverFieldLimitsAreNotCheckedLocally()
    {
        var transport = new Transport();
        var expired = Envelope("expired", timestamp: DateTimeOffset.UtcNow.AddDays(-91));
        var oversized = Envelope("oversized", new string('x', 600_000));
        var adapter = Adapter(transport);
        Assert.True((await adapter.SendAsync(Applicant, [Envelope("before"), expired, oversized, Envelope("after")], TestContext.Current.CancellationToken)).Success);
        Assert.Equal(["before", "expired", "oversized", "after"], transport.Bodies.SelectMany(EventNames));
        Assert.Equal(0, adapter.Stats.Dropped);
    }

    [Fact]
    public async Task Receiver413SplitsAndDropsOnlyRejectedSingleton()
    {
        var transport = new Transport { Respond = body => EventNames(body).Contains("rejected") ? new(413, null, null) : new(202, null, null) };
        var diagnostics = new List<string>();
        var adapter = Adapter(transport, diagnostics);
        Assert.True((await adapter.SendAsync(Applicant,
            [Envelope("before"), Envelope("rejected"), Envelope("after")], TestContext.Current.CancellationToken)).Success);
        Assert.Equal(["before", "after"], transport.Bodies.Where(body => !EventNames(body).Contains("rejected")).SelectMany(EventNames));
        Assert.Equal(5, transport.Bodies.Count);
        Assert.Equal(1, adapter.Stats.Dropped);
        Assert.Contains(diagnostics, message => message.Contains("413"));
    }

    [Fact]
    public async Task LowerReceiverBodyLimitSplitsWithoutDroppingValidEvents()
    {
        var transport = new Transport { Respond = body => EventNames(body).Length > 1 ? new(413, null, null) : new(202, null, null) };
        var adapter = Adapter(transport);
        Assert.True((await adapter.SendAsync(Applicant, [Envelope("a"), Envelope("b")], TestContext.Current.CancellationToken)).Success);
        Assert.Equal(3, transport.Bodies.Count);
        Assert.Equal(0, adapter.Stats.Dropped);
    }

    [Theory]
    [InlineData(400)]
    [InlineData(401)]
    [InlineData(403)]
    [InlineData(404)]
    public async Task OtherRejectionsRemainFailuresWithoutDropping(int status)
    {
        var transport = new Transport { Respond = _ => new(status, null, null) };
        var adapter = Adapter(transport);
        Assert.False((await adapter.SendAsync(Applicant, [Envelope("a")], TestContext.Current.CancellationToken)).Success);
        Assert.Single(transport.Bodies);
        Assert.Equal(0, adapter.Stats.Dropped);
    }

    [Theory]
    [InlineData(429)]
    [InlineData(500)]
    [InlineData(502)]
    [InlineData(503)]
    [InlineData(504)]
    [InlineData(0)]
    public async Task TransientFailuresAreLeftToRitsuLibQueueRetry(int status)
    {
        var transport = new Transport();
        transport.Results.Enqueue(new(status, null, status == 0 ? "arbitrary network failure" : null));
        var adapter = Adapter(transport);
        var events = new[] { Envelope("a"), Envelope("b") };
        Assert.False((await adapter.SendAsync(Applicant, events, TestContext.Current.CancellationToken)).Success);
        Assert.Single(transport.Bodies);
        Assert.Equal(1, adapter.Stats.Failed);
        Assert.True((await adapter.SendAsync(Applicant, events, TestContext.Current.CancellationToken)).Success);
        Assert.Equal(transport.Bodies[0], transport.Bodies[1]);
        Assert.All(transport.Headers, headers =>
        {
            Assert.Single(headers);
            Assert.Equal($"Bearer {Credential}", headers["Authorization"]);
        });
    }

    [Fact]
    public async Task BatchBodyMatchesServerContract()
    {
        var transport = new Transport();
        var envelope = Envelope("run_history.completed");
        envelope.Properties["anonymous_install_id"] = "anon-install-1";
        var result = await Adapter(transport).SendAsync(Applicant, [envelope], TestContext.Current.CancellationToken);
        Assert.True(result.Success);
        var body = Assert.Single(transport.Bodies);
        var expected = JsonNode.Parse(
            "{\"schema\":\"ritsulib.telemetry.batch.v1\",\"applicant_id\":\"SakuraMod\",\"events\":[" +
            "{\"schema\":\"ritsulib.telemetry.v1\",\"applicantId\":\"SakuraMod\",\"eventName\":\"run_history.completed\"," +
            "\"requestId\":\"run_history\",\"category\":\"RunHistory\",\"timestampUtc\":" + JsonSerializer.Serialize(envelope.TimestampUtc) + "," +
            "\"properties\":{\"anonymous_install_id\":\"anon-install-1\"},\"payload\":{\"value\":\"abc\"}}]}");
        Assert.True(JsonNode.DeepEquals(expected, JsonNode.Parse(body)));
        var headers = Assert.Single(transport.Headers);
        Assert.Single(headers);
        Assert.Equal($"Bearer {Credential}", headers["Authorization"]);
    }

    [Fact]
    public async Task RateLimitingSurfacesStatusCodeAsFailure()
    {
        var transport = new Transport { Respond = _ => new(429, null, null) };
        var result = await Adapter(transport).SendAsync(Applicant, [Envelope("a")], TestContext.Current.CancellationToken);
        Assert.False(result.Success);
        Assert.Equal("telemetry endpoint returned 429", result.ErrorMessage);
        Assert.Single(transport.Bodies);
    }

    [Fact]
    public void RewardEvidenceMergesOnlyNewPositionsAndKeepsFirstObservation()
    {
        var identity = BalanceRunIdentity.Create();
        var observed = new HashSet<(int Floor, bool IsHistory, int Index)>();
        var history = new SakuraTelemetryRewardChoice(1, 1, 0, new("OWN_CARD", 0), true, "voluntary");
        var gained = history with { HistoryIndex = -1, GainedIndex = 0 };
        identity.RewardChoices = [history]; // Simulate a resumed run.

        Assert.False(SakuraTelemetryRun.MergeRewardChoices(identity, [], observed));
        Assert.False(SakuraTelemetryRun.MergeRewardChoices(identity, [history with { SelectionKind = "unknown" }], observed));
        Assert.Equal(history, Assert.Single(identity.RewardChoices));
        Assert.True(SakuraTelemetryRun.MergeRewardChoices(identity, [gained], observed));
        Assert.False(SakuraTelemetryRun.MergeRewardChoices(identity, [gained with { SelectionKind = "forced" }], observed));
        Assert.True(SakuraTelemetryRun.MergeRewardChoices(identity, [history with { Floor = 2 }, gained with { GainedIndex = 1 }], observed));
        Assert.Equal(4, identity.RewardChoices.Count);
    }

    [Fact]
    public void RewardEvidenceCapStillAllowsDuplicateObservation()
    {
        var identity = BalanceRunIdentity.Create();
        var observed = new HashSet<(int Floor, bool IsHistory, int Index)>();
        var choice = new SakuraTelemetryRewardChoice(1, 1, 0, new("OWN_CARD", 0), true, "voluntary");
        var limit = Enumerable.Range(0, 4096).Select(i => choice with { HistoryIndex = i }).ToArray();
        Assert.True(SakuraTelemetryRun.MergeRewardChoices(identity, limit, observed));
        Assert.False(SakuraTelemetryRun.MergeRewardChoices(identity, [choice], observed));
        Assert.Throws<InvalidOperationException>(() => SakuraTelemetryRun.MergeRewardChoices(identity, [choice with { HistoryIndex = 4096 }], observed));
        Assert.Equal(4096, identity.RewardChoices.Count);
        Assert.Equal(4096, observed.Count);
    }

    private static string[] EventNames(string body) =>
        JsonNode.Parse(body)!["events"]!.AsArray().Select(item => item!["eventName"]!.GetValue<string>()).ToArray();

    private sealed class Transport : ITelemetryHttpTransport
    {
        internal Queue<TelemetryHttpResult> Results { get; } = new();
        internal Func<string, TelemetryHttpResult> Respond { get; init; } = _ => new(202, null, null);
        internal List<string> Bodies { get; } = [];
        internal List<IReadOnlyDictionary<string, string>> Headers { get; } = [];
        public Task<TelemetryHttpResult> PostAsync(string url, IReadOnlyDictionary<string, string> headers, ReadOnlyMemory<byte> utf8Body, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Assert.Equal("https://example.test/v1/ritsulib/batch", url);
            var body = Encoding.UTF8.GetString(utf8Body.Span);
            Bodies.Add(body);
            Headers.Add(headers);
            return Task.FromResult(Results.Count > 0 ? Results.Dequeue() : Respond(body));
        }
    }

}
