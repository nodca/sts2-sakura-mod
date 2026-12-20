using System.Text.Json.Nodes;
using STS2RitsuLib.Telemetry;

namespace SakuraMod.SakuraModCode.Telemetry;

internal static class SakuraTelemetryCoverage
{
    internal const int ContractVersion = 3;
    internal const string EventName = "balance_run.coverage";
    internal const string StageStarted = "started";
    internal const string StageTerminalAttempted = "terminal_attempted";

    internal static bool CaptureIfEnabled(
        ITelemetryClient client,
        BalanceRunIdentity identity,
        string stage,
        string gameMode,
        int partyPlayerCount)
    {
        if (stage == StageStarted && identity.StartedCoverageSent)
            return false;
        if (!client.IsEnabled(SakuraTelemetry.RunHistoryRequestId))
            return false;

        client.CapturePayload(EventName, SakuraTelemetry.RunHistoryRequestId, new JsonObject
        {
            ["coverage_contract_version"] = ContractVersion,
            ["run_key"] = identity.RunKey,
            ["stage"] = stage,
            ["game_mode"] = gameMode,
            ["player_count"] = 1,
            ["sakura_player_count"] = 1
        }, new Dictionary<string, object?>
        {
            ["report_scope"] = "player",
            ["party_player_count"] = partyPlayerCount
        });
        if (stage == StageStarted)
            identity.StartedCoverageSent = true;
        return true;
    }
}
