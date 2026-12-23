namespace ATS.Recruitment.Domain;

/// <summary>Ly do tu choi HR chon. Ung vien THAY ly do nay, nen chi gom cac ly do ve cong viec.</summary>
public enum RejectionReason
{
    MissingSkills = 0,
    InsufficientExperience = 1,
    PositionFilled = 2,
    LocationOrSchedule = 3,

    /// <summary>HR khong neu ly do cu the.</summary>
    Other = 4,
}
