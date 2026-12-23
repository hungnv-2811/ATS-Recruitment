using ATS.SharedKernel;

namespace ATS.Recruitment.Domain;

public enum EmploymentType
{
    FullTime = 0,
    PartTime = 1,
    Internship = 2,
    Contract = 3,
}

/// <summary>Tin tuyen dung (recruitment.jobs). Vong doi: Draft → Open → Closed.</summary>
public sealed class Job : Entity<Guid>
{
    public const int TitleMaxLength = 200;
    public const int LocationMaxLength = 200;

    private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);

    private Job()
    {
    }

    private Job(Guid id, Guid hrOwnerId, DateTimeOffset createdAt)
        : base(id)
    {
        HrOwnerId = hrOwnerId;
        CreatedAt = createdAt;
        Status = JobStatus.Draft;
    }

    /// <summary>Id trong identity.users cua HR so huu tin.</summary>
    public Guid HrOwnerId { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string Description { get; private set; } = string.Empty;

    public string Requirements { get; private set; } = string.Empty;

    public string Location { get; private set; } = string.Empty;

    public EmploymentType EmploymentType { get; private set; }

    /// <summary>Quyen loi (van ban tu do). Null = khong ghi.</summary>
    public string? Benefits { get; private set; }

    /// <summary>Ngay cuoi nhan ho so, tinh den het ngay theo gio Viet Nam. Null = khong han.</summary>
    public DateOnly? Deadline { get; private set; }

    public JobStatus Status { get; private set; }

    /// <summary>Ten file anh trong IFileStorage (server dat). Null = khong co anh.</summary>
    public string? ImagePath { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Lan dau mo tin (Draft → Open). Null khi con Draft.</summary>
    public DateTimeOffset? PostedAt { get; private set; }

    public DateTimeOffset? ClosedAt { get; private set; }

    public static Result<Job> Create(
        Guid hrOwnerId,
        string title,
        string description,
        string requirements,
        string location,
        EmploymentType employmentType,
        bool publish,
        DateTimeOffset now)
    {
        var job = new Job(Guid.CreateVersion7(), hrOwnerId, now);
        var edit = job.Update(title, description, requirements, location, employmentType);
        if (edit.IsFailure)
        {
            return Result.Failure<Job>(edit.Error);
        }

        if (publish)
        {
            job.Publish(now);
        }

        return job;
    }

    /// <summary>Sua noi dung. Tin da Closed thi khong sua duoc nua.</summary>
    public Result Update(string title, string description, string requirements, string location, EmploymentType employmentType)
    {
        if (Status == JobStatus.Closed)
        {
            return Result.Failure(Error.Validation("Tin da dong, khong sua duoc."));
        }

        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length > TitleMaxLength)
        {
            return Result.Failure(Error.Validation($"Tieu de bat buoc, toi da {TitleMaxLength} ky tu."));
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            return Result.Failure(Error.Validation("Mo ta cong viec bat buoc."));
        }

        if ((location?.Trim().Length ?? 0) > LocationMaxLength)
        {
            return Result.Failure(Error.Validation($"Dia diem toi da {LocationMaxLength} ky tu."));
        }

        if (!Enum.IsDefined(employmentType))
        {
            return Result.Failure(Error.Validation("Hinh thuc lam viec khong hop le."));
        }

        Title = title.Trim();
        Description = description.Trim();
        Requirements = requirements?.Trim() ?? string.Empty;
        Location = location?.Trim() ?? string.Empty;
        EmploymentType = employmentType;
        return Result.Success();
    }

    /// <summary>Dat hoac xoa (null / chuoi rong) quyen loi va han nop.</summary>
    public Result SetTerms(string? benefits, DateOnly? deadline, DateTimeOffset now)
    {
        if (Status == JobStatus.Closed)
        {
            return Result.Failure(Error.Validation("Tin da dong, khong sua duoc."));
        }

        // Chi kiem khi han DOI: tin da qua han van sua duoc noi dung khac ma giu nguyen han cu.
        if (deadline != Deadline && deadline < VietnamDate(now))
        {
            return Result.Failure(Error.Validation("Han ung tuyen khong duoc o trong qua khu."));
        }

        Benefits = string.IsNullOrWhiteSpace(benefits) ? null : benefits.Trim();
        Deadline = deadline;
        return Result.Success();
    }

    /// <summary>Gan / go anh. Tin da dong chi con duoc GO anh.</summary>
    public Result SetImage(string? path)
    {
        if (path is not null && Status == JobStatus.Closed)
        {
            return Result.Failure(Error.Validation("Tin da dong, khong sua duoc."));
        }

        ImagePath = path;
        return Result.Success();
    }

    /// <summary>Draft → Open.</summary>
    public Result Publish(DateTimeOffset now)
    {
        if (Status != JobStatus.Draft)
        {
            return Result.Failure(Error.Validation($"Chi tin Draft moi dang duoc (hien tai: {Status})."));
        }

        if (IsExpired(now))
        {
            return Result.Failure(Error.Validation("Han ung tuyen da qua, sua han truoc khi dang."));
        }

        Status = JobStatus.Open;
        PostedAt ??= now;
        return Result.Success();
    }

    /// <summary>Draft/Open → Closed. Dong roi thi khong nhan don moi.</summary>
    public Result Close(DateTimeOffset now)
    {
        if (Status == JobStatus.Closed)
        {
            return Result.Failure(Error.Validation("Tin da dong."));
        }

        Status = JobStatus.Closed;
        ClosedAt = now;
        return Result.Success();
    }

    public bool IsOpen => Status == JobStatus.Open;

    public static DateOnly VietnamDate(DateTimeOffset instant)
        => DateOnly.FromDateTime(instant.ToOffset(VietnamOffset).DateTime);

    /// <summary>Da qua ngay han (gio Viet Nam). Khong doi <see cref="Status"/>.</summary>
    public bool IsExpired(DateTimeOffset now) => Deadline < VietnamDate(now);

    /// <summary>Luat dung chung cho nop don va xem truoc diem: dang Open va chua qua han.</summary>
    public bool IsAcceptingApplications(DateTimeOffset now) => IsOpen && !IsExpired(now);
}
