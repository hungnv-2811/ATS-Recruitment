using ATS.AiScreening.Domain.Entities;

namespace ATS.AiScreening.Application.Scoring;

/// <summary>
/// FR-22: dua ket qua mot lan cham vao "diem chinh thuc" cua don va ghi dau vet vao nhat ky.
/// Dung chung cho lo/tu dong (Worker) va xem truoc (API) nen hai duong khong the khac quy tac.
/// </summary>
public static class OfficialScore
{
    /// <returns>true neu diem chinh thuc da doi sang ket qua nay.</returns>
    public static bool Apply(AiScore score, ScoringOutcome outcome, string inputHash, ScoringLogEntry entry, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(score);
        ArgumentNullException.ThrowIfNull(outcome);
        ArgumentNullException.ThrowIfNull(entry);

        var (previousScore, previousAdapter) = (score.Score, score.AdapterUsed);
        if (!score.TryApply(outcome.Result, outcome.ModelVersion, outcome.CacheId, inputHash, now))
        {
            return false;
        }

        var changed = previousScore is not null
                      && (previousScore != score.Score || !string.Equals(previousAdapter, score.AdapterUsed, StringComparison.Ordinal));
        entry.MarkApplied(score.ApplicationId, changed ? previousScore : null, changed ? previousAdapter : null);
        return true;
    }
}
