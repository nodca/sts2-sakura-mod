using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using SakuraMod.SakuraModCode.Telemetry;
using STS2RitsuLib.Telemetry;

public sealed class TelemetryDeliverySuite
{
    private const string Token = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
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

    private static InstallTokenHttpTelemetryAdapter Adapter(Transport transport, List<string>? diagnostics = null) =>
        new("https://example.test/batch", "legacy", "SakuraMod", new Tokens(), transport, message => diagnostics?.Add(message));

    [Fact]
    public async Task BatchesBoundActualEscapedUtf8BytesAndPreserveOrder()
    {
        var transport = new Transport();
        var events = Enumerable.Range(0, 4).Select(i => Envelope($"event{i}", new string('\u754c', 50_000))).ToArray();
        Assert.True((await Adapter(transport).SendAsync(Applicant, events, TestContext.Current.CancellationToken)).Success);
        Assert.Equal(2, transport.Bodies.Count);
        Assert.All(transport.Bodies, body => Assert.InRange(Encoding.UTF8.GetByteCount(body), 1, InstallTokenHttpTelemetryAdapter.MaxBatchBytes));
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
        Assert.All(transport.Headers, headers => Assert.Equal([$"Authorization"], headers.Keys));
    }

    private static string[] EventNames(string body) =>
        JsonNode.Parse(body)!["events"]!.AsArray().Select(item => item!["eventName"]!.GetValue<string>()).ToArray();

    private sealed class Transport : ITelemetryHttpTransport
    {
        internal Queue<TelemetryHttpResult> Results { get; } = new();
        internal Func<string, TelemetryHttpResult> Respond { get; init; } = _ => new(202, null, null);
        internal List<string> Bodies { get; } = [];
        internal List<IReadOnlyDictionary<string, string>> Headers { get; } = [];
        public Task<TelemetryHttpResult> PostAsync(string url, IReadOnlyDictionary<string, string> headers, string body, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Assert.EndsWith("/batch", url);
            Bodies.Add(body);
            Headers.Add(headers);
            return Task.FromResult(Results.Count > 0 ? Results.Dequeue() : Respond(body));
        }
    }

    private sealed class Tokens : IInstallTokenStore
    {
        public string? Load() => Token;
        public void Save(string token) { }
        public void Clear() { }
    }
}
