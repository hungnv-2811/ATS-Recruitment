using System.Text.RegularExpressions;
using ATS.AiScreening.Domain.Ports;

namespace ATS.AiScreening.Domain.Services;

/// <summary>
/// An danh CV bang regex. Regex thuan, khong I/O, khong SDK ngoai — nen dat trong
/// Domain hoan toan hop le, va DAY LA DIEU KIEN de constructor <c>internal</c> cua
/// <see cref="AnonymizedCv"/> hoat dong ma khong can <c>InternalsVisibleTo</c>.
/// </summary>
/// <remarks>
/// Phase 2: truyen them <see cref="IPiiRedactor"/> (LLM, ben Infrastructure) de chay
/// truoc, regex o day van chay tiep nhu luoi an toan thu hai.
///
/// Thu tu thay the CO Y NGHIA: link mang xa hoi truoc email (tranh "linkedin.com/in/a@b"),
/// ngay sinh truoc ngay thang tran, dong "Ho ten:" truoc heuristic dong dau.
/// Ky nang va "N nam kinh nghiem" trich tren van ban DA go PII — chung khong phai PII
/// va la thu cac adapter cham diem can.
/// </remarks>
public sealed partial class SimpleAnonymizer : IAnonymizer
{
    private readonly IPiiRedactor? _redactor;

    public SimpleAnonymizer(IPiiRedactor? redactor = null) => _redactor = redactor;

    public async Task<AnonymizedCv> AnonymizeAsync(string rawCvText, CandidatePii? known = null, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rawCvText);

        var raw = PiiSweep.Clean(rawCvText);
        var sweep = PiiSweep.Collect(raw, known); // thu gia tri TRUOC khi bat ky tang nao xoa nhan

        // Tang 1 (tuy chon, phase 2): LLM go PII tinh vi hon.
        var text = _redactor is null
            ? raw
            : await _redactor.RedactAsync(raw, ct).ConfigureAwait(false);

        if (!string.IsNullOrWhiteSpace(known?.Email))
        {
            text = text.Replace(known.Email.Trim(), "[EMAIL]", StringComparison.OrdinalIgnoreCase);
        }

        // Tang 2 (luon chay): luoi an toan bang regex, roi quet lai moi vi tri cua gia tri da nhan ra.
        text = sweep.Apply(Redact(text));

