using System.Linq;
using SakuraMod.SakuraModCode.Telemetry;
using STS2RitsuLib.Telemetry;
using System.Text.Json;
using System.Text.Json.Nodes;

public sealed class TelemetryInstallTokenSuite
{
    private static readonly TelemetryApplicant Applicant = new()
    {
        ApplicantId = "SakuraMod",
        OwnerModId = "SakuraMod",
        DisplayName = "SakuraMod",
        Adapter = null!
    };

    private static TelemetryEnvelope SampleEnvelope() => new()
    {
        ApplicantId = "SakuraMod",
        EventName = "run_history.completed",
        RequestId = "run_history",
        Category = TelemetryDataCategory.RunHistory,
        TimestampUtc = DateTimeOffset.UtcNow,
        Payload = JsonNode.Parse("{\"run_key\":\"abc\"}")!
    };

    [Fact]
    public async Task AdapterRegistersThenSendsInstallTokenHeaders()
    {
        var transport = new FakeTransport();
        transport.Respond["install"] = new TelemetryHttpResult(201, "{\"schema\":\"ritsulib.telemetry.install.v1\",\"install_token\":\"" + ValidToken("7a") + "\"}", null);
        transport.Respond["batch"] = new TelemetryHttpResult(202, null, null);
        var store = new MemoryTokenStore();
        var adapter = new InstallTokenHttpTelemetryAdapter(
            "https://example.test/v1/ritsulib/batch", "legacy-cred", "SakuraMod", store, transport, _ => { });

        var result = await adapter.SendAsync(Applicant, [SampleEnvelope()], TestContext.Current.CancellationToken);

        RegressionTestHarness.Require(result.Success, "Expected the first send to succeed through registration and token send.");
        RegressionTestHarness.Require(transport.Requests.Count == 2,
            $"Expected one registration and one batch send, got {transport.Requests.Count} requests.");
        var registration = transport.Requests[0];
        RegressionTestHarness.Require(
            registration.Url == "https://example.test/v1/ritsulib/install"
            && registration.Headers[InstallTokenHttpTelemetryAdapter.AuthorizationHeaderName] == "Bearer legacy-cred"
            && registration.JsonBody.Contains("\"applicant_id\":\"SakuraMod\""),
            "Expected registration to hit the install endpoint with the public bootstrap credential.");
        var send = transport.Requests[1];
        RegressionTestHarness.Require(
            send.Url == "https://example.test/v1/ritsulib/batch"
            && send.Headers[InstallTokenHttpTelemetryAdapter.AuthorizationHeaderName] == $"Bearer {ValidToken("7a")}",
            "Expected the batch send to authenticate with the issued install token.");
        RegressionTestHarness.Require(send.Headers.Count == 1,
            "Expected the batch send to carry only the Authorization header.");
        RegressionTestHarness.Require(store.Saved == ValidToken("7a"),
            "Expected the issued install token to be persisted for later sends.");
    }

    [Fact]
    public async Task AdapterReusesStoredTokenWithoutRegisteringAgain()
    {
        var transport = new FakeTransport();
        transport.Respond["batch"] = new TelemetryHttpResult(202, null, null);
        var store = new MemoryTokenStore { Saved = ValidToken("11") };
        var adapter = new InstallTokenHttpTelemetryAdapter(
            "https://example.test/v1/ritsulib/batch", "legacy-cred", "SakuraMod", store, transport, _ => { });

        await adapter.SendAsync(Applicant, [SampleEnvelope()], TestContext.Current.CancellationToken);
        await adapter.SendAsync(Applicant, [SampleEnvelope()], TestContext.Current.CancellationToken);

        RegressionTestHarness.Require(transport.Requests.Count == 2,
            $"Expected both sends to reuse the stored token, got {transport.Requests.Count} requests.");
    }

