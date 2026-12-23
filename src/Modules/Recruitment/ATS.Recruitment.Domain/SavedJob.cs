namespace ATS.Recruitment.Domain;

/// <summary>Tin ung vien da luu (recruitment.saved_jobs). Khoa chinh (candidate_id, job_id).</summary>
public sealed class SavedJob
{
    private SavedJob()
    {
    }

    public SavedJob(Guid candidateId, Guid jobId, DateTimeOffset savedAt)
    {
        CandidateId = candidateId;
        JobId = jobId;
        SavedAt = savedAt;
    }

    public Guid CandidateId { get; private set; }

    public Guid JobId { get; private set; }

    public DateTimeOffset SavedAt { get; private set; }
}