        return new AnonymizedCv(
            text,
            skills: SkillCatalog.ExtractKnownSkills(text),
            experienceKeywords: SkillCatalog.ExtractExperienceKeywords(text));
    }

    /// <summary>Chi phan go PII — tach ra de test va de doc de hon.</summary>
    private static string Redact(string text)
    {
        text = SocialLinkRegex().Replace(text, "[LINK]");
        text = UrlRegex().Replace(text, "[LINK]");
        text = PersonalSiteRegex().Replace(text, "[LINK]");
        text = ObfuscatedEmailRegex().Replace(text, "[EMAIL]");
        text = EmailRegex().Replace(text, "[EMAIL]");
        text = SpacedEmailRegex().Replace(text, "[EMAIL]");
        text = NameLabelRegex().Replace(text, m => m.Groups["label"].Value + "[NAME]");
        text = ReferenceLabelRegex().Replace(text, m => m.Groups["label"].Value + "[REFERENCE]");
        text = SelfIntroNameRegex().Replace(text, m => RedactNameGroup(m, "lead"));
        text = HonorificNameRegex().Replace(text, m => RedactNameGroup(m, "lead"));
        text = BirthDateLabelRegex().Replace(text, m => m.Groups["label"].Value + "[DOB]");
        text = BirthYearRegex().Replace(text, "[DOB]");
        text = FullDateRegex().Replace(text, "[DATE]");
        text = AgeLabelRegex().Replace(text, m => m.Groups["label"].Value + "[AGE]");
        text = AgeRegex().Replace(text, "[AGE]");
        text = GenderLabelRegex().Replace(text, m => m.Groups["label"].Value + "[GENDER]");
        text = GenderNoColonRegex().Replace(text, m => m.Groups["label"].Value + "[GENDER]");
        text = StandaloneGenderRegex().Replace(text, "[GENDER]");
        text = YearByGenderRegex().Replace(text, "[DOB]");
        // So co "+ma nuoc" truoc CCCD: 12 chu so sau dau + la dien thoai.
        text = InternationalPhoneRegex().Replace(text, m => m.Value.Count(char.IsAsciiDigit) >= 8 ? "[PHONE]" : m.Value);
        // CCCD/CMND truoc SDT: 12 chu so bat dau bang 0 khong duoc de regex SDT cat doi.
        text = LabeledIdRegex().Replace(text, m => m.Groups["label"].Value + "[ID]");
        text = NationalIdRegex().Replace(text, "[ID]");
        text = SocialHandleRegex().Replace(text, m => m.Groups["label"].Value + "[LINK]");
        text = LabelledPhoneRegex().Replace(text, m => IsDateLike(m.Value) ? m.Value : m.Groups["label"].Value + "[PHONE]");
        text = PhoneRegex().Replace(text, m => IsDateLike(m.Value) ? m.Value : "[PHONE]");
        text = AddressLabelRegex().Replace(text, m => m.Groups["label"].Value + "[ADDRESS]");
        text = LivingAtRegex().Replace(text, m => m.Groups["label"].Value + "[ADDRESS]");
        text = PlaceLineRegex().Replace(text, "[ADDRESS]");
        text = StreetAddressRegex().Replace(text, "[ADDRESS]");
        text = AdminAreaRegex().Replace(text, "[ADDRESS]");
        text = SchoolSuffixRegex().Replace(text, "[SCHOOL]");
        text = SchoolRegex().Replace(text, "[SCHOOL]");
        text = RedactLeadingName(text);
        text = StandaloneNameRegex().Replace(text, "[NAME]");
        return text;
    }

    /// <summary>"05.2019 - 08.2021", "01 2019 - 2020" du chu so nhu SDT nhung la khoang thoi gian.</summary>
    private static bool IsDateLike(string value) => DateRangeRegex().IsMatch(value);

    // Cac gia tri PiiSweep thu tu van ban goc, dung CHUNG regex voi luot go.
    internal static IEnumerable<Match> IntroducedNames(string text)
        => SelfIntroNameRegex().Matches(text).Concat(HonorificNameRegex().Matches(text));

    internal static IEnumerable<Match> Emails(string text) => EmailRegex().Matches(text);

    internal static IEnumerable<Match> StreetAddresses(string text) => StreetAddressRegex().Matches(text);

    internal static IEnumerable<Match> AdminAreas(string text) => AdminAreaRegex().Matches(text);

    internal static IEnumerable<Match> LabelledPhones(string text)
        => LabelledPhoneRegex().Matches(text).Where(m => !IsDateLike(m.Value));

    internal static IEnumerable<Match> LabelledBirthDates(string text) => BirthDateLabelRegex().Matches(text);

    // Tu chuc danh hay dung sau "Tôi là ..." / "anh ..." — gap tu nay thi KHONG phai ten nguoi.
    private static readonly HashSet<string> RoleWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "Developer", "Engineer", "Intern", "Fresher", "Junior", "Senior", "Backend", "Frontend", "Fullstack",
        "Tester", "QA", "Designer", "Manager", "Lead", "Leader", "Team", "Sinh", "Lập", "Kỹ", "Nhân",
        "Chuyên", "Trưởng", "Giám", "Thực", "Software", "Data", "DevOps", "Mobile", "Web",
    };

    /// <summary>Thay nhom <c>name</c> bang [NAME] neu no giong ten nguoi (khong chua ky nang, khong chua tu chuc danh).</summary>
    private static string RedactNameGroup(Match m, string keepGroup)
    {
        var name = m.Groups["name"].Value;
        var words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var isName = words.All(w => !RoleWords.Contains(w)) && SkillCatalog.ExtractKnownSkills(name).Count == 0;
        return isName ? m.Groups[keepGroup].Value + "[NAME]" : m.Value;
    }

    /// <summary>
    /// Dong khong rong DAU TIEN gom 2–5 tu viet hoa chu cai dau, khong so, khong dau hai cham —
    /// gan nhu chac chan la ho ten ("NGUYỄN VĂN AN", "Trần Thị Bình").
    /// </summary>
    private static string RedactLeadingName(string text)
    {
        var match = FirstLineRegex().Match(text);
        if (!match.Success)
        {
            return text;
        }

        // Bo biet danh trong ngoac: "Nguyễn Anh Tuấn (Ryan Nguyen)".
        var line = match.Groups["line"].Value.Split('(')[0].Trim();
        var words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var looksLikeName = words.Length is >= 2 and <= 5
                            && words.All(w => char.IsUpper(w[0]) && w.All(char.IsLetter))
                            && SkillCatalog.ExtractKnownSkills(line).Count == 0;

        return looksLikeName
            ? string.Concat(text.AsSpan(0, match.Groups["line"].Index), "[NAME]", text.AsSpan(match.Groups["line"].Index + match.Groups["line"].Length))
            : text;
    }

    // facebook.com/x, fb.com/x, m.facebook.com/x, linkedin.com/in/x, github.com/x, co hoac khong http(s)://www.
    [GeneratedRegex(@"(?:https?://)?(?:[\w-]+\.)?(?:(?:facebook|fb|linkedin|github|gitlab|zalo|instagram|twitter)\.(?:com|me)|\bt\.me)/[^\s,;)\]]+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SocialLinkRegex();

    [GeneratedRegex(@"[\w\.\-\+'%]+@[\w\-]+(\.[\w\-]+)+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex EmailRegex();

    // SDT VN: 0912345678, 0912 345 678, 091.234.5678, 0912 - 345 - 678, +84 912 345 678, (+84) 912345678, (028) 3812 3456.
    // Can 9–10 chu so sau dau so: nam "2019 - 2021" hay "5 năm" khong bi nuot.
    [GeneratedRegex(@"(?<![\w+])(?:\(0\d{1,4}\)\s?\d(?:(?:[ \t\u00a0]{0,2}(?:[.\-–][ \t\u00a0]{0,2})?|\r?\n)\d){5,8}|(?:\(?\+?84\)?[\s.\-]?|0)\d(?:(?:[ \t\u00a0]{0,2}(?:[.\-–][ \t\u00a0]{0,2})?|\r?\n)\d){7,9})(?!\d)", RegexOptions.CultureInvariant)]
    private static partial Regex PhoneRegex();

    // So quoc te: +ma nuoc roi 7–14 chu so nua. Khong nuot "2019 - 2021" hay "06/2024" dung ngay sau.
    [GeneratedRegex(@"(?<![\w+])\(?\+\d{1,3}\)?(?:[ \t\u00a0]{0,2}(?:[.\-][ \t\u00a0]{0,2})?\(?(?!(?:19|20)\d\d\s*[-–—]\s*(?:19|20|nay|hiện|now|present))(?!\d{1,2}[./\-](?:19|20)\d\d)\d{1,12}\)?){1,7}", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex InternationalPhoneRegex();

    // Co nhan thi nhan ca so nuoc ngoai khong co dau +.
    [GeneratedRegex(@"(?i)(?<label>\b(?:số\s*điện\s*thoại|so\s*dien\s*thoai|điện\s*thoại|dien\s*thoai|di\s*động|di\s*dong|sđt|sdt|đt|phone|tel|hotline|contact\s*number)\s*[:\-]?\s*)(?<v>[+(]?\d(?:[ .\-()]{0,3}\d){8,14})(?!\d)", RegexOptions.CultureInvariant)]
    private static partial Regex LabelledPhoneRegex();

    // thang/nam, hoac hai nam noi bang gach.
    [GeneratedRegex(@"(?<!\d)(?:(?:0?[1-9]|1[0-2])[./\-](?:19|20)\d{2}|(?:19|20)\d{2}\s*[\-–—]\s*(?:19|20)\d{2})(?!\d)", RegexOptions.CultureInvariant)]
    private static partial Regex DateRangeRegex();

    [GeneratedRegex(@"(?im)(?<label>\b(?:họ\s*(?:và\s*)?tên|ho\s*(?:va\s*)?ten|full\s*name|name|tên|ten|ứng\s*viên|ung\s*vien|candidate|applicant)\s*[:\-]\s*)[^\r\n]+")]
    private static partial Regex NameLabelRegex();

    [GeneratedRegex(@"(?im)(?<label>\b(?:ngày\s*sinh|ngay\s*sinh|năm\s*sinh|nam\s*sinh|sinh\s*ngày|sinh\s*ngay|date\s*of\s*birth|dob|birthday|birth\s*date|sinh\s*nhật|sinh\s*nhat|born(?:\s+on)?)\s*[:\-]?\s*)[^\r\n]+")]
    private static partial Regex BirthDateLabelRegex();

    // Ngay du 3 phan (dd/mm/yyyy) hau nhu chi la ngay sinh; moc lam viec trong CV thuong la mm/yyyy.
    [GeneratedRegex(@"\b(?:\d{1,2}[/\-.]\d{1,2}[/\-.](?:19|20)\d{2}|(?:19|20)\d{2}[/\-.]\d{1,2}[/\-.]\d{1,2})\b", RegexOptions.CultureInvariant)]
    private static partial Regex FullDateRegex();

    [GeneratedRegex(@"(?im)(?<label>(?:\b(?:địa\s*chỉ|dia\s*chi|address|nơi\s*ở|noi\s*o|chỗ\s*ở|cho\s*o|thường\s*trú|thuong\s*tru|tạm\s*trú|tam\s*tru|quê\s*quán|que\s*quan|hometown|nơi\s*cư\s*trú|noi\s*cu\s*tru|hộ\s*khẩu|ho\s*khau|location)(?:\s+\p{L}+){0,3}|(?<!\p{L})(?:[đd]/c|đc|add|residence))\s*[:\-]\s*)[^\r\n]+")]
    private static partial Regex AddressLabelRegex();

    // "Số 12 ngõ 34 đường Láng", "123 Nguyễn Trãi, Quận 1" ... — so nha + tu khoa duong/pho/ngo/hem.
    [GeneratedRegex(@"(?i)\b(?:số\s*|so\s*)?\d+[A-Za-z]?(?:/\d+)*\s+(?:đường|duong|phố|pho|ngõ|ngo|ngách|ngach|hẻm|hem|kiệt|kiet)\s+[^\r\n]+")]
    private static partial Regex StreetAddressRegex();

    [GeneratedRegex(@"(?i)(?:trường\s+|truong\s+)?(?:đại\s*học|dai\s*hoc|cao\s*đẳng|cao\s*dang|học\s*viện|hoc\s*vien|THPT|trung\s*học|trung\s*hoc|university|college|academy|institute\s+of)[ \t]+[^\r\n,;\-–(]{0,60}")]
    private static partial Regex SchoolRegex();

    // "RMIT University", "FPT University" — ten truong dung TRUOC tu khoa.
    [GeneratedRegex(@"\b(?:[A-Z][\w&]*[ \t]+){1,4}(?:University|College|Academy)\b(?![ \t]+of\b)", RegexOptions.CultureInvariant)]
    private static partial Regex SchoolSuffixRegex();

    // Moi URL con lai (portfolio, blog ten mien rieng): khong mang ky nang, de lo danh tinh.
    [GeneratedRegex(@"\bhttps?://[^\s,;)\]]+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex UrlRegex();

    // "ten-minh.github.io", "www.ten-minh.com/cv": trang ca nhan khong co http://.
    [GeneratedRegex(@"\bwww\.[^\s,;)\]]+|\b[\w\-]+\.(?:github\.io|gitlab\.io|vercel\.app|netlify\.app|wordpress\.com|blogspot\.com|notion\.site)(?:/[^\s,;)\]]*)?", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PersonalSiteRegex();

    // "binhtt [at] gmail [dot] com", "an (at) gmail.com", "an[@]mail.vn".
    [GeneratedRegex(@"[\w.\-+]+\s*[\[({<]\s*(?:at|@)\s*[\])}>]\s*[\w\-]+(?:\s*(?:[\[({<]\s*(?:dot|\.)\s*[\])}>]|\.)\s*[\w\-]+)+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ObfuscatedEmailRegex();

    [GeneratedRegex(@"(?im)(?<label>\b(?:người\s*(?:tham\s*chiếu|tham\s*khảo|giới\s*thiệu|liên\s*hệ|xác\s*nhận)|nguoi\s*(?:tham\s*chieu|tham\s*khao|gioi\s*thieu|lien\s*he|xac\s*nhan)|tham\s*chiếu|references?|referees?)\s*[:\-]\s*)[^\r\n]+")]
    private static partial Regex ReferenceLabelRegex();

    // "Tôi là Lê Minh Châu", "mình là ...", "My name is ..." — 2–5 tu viet hoa chu dau.
    [GeneratedRegex(@"(?<lead>(?i:\b(?:tôi\s+là|toi\s+la|mình\s+là|minh\s+la|em\s+là|em\s+la|tên\s+là|ten\s+la|(?:tôi|em|mình)\s+tên|(?:toi|em|minh)\s+ten|tên\s+(?:tôi|em|mình)\s+là|my\s+name\s+is|i\s+am|i'm)\s+))(?<name>\p{Lu}\p{Ll}*(?:\s+\p{Lu}\p{Ll}*){1,4})", RegexOptions.CultureInvariant)]
    private static partial Regex SelfIntroNameRegex();

    // "anh Phạm Quốc Dũng", "chị Trần Thị Lan", "Mr. John Smith".
    [GeneratedRegex(@"(?<lead>(?<![Tt]iếng\s)\b(?:anh|chị|ông|bà|thầy|cô|ThS\.?|TS\.?|PGS\.?|GS\.?|KS\.?|Mr\.?|Ms\.?|Mrs\.?)\s+)(?<name>\p{Lu}\p{Ll}*(?:\s+\p{Lu}\p{Ll}*){1,4})", RegexOptions.CultureInvariant)]
    private static partial Regex HonorificNameRegex();

    // "sinh năm 2003", "sinh 2003", "SN 2003", "born in 2003".
    [GeneratedRegex(@"(?i)\b(?:sinh\s*năm|sinh\s*nam|sinh|sn|ns|born\s*in)\s*[:\-]?\s*(?:19|20)\d{2}\b", RegexOptions.CultureInvariant)]
    private static partial Regex BirthYearRegex();

    [GeneratedRegex(@"(?im)(?<label>\b(?:tuổi|tuoi|age)(?:\s+(?:đời|doi))?\s*[:\-]\s*)[^\r\n]+|(?<label>\b(?:tuổi|tuoi|age)\s+)\d{2}\b")]
    private static partial Regex AgeLabelRegex();

    [GeneratedRegex(@"(?i)\b\d{2}\s*(?:tuổi|tuoi|years?\s*old)\b", RegexOptions.CultureInvariant)]
    private static partial Regex AgeRegex();

    [GeneratedRegex(@"(?im)(?<label>\b(?:giới\s*tính|gioi\s*tinh|giới|gioi|gt|phái|phai|gender|sex)\s*[:\-]\s*)[^\r\n]+")]
    private static partial Regex GenderLabelRegex();

    // "Giới tính Nữ" — thieu dau hai cham.
    [GeneratedRegex(@"(?i)(?<label>\b(?:giới\s*tính|gioi\s*tinh|gender|sex)\s+)(?:nam|nữ|nu|male|female|khác)\b", RegexOptions.CultureInvariant)]
    private static partial Regex GenderNoColonRegex();

    // Gioi tinh khong nhan: phai dung rieng giua dau phan cach ("Nam | 1993", "- Nu"). "Viet Nam", "Nam Dinh" khong dinh.
    [GeneratedRegex(@"(?im)(?<=(?:^|[|,;•/]|[ \t][\-–])[ \t]*(?:[\-–*][ \t]*)?)(?:nam|nữ|nu|male|female)(?=[ \t]*(?:\r?$|[|,;/(•]|[\-–][ \t]))", RegexOptions.CultureInvariant)]
    private static partial Regex StandaloneGenderRegex();

    // "an.nguyen @ gmail.com": co khoang trang quanh @.
    [GeneratedRegex(@"[\w.\-+]+[ \t]*@[ \t]*[\w\-]+(?:\.[\w\-]+)+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SpacedEmailRegex();

    // "Hiện sống tại Cầu Giấy, Hà Nội", "đang cư trú tại ...". KHONG gom "làm việc tại" — do la kinh nghiem.
    [GeneratedRegex(@"(?im)(?<label>\b(?:sống|song|cư\s*trú|cu\s*tru|trú|tru|ở|sinh\s*sống)\s+(?:tại|tai)\s*:?\s+|\b(?:đang|dang|hiện|hien)\s+(?:ở|o)\s+)[^\r\n]+", RegexOptions.CultureInvariant)]
    private static partial Regex LivingAtRegex();

    // CCCD 12 so, CMND 9 so co nhan; 12 chu so lien tiep dung rieng cung coi la CCCD.
    [GeneratedRegex(@"(?i)(?:\b(?:cccd|cmnd|cmt|căn\s*cước|can\s*cuoc|số\s*định\s*danh|so\s*dinh\s*danh|id\s*card)\s*[:\-]?\s*\d{9,12}\b|(?<!\d)\d{12}(?!\d))", RegexOptions.CultureInvariant)]
    private static partial Regex NationalIdRegex();

    // "Phường Dịch Vọng, Cầu Giấy, Hà Nội", "quận Hoàn Kiếm": don vi hanh chinh + ten viet hoa, ca cac doan ", Ten" theo sau.
    [GeneratedRegex(@"(?i:\b(?:phường|phuong|xã|quận|quan|huyện|huyen|tỉnh|tinh|thành\s*phố|thanh\s*pho|tp\.?|district|ward))\s+\p{Lu}[^\r\n,;]{0,40}(?:,\s*\p{Lu}[^\r\n,;]{0,30}){0,3}", RegexOptions.CultureInvariant)]
    private static partial Regex AdminAreaRegex();

    // Dia chi khong nhan: ca doan (dau dong hoac sau "|") ket thuc bang ten tinh/thanh.
    // shortcut: danh sach ten co dinh, "Cong ty X, Ha Noi" dung rieng mot dong cung bi che; can NER khi can chinh xac hon.
    private const string Places =
        "Hà Nội|Ha Noi|Hanoi|Hồ Chí Minh|Ho Chi Minh City|Ho Chi Minh|HCMC|HCM|Thu Duc City|Thủ Đức|Đà Nẵng|Da Nang|Hải Phòng|Cần Thơ|" +
        "An Giang|Bà Rịa - Vũng Tàu|Vũng Tàu|Bạc Liêu|Bắc Giang|Bắc Kạn|Bắc Ninh|Bến Tre|Bình Dương|Bình Định|Bình Phước|Bình Thuận|" +
        "Cà Mau|Cao Bằng|Đắk Lắk|Đắk Nông|Điện Biên|Đồng Nai|Đồng Tháp|Gia Lai|Hà Giang|Hà Nam|Hà Tĩnh|Hải Dương|Hậu Giang|Hòa Bình|" +
        "Hưng Yên|Khánh Hòa|Khánh Hoà|Nha Trang|Kiên Giang|Kon Tum|Lai Châu|Lạng Sơn|Lào Cai|Lâm Đồng|Đà Lạt|Long An|Nam Định|Nghệ An|" +
        "Ninh Bình|Ninh Thuận|Phú Thọ|Phú Yên|Quảng Bình|Quảng Nam|Quảng Ngãi|Quảng Ninh|Quảng Trị|Sóc Trăng|Sơn La|Tây Ninh|" +
        "Thái Bình|Thái Nguyên|Thanh Hóa|Thừa Thiên Huế|Huế|Tiền Giang|Trà Vinh|Tuyên Quang|Vĩnh Long|Vĩnh Phúc|Yên Bái|Quy Nhơn|Thủ Dầu Một";

    [GeneratedRegex(@"(?m)(?<=(?:^|[|;•])[ \t]*(?:[\-–*][ \t]+)?)(?:[\p{Lu}\d][^,|;:\r\n]{0,45},[ \t]*){0,6}(?:(?:TP\.?|Thành phố|Tỉnh)[ \t]*)?(?:" + Places + @")(?=[ \t]*\.?[ \t]*(?:\r?$|[|;•]))", RegexOptions.CultureInvariant)]
    private static partial Regex PlaceLineRegex();

    [GeneratedRegex(@"(?im)(?<=\[GENDER\][ \t]*[|,;/•\-–][ \t]*)(?:19[4-9]\d|20[01]\d)(?=[ \t]*(?:\r?$|[|,;•]))|(?<![\w/.\-])(?:19[4-9]\d|20[01]\d)(?=[ \t]*[|,;/•\-–][ \t]*\[GENDER\])", RegexOptions.CultureInvariant)]
    private static partial Regex YearByGenderRegex();

    // "Passport No.: B9876543", "CMND cũ: 123456789".
    [GeneratedRegex(@"(?i)(?<label>\b(?:passport|hộ\s*chiếu|ho\s*chieu|cccd|cmnd|id)(?:[ \t]+(?:no\.?|number|số|so|cũ|cu|mới|moi))?[ \t]*[:\-#][ \t]*)[A-Z]{0,2}\d{7,12}\b", RegexOptions.CultureInvariant)]
    private static partial Regex LabeledIdRegex();

    [GeneratedRegex(@"(?i)(?<label>\b(?:instagram|facebook|fb|twitter|tiktok|telegram|github|zalo)[ \t]*[:\-][ \t]*)@[\w.]{3,}", RegexOptions.CultureInvariant)]
    private static partial Regex SocialHandleRegex();

    // Ho ten dung rieng mot dong o giua CV: bat dau bang ho Viet, 2–5 tu viet hoa.
    // shortcut: ten nuoc ngoai o giua CV khong bat duoc; can NER khi can.
    [GeneratedRegex(@"(?m)(?<=^[ \t]*)(?i:nguyễn|trần|lê|phạm|hoàng|huỳnh|phan|vũ|võ|đặng|bùi|đỗ|hồ|ngô|dương|lý|đinh|đào|trịnh|trương|lâm|mai|tô|hà|cao|châu|lưu|vương|phùng|quách|tạ|tống|kiều)(?:[ \t]+\p{Lu}[\p{L}]*){1,4}(?=[ \t]*\r?$)", RegexOptions.CultureInvariant)]
    private static partial Regex StandaloneNameRegex();

    [GeneratedRegex(@"\A\s*(?<line>[^\r\n:]+)")]
    private static partial Regex FirstLineRegex();
}
