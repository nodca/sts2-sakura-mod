using System.Buffers;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using STS2RitsuLib.Telemetry;

namespace SakuraMod.SakuraModCode.Telemetry;

internal interface ITelemetryHttpTransport
{
    Task<TelemetryHttpResult> PostAsync(
        string url,
        IReadOnlyDictionary<string, string> headers,
        ReadOnlyMemory<byte> utf8JsonBody,
        CancellationToken cancellationToken);
}

internal readonly record struct TelemetryHttpResult(int StatusCode, string? Body, string? TransportError)
{
    public bool IsSuccess => TransportError is null && StatusCode is >= 200 and < 300;
}

/// <summary>
/// Sends RitsuLib batches directly with the public write credential. The
/// receiver validates event fields; a rejected singleton 413 is the only
/// local drop. RitsuLib owns the persistent queue and retry backoff.
/// </summary>
internal sealed class SakuraHttpTelemetryAdapter(
    string endpoint,
    string writeCredential,
    ITelemetryHttpTransport transport,
    Action<string> reportDiagnostic) : ITelemetryAdapter
{
    internal const int MaxBatchBytes = 900_000;
    internal const int MaxBatchEvents = 500;
    internal const string BatchSchema = "ritsulib.telemetry.batch.v1";
    internal const string AuthorizationHeaderName = "Authorization";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly string _batchEndpoint = endpoint ?? throw new ArgumentNullException(nameof(endpoint));
    private readonly IReadOnlyDictionary<string, string> _headers = new Dictionary<string, string>(1)
    {
        [AuthorizationHeaderName] = $"Bearer {writeCredential ?? throw new ArgumentNullException(nameof(writeCredential))}"
    }.AsReadOnly();
    private readonly ITelemetryHttpTransport _transport = transport ?? throw new ArgumentNullException(nameof(transport));
    private readonly Action<string> _reportDiagnostic = reportDiagnostic ?? throw new ArgumentNullException(nameof(reportDiagnostic));
    private EmptyBatchSize? _emptyBatchCache;
    private long _batches, _events, _attempts, _succeeded, _failed, _dropped;

    private sealed record EmptyBatchSize(string ApplicantId, int Bytes);

    internal TelemetrySendStats Stats => new(
        Interlocked.Read(ref _batches), Interlocked.Read(ref _events), Interlocked.Read(ref _attempts),
        Interlocked.Read(ref _succeeded), Interlocked.Read(ref _failed),
        Interlocked.Read(ref _dropped));

    internal readonly record struct TelemetrySendStats(
        long Batches, long Events, long Attempts, long Succeeded, long Failed, long Dropped);

    public string AdapterId => "sakura_http";

    public string EndpointDescription => _batchEndpoint;

    public async ValueTask<TelemetrySendResult> SendAsync(
        TelemetryApplicant applicant,
        IReadOnlyList<TelemetryEnvelope> events,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(applicant);
        ArgumentNullException.ThrowIfNull(events);
        ArgumentException.ThrowIfNullOrWhiteSpace(applicant.ApplicantId);
        cancellationToken.ThrowIfCancellationRequested();
        Interlocked.Increment(ref _batches);
        Interlocked.Add(ref _events, events.Count);

        if (events.Count == 0) return TelemetrySendResult.Ok();
        var batch = new List<byte[]>();
        var emptyBytes = GetEmptyBatchSize(applicant.ApplicantId);
        var batchBytes = emptyBytes;
        foreach (var envelope in events)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var json = JsonSerializer.SerializeToUtf8Bytes(envelope, JsonOptions);
            var addedBytes = json.Length + (batch.Count == 0 ? 0 : 1);
            if (batch.Count > 0 && (batchBytes + addedBytes > MaxBatchBytes || batch.Count == MaxBatchEvents))
            {
                var sent = await SendBatchAsync(applicant.ApplicantId, batch, batchBytes, emptyBytes, cancellationToken).ConfigureAwait(false);
                if (!sent.Success)
                    return sent;
                batch.Clear();
                batchBytes = emptyBytes;
                addedBytes = json.Length;
            }

            batch.Add(json);
            batchBytes += addedBytes;
        }

        return batch.Count == 0
            ? TelemetrySendResult.Ok()
            : await SendBatchAsync(applicant.ApplicantId, batch, batchBytes, emptyBytes, cancellationToken).ConfigureAwait(false);
    }

    private async Task<TelemetrySendResult> SendBatchAsync(
        string applicantId, IReadOnlyList<byte[]> events, int batchBytes, int emptyBytes, CancellationToken cancellationToken)
    {
        var body = SerializeBatch(applicantId, events, batchBytes);
        cancellationToken.ThrowIfCancellationRequested();
        Interlocked.Increment(ref _attempts);
        var result = await _transport.PostAsync(_batchEndpoint, _headers, body, cancellationToken).ConfigureAwait(false);
        if (result.IsSuccess)
        {
            Interlocked.Increment(ref _succeeded);
            return TelemetrySendResult.Ok();
        }

        if (result.TransportError is null && result.StatusCode == 413)
        {
            if (events.Count == 1)
            {
                // The receiver cannot accept this event at any batch size; keeping it
                // would block every later event behind it.
                Interlocked.Increment(ref _dropped);
                _reportDiagnostic($"Telemetry event dropped after receiver 413 ({body.Length} bytes).");
                return TelemetrySendResult.Ok();
            }

            // A proxy/receiver may have a lower body limit. Preserve event order
            // and narrow a rejected batch down before isolating any event.
            var halves = events.Chunk((events.Count + 1) / 2);
            foreach (var half in halves)
            {
                var halfBytes = emptyBytes + half.Sum(json => json.Length) + half.Length - 1;
                var sent = await SendBatchAsync(applicantId, half, halfBytes, emptyBytes, cancellationToken).ConfigureAwait(false);
                if (!sent.Success)
                    return sent;
            }
            return TelemetrySendResult.Ok();
        }
        Interlocked.Increment(ref _failed);
        return ToSendResult(result);
    }

    private int GetEmptyBatchSize(string applicantId)
    {
        var cached = Volatile.Read(ref _emptyBatchCache);
        if (cached?.ApplicantId == applicantId) return cached.Bytes;
        var size = SerializeBatch(applicantId, [], 256).Length;
        Volatile.Write(ref _emptyBatchCache, new EmptyBatchSize(applicantId, size));
        return size;
    }

    private static ReadOnlyMemory<byte> SerializeBatch(string applicantId, IReadOnlyList<byte[]> events, int initialCapacity)
    {
        var buffer = new ArrayBufferWriter<byte>(initialCapacity);
        using (var writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartObject();
            writer.WriteString("schema", BatchSchema);
            writer.WriteString("applicant_id", applicantId);
            writer.WriteStartArray("events");
            foreach (var json in events)
                writer.WriteRawValue(json, skipInputValidation: true);
            writer.WriteEndArray();
            writer.WriteEndObject();
        }
        return buffer.WrittenMemory;
    }

    // RitsuLib only sees text; do not parse it for delivery decisions.
    private static TelemetrySendResult ToSendResult(TelemetryHttpResult result) =>
        TelemetrySendResult.Fail(result.TransportError ?? $"telemetry endpoint returned {result.StatusCode}");
}

/// <summary>Shared HttpClient transport used in production.</summary>
internal sealed class HttpClientTelemetryTransport : ITelemetryHttpTransport
{
    internal static readonly HttpClientTelemetryTransport Shared = new();

    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(15) };

    public async Task<TelemetryHttpResult> PostAsync(
        string url,
        IReadOnlyDictionary<string, string> headers,
        ReadOnlyMemory<byte> utf8JsonBody,
        CancellationToken cancellationToken)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, url);
            request.Content = new ReadOnlyMemoryContent(utf8JsonBody);
            request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json") { CharSet = "utf-8" };
            foreach (var (name, value) in headers)
                request.Headers.TryAddWithoutValidation(name, value);
            using var response = await Client.SendAsync(request, HttpCompletionOption.ResponseContentRead, cancellationToken)
                .ConfigureAwait(false);
            return new TelemetryHttpResult((int)response.StatusCode, null, null);
        }
        catch (HttpRequestException exception)
        {
            return new TelemetryHttpResult(0, null, $"network error: {exception.Message}");
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            return new TelemetryHttpResult(0, null, $"timeout: {exception.Message}");
        }
    }
}