    [Fact]
    public async Task AdapterReregistersAndRetriesWhenTokenRejected()
    {
        var transport = new FakeTransport();
        transport.Respond["install"] = new TelemetryHttpResult(201, "{\"schema\":\"ritsulib.telemetry.install.v1\",\"install_token\":\"" + ValidToken("9c") + "\"}", null);
        transport.Respond["batch"] = new TelemetryHttpResult(202, null, null);
        transport.BatchStatuses.Enqueue(401);
        var store = new MemoryTokenStore { Saved = ValidToken("42") };
        var adapter = new InstallTokenHttpTelemetryAdapter(
            "https://example.test/v1/ritsulib/batch", "legacy-cred", "SakuraMod", store, transport, _ => { });

        var result = await adapter.SendAsync(Applicant, [SampleEnvelope()], TestContext.Current.CancellationToken);

        RegressionTestHarness.Require(result.Success, "Expected the rejected token to be replaced and the batch retried.");
        RegressionTestHarness.Require(transport.Requests.Count == 3,
            $"Expected reject, re-registration, and retry, got {transport.Requests.Count} requests.");
        RegressionTestHarness.Require(
            transport.Requests[2].Headers[InstallTokenHttpTelemetryAdapter.AuthorizationHeaderName] == $"Bearer {ValidToken("9c")}",
            "Expected the retry to authenticate with the freshly issued install token.");
        RegressionTestHarness.Require(store.Cleared && store.Saved == ValidToken("9c"),
            "Expected the rejected token to be cleared and the fresh token persisted.");
    }

    [Fact]
    public async Task AdapterDoesNotSendBatchWhenRegistrationUnavailable()
    {
        var transport = new FakeTransport();
        var adapter = new InstallTokenHttpTelemetryAdapter(
            "https://example.test/v1/ritsulib/batch", "bootstrap-cred", "SakuraMod", new MemoryTokenStore(), transport, _ => { });
        var result = await adapter.SendAsync(Applicant, [SampleEnvelope()], TestContext.Current.CancellationToken);
        RegressionTestHarness.Require(!result.Success, "Registration failure must preserve queued telemetry.");
        RegressionTestHarness.Require(transport.Requests.All(request => !request.Url.EndsWith("/batch")), "Never send a shared-credential batch.");
    }

    [Fact]
    public async Task AdapterSurfacesRateLimitingAsTransientFailure()
    {
        var transport = new FakeTransport();
        transport.Respond["batch"] = new TelemetryHttpResult(429, null, null);
        var store = new MemoryTokenStore { Saved = ValidToken("55") };
        var adapter = new InstallTokenHttpTelemetryAdapter(
            "https://example.test/v1/ritsulib/batch", "legacy-cred", "SakuraMod", store, transport, _ => { });

        var result = await adapter.SendAsync(Applicant, [SampleEnvelope()], TestContext.Current.CancellationToken);

        RegressionTestHarness.Require(
            !result.Success && result.ErrorMessage!.Contains("429", StringComparison.OrdinalIgnoreCase),
            "Expected a rate-limited send to surface a retryable failure carrying the status code.");
        RegressionTestHarness.Require(transport.Requests.Count == 1
            && transport.Requests[0].Headers[InstallTokenHttpTelemetryAdapter.AuthorizationHeaderName] == $"Bearer {ValidToken("55")}",
            $"Expected one token-authenticated attempt without legacy fallback, got {transport.Requests.Count} requests.");
    }

