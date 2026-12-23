namespace ATS.Recruitment.Domain;

/// <summary>HR ma ung vien dang theo doi (recruitment.followed_hrs). Khoa chinh (candidate_id, hr_profile_id).</summary>
public sealed class FollowedHr
{
    private FollowedHr()
    {
    }

    public FollowedHr(Guid candidateId, Guid hrProfileId, DateTimeOffset followedAt)
    {
        CandidateId = candidateId;
        HrProfileId = hrProfileId;
        FollowedAt = followedAt;
    }

    public Guid CandidateId { get; private set; }

    public Guid HrProfileId { get; private set; }

    public DateTimeOffset FollowedAt { get; private set; }
}
