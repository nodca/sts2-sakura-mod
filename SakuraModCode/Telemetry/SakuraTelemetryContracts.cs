using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using MegaCrit.Sts2.Core.Models;
using SakuraMod.SakuraModCode.Character;
using SakuraMod.SakuraModCode.Cards;
using STS2RitsuLib.Compat;

namespace SakuraMod.SakuraModCode.Telemetry;

internal sealed class BalanceRunIdentity
{
    [JsonPropertyName("run_key")]
    public string RunKey { get; set; } = string.Empty;

    [JsonPropertyName("started_coverage_sent")]
    public bool StartedCoverageSent { get; set; }

    [JsonPropertyName("context")]
    public SakuraTelemetryRunContext? Context { get; set; }

    [JsonPropertyName("context_checksum")]
    public string ContextChecksum { get; set; } = string.Empty;

    [JsonPropertyName("deck_evidence")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<SakuraTelemetryCardInfo>? DeckEvidence { get; set; }

    // Old in-progress saves can still prove ownership. Keep the card identities
    // and definitions, without preserving old battle counters or generated cards.
    [JsonPropertyName("usage")]
    public JsonArray? LegacyUsage
    {
        set
        {
            if (value is not null && DeckEvidence is null)
                DeckEvidence = value.OfType<JsonObject>()
                    .Where(static row => (string?)row["provenance"] == "deck_owned")
                    .Select(static row => row.Deserialize<SakuraTelemetryCardInfo>())
                    .ToArray();
        }
    }

    [JsonPropertyName("reward_choices")]
    public List<SakuraTelemetryRewardChoice> RewardChoices { get; set; } = [];

    public static BalanceRunIdentity Create() =>
        new() { RunKey = Guid.CreateVersion7().ToString("D") };

    public bool IsValid() =>
        Guid.TryParseExact(RunKey, "D", out _);
}

internal sealed record SakuraTelemetryGameplayMod(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("version")] string Version);

internal sealed record SakuraTelemetryRunContext(
    [property: JsonPropertyName("balance_contract_version")] int BalanceContractVersion,
    [property: JsonPropertyName("run_key")] string RunKey,
    [property: JsonPropertyName("sakura_mod_version")] string SakuraModVersion,
    [property: JsonPropertyName("ascension")] int Ascension,
    [property: JsonPropertyName("player_count")] int PlayerCount,
    [property: JsonPropertyName("game_mode")] string GameMode,
    [property: JsonPropertyName("gameplay_mods")] IReadOnlyList<SakuraTelemetryGameplayMod> GameplayMods);

internal sealed record SakuraTelemetryBalanceRun(
    [property: JsonPropertyName("balance_contract_version")] int BalanceContractVersion,
    [property: JsonPropertyName("run_key")] string RunKey,
    [property: JsonPropertyName("context_checksum")] string ContextChecksum,
    [property: JsonPropertyName("usage")] IReadOnlyList<JsonObject> Usage,
    [property: JsonPropertyName("context"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] SakuraTelemetryRunContext? Context = null,
    [property: JsonPropertyName("card_definitions"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<SakuraTelemetryCardInfo>? CardDefinitions = null,
    [property: JsonPropertyName("reward_choices"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<SakuraTelemetryRewardChoice>? RewardChoices = null);

internal readonly record struct SakuraTelemetryCardInfo(
    [property: JsonPropertyName("id")] string CardId,
    [property: JsonPropertyName("upgrade")] int UpgradeLevel,
    [property: JsonPropertyName("rarity")] string Rarity,
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("base_cost_bucket")] string BaseCostBucket,
    [property: JsonPropertyName("category")] string Category,
    [property: JsonPropertyName("owner")] string Owner);

internal static class SakuraTelemetryContract
{
    internal const int Version = 2;
    internal const int ReportVersion = 4;

    internal static IReadOnlyList<SakuraTelemetryGameplayMod> GameplayMods(
        IEnumerable<RitsuModInfo> knownMods) =>
        knownMods
            .Where(static mod => mod.IsLoaded && mod.AffectsGameplay)
            .GroupBy(static mod => mod.Id, StringComparer.Ordinal)
            .Select(static group => group
                .OrderBy(static mod => mod.Version ?? "unknown", StringComparer.Ordinal)
                .First())
            .Select(static mod => new SakuraTelemetryGameplayMod(
                mod.Id,
                string.IsNullOrWhiteSpace(mod.Version) ? "unknown" : mod.Version.Trim()))
            .OrderBy(static mod => mod.Id, StringComparer.Ordinal)
            .ThenBy(static mod => mod.Version, StringComparer.Ordinal)
            .ToArray();

    internal static string SakuraModVersion(IReadOnlyList<SakuraTelemetryGameplayMod> gameplayMods) =>
        gameplayMods.FirstOrDefault(static mod => mod.Id == MainFile.ModId)?.Version ?? "unknown";

    internal static string ContextChecksum(SakuraTelemetryRunContext context)
    {
        var canonical = context with
        {
            GameplayMods = context.GameplayMods
                .OrderBy(static mod => mod.Id, StringComparer.Ordinal)
                .ThenBy(static mod => mod.Version, StringComparer.Ordinal)
                .ToArray()
        };
        var json = JsonSerializer.Serialize(canonical);
        return $"sha256:{Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(json)))}";
    }
}

internal static class SakuraTelemetryCardClassifier
{
    internal static bool TryClassify(CardModel card, out SakuraTelemetryCardInfo info)
    {
        ArgumentNullException.ThrowIfNull(card);

        if (!TryClassifyOwner(card.GetType(), out var category, out var owner))
        {
            info = default;
            return false;
        }

        // Vanilla cards report their canonical definition: some instances vary
        // (MadScience takes its type from Tinker Time), and the receiver keys
        // card metadata by version, not by instance. The upgrade level stays
        // the instance's own.
        var definition = owner == "vanilla" ? card.CanonicalInstance : card;
        info = new SakuraTelemetryCardInfo(
            card.Id.Entry,
            card.CurrentUpgradeLevel,
            definition.Rarity.ToString(),
            definition.Type.ToString(),
            BaseCostBucket(definition),
            category,
            owner);
        return true;
    }

    internal static bool TryClassifyOwner(Type cardType, out string category, out string owner)
    {
        if (SakuraCardCatalog.TryGetMetadata(cardType, out var metadata)
            && !typeof(SpellCard).IsAssignableFrom(cardType))
        {
            category = metadata.Era switch
            {
                SourceEraClass.Clear => "transparent",
                SourceEraClass.Clow => "clow",
                SourceEraClass.Sakura => "sakura",
                null => "special",
                _ => throw new ArgumentOutOfRangeException(nameof(cardType))
            };
            owner = MainFile.ModId;
            return true;
        }

        if (typeof(SpellCard).IsAssignableFrom(cardType))
        {
            category = "spell";
            owner = MainFile.ModId;
            return true;
        }

        if (cardType.Assembly == typeof(CardModel).Assembly)
        {
            category = "vanilla";
            owner = "vanilla";
            return true;
        }

        category = string.Empty;
        owner = string.Empty;
        return false;
    }

    private static string BaseCostBucket(CardModel card)
    {
        if (card.EnergyCost.CostsX)
            return "X";

        return card.EnergyCost.Canonical switch
        {
            < 0 => "unplayable",
            >= 4 => "4+",
            var cost => cost.ToString()
        };
    }
}