    [Fact]
    public async Task BatchBodyMatchesServerContract()
    {
        var transport = new FakeTransport();
        transport.Respond["batch"] = new TelemetryHttpResult(202, null, null);
        var adapter = new InstallTokenHttpTelemetryAdapter(
            "https://example.test/v1/ritsulib/batch", "legacy-cred", "SakuraMod", new MemoryTokenStore { Saved = ValidToken("ab") }, transport, _ => { });

        var envelope = SampleEnvelope();
        await adapter.SendAsync(Applicant, [envelope], TestContext.Current.CancellationToken);
        var body = transport.Requests.Last().JsonBody;

        RegressionTestHarness.Require(
            JsonNode.DeepEquals(
                JsonNode.Parse(body),
                JsonNode.Parse(
                    "{\"schema\":\"ritsulib.telemetry.batch.v1\",\"applicant_id\":\"SakuraMod\",\"events\":[" +
                    "{\"schema\":\"ritsulib.telemetry.v1\",\"applicantId\":\"SakuraMod\",\"eventName\":\"run_history.completed\"," +
                    "\"requestId\":\"run_history\",\"category\":\"RunHistory\",\"timestampUtc\":" + JsonSerializer.Serialize(envelope.TimestampUtc) + "," +
                    "\"properties\":{},\"payload\":{\"run_key\":\"abc\"}}]}")),
            "Expected the install-token adapter to preserve the exact ritsulib batch JSON contract.");
        JsonDocument.Parse(body).Dispose();
    }

    [Fact]
    public void InstallEndpointDerivesFromBatchEndpoint()
    {
        RegressionTestHarness.Require(
            InstallTokenHttpTelemetryAdapter.BuildInstallEndpoint("https://example.test/v1/ritsulib/batch")
            == "https://example.test/v1/ritsulib/install",
            "Expected the install endpoint to sit beside the batch endpoint.");
        RegressionTestHarness.Require(
            InstallTokenHttpTelemetryAdapter.IsWellFormedInstallToken(ValidToken("ab"))
            && !InstallTokenHttpTelemetryAdapter.IsWellFormedInstallToken("not-a-token"),
            "Expected install token validation to require 64 hex characters.");
    }

    [Fact]
    public async Task RegistrationFailureSurfacesStatus()
    {
        var transport = new FakeTransport();
        transport.Respond["install"] = new TelemetryHttpResult(429, null, null);
        var store = new MemoryTokenStore();
        var adapter = new InstallTokenHttpTelemetryAdapter(
            "https://example.test/v1/ritsulib/batch", "legacy-cred", "SakuraMod", store, transport, _ => { });

        var result = await adapter.SendAsync(Applicant, [SampleEnvelope()], TestContext.Current.CancellationToken);

        RegressionTestHarness.Require(!result.Success, "Expected the registration failure to surface the receiver's rate-limit verdict.");
        RegressionTestHarness.Require(
            result.ErrorMessage == "telemetry endpoint returned 429",
            $"Expected the registration failure to carry its status, got {result.ErrorMessage}.");
    }

    private static string ValidToken(string seed) =>
        new string(seed[0], 32) + new string(seed[1], 32);

    private sealed class FakeTransport : ITelemetryHttpTransport
    {
        public Dictionary<string, TelemetryHttpResult> Respond { get; } = new();

        public Queue<int> BatchStatuses { get; } = new();

        public List<RecordedRequest> Requests { get; } = [];

        public Task<TelemetryHttpResult> PostAsync(
            string url,
            IReadOnlyDictionary<string, string> headers,
            string jsonBody,
            CancellationToken cancellationToken)
        {
            Requests.Add(new RecordedRequest(url, new Dictionary<string, string>(headers), jsonBody));
            if (url.EndsWith("/batch", StringComparison.Ordinal))
            {
                if (BatchStatuses.Count > 0)
                    return Task.FromResult(new TelemetryHttpResult(BatchStatuses.Dequeue(), null, null));
                return Task.FromResult(Respond.TryGetValue("batch", out var batchResult)
                    ? batchResult
                    : new TelemetryHttpResult(404, null, null));
            }
            return Task.FromResult(Respond.TryGetValue("install", out var installResult)
                ? installResult
                : new TelemetryHttpResult(404, null, null));
        }
    }

    private sealed record RecordedRequest(string Url, IReadOnlyDictionary<string, string> Headers, string JsonBody);

    private sealed class MemoryTokenStore : IInstallTokenStore
    {
        public string? Saved { get; set; }

        public bool Cleared { get; private set; }

        public string? Load() => Saved;

        public void Save(string token) => Saved = token;

        public void Clear()
        {
            Cleared = true;
            Saved = null;
        }
    }
}
