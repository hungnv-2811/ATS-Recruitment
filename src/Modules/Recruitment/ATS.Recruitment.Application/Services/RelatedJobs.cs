using System.Text.RegularExpressions;
using ATS.Recruitment.Domain;

namespace ATS.Recruitment.Application.Services;

/// <summary>
/// Viec lam lien quan, khong dung AI: cung hinh thuc, roi cung dia diem, roi nhieu tu chung o tieu de/yeu cau,
/// cuoi cung tin moi hon.
/// </summary>
/// <remarks>
/// Chi xep tren nhom ung vien DB da gioi han (<see cref="JobService.RelatedCandidateLimit"/>).
/// shortcut: dem moi tu, chua loai tu dung — them danh sach tu dung khi goi y bi nhieu.
/// </remarks>
internal static class RelatedJobs
{
    public static IEnumerable<Job> Rank(Job current, IEnumerable<Job> candidates)
    {
        var words = Words(current);
        return candidates
            .OrderByDescending(j => j.EmploymentType == current.EmploymentType)
            .ThenByDescending(j => current.Location.Length > 0
                && string.Equals(j.Location, current.Location, StringComparison.OrdinalIgnoreCase))
            .ThenByDescending(j => Words(j).Count(words.Contains))
            .ThenByDescending(j => j.PostedAt);
    }

    // Giu "c#", "c++", ".net"; chi bo dau cham cuoi cau.
    private static HashSet<string> Words(Job job)
        => Regex.Split($"{job.Title} {job.Requirements}".ToLowerInvariant(), @"[^\p{L}\p{N}#+.]+")
            .Select(w => w.TrimEnd('.'))
            .Where(w => w.Length >= 2)
            .ToHashSet();
}
