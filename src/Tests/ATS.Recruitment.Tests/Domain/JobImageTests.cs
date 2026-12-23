using System.Text;
using ATS.Recruitment.Domain;
using ATS.Recruitment.Tests.Support;
using Xunit;
using static ATS.Recruitment.Tests.Support.TestImages;

namespace ATS.Recruitment.Tests.Domain;

/// <summary>Bo metadata khoi anh tin: so sanh tung byte voi ket qua mong doi.</summary>
public sealed class JobImageTests
{
    private static byte[] A(string text) => Encoding.ASCII.GetBytes(text);

    /// <summary>TIFF chi co Orientation ma server ghi lai.</summary>
    private static byte[] OnlyOrientation(byte value) =>
        [(byte)'M', (byte)'M', 0, 42, 0, 0, 0, 8, 0, 1, 0x01, 0x12, 0, 3, 0, 0, 0, 1, 0, value, 0, 0, 0, 0, 0, 0];

    private static byte[] Cleaned(byte[] input, string type)
    {
        var result = JobImage.Clean(input);
        Assert.NotNull(result);
        Assert.Equal(type, result.Value.Type);
        Assert.DoesNotContain("SECRET", Encoding.Latin1.GetString(result.Value.Content), StringComparison.Ordinal);
        // Loc lai lan nua khong doi gi.
        Assert.Equal(result.Value.Content, JobImage.Clean(result.Value.Content)!.Value.Content);
        return result.Value.Content;
    }

    private static byte[] DirtyJpeg(ushort orientation, bool bigEndian)
    {
        var jfif = Segment(0xE0, [.. A("JFIF\0"), 1, 2, 1, 0, 72, 0, 72, 2, 1, .. A("SECRET")]); // co thumbnail 2x1
        return Join(
            [0xFF, 0xD8],
            jfif,
            Segment(0xE1, [.. A("Exif\0\0"), .. Tiff(orientation, bigEndian)]),
            Segment(0xE1, A("http://ns.adobe.com/xap/1.0/\0<x>XMP-SECRET</x>")),
            Segment(0xE2, A("ICC_PROFILE\0\u0001\u0001mau")),
            Segment(0xE2, A("MPF\0SECRET")),
            Segment(0xED, A("Photoshop 3.0\0IPTC-SECRET")),
            Segment(0xEE, [.. A("Adobe"), 0, 100, 0, 0, 0, 0, 1, .. A("SECRET")]),
            Segment(0xFE, A("COMMENT-SECRET")),
            [0xFF], // byte dem
            Segment(0xDB, 0, 1, 2),
            Sof,
            Segment(0xC4, 0, 1),
            Sos,
            [0x12, 0xFF, 0x00, 0xFF, 0xD0, 0x34], // byte nhoi va RST trong du lieu nen
            Segment(0xC4, 1, 2), // JPEG progressive: bang moi giua hai scan
            Sos,
            [0x56],
            [0xFF, 0xD9],
            A("TRAILING-SECRET"),
            Jpeg()); // anh phu noi sau (anh chuyen dong, MPF)
    }

    private static byte[] ExpectedJpeg(byte[] exif) => Join(
        [0xFF, 0xD8],
        Segment(0xE0, [.. A("JFIF\0"), 1, 2, 1, 0, 72, 0, 72, 0, 0]),
        exif,
        Segment(0xE2, A("ICC_PROFILE\0\u0001\u0001mau")),
        Segment(0xEE, [.. A("Adobe"), 0, 100, 0, 0, 0, 0, 1]),
        Segment(0xDB, 0, 1, 2),
        Sof,
        Segment(0xC4, 0, 1),
        Sos,
        [0x12, 0xFF, 0x00, 0xFF, 0xD0, 0x34],
        Segment(0xC4, 1, 2),
        Sos,
        [0x56],
        [0xFF, 0xD9]);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Jpeg_bo_metadata_va_du_lieu_noi_sau_nhung_giu_huong_xoay(bool bigEndian)
        => Assert.Equal(
            ExpectedJpeg(Segment(0xE1, [.. A("Exif\0\0"), .. OnlyOrientation(6)])),
            Cleaned(DirtyJpeg(6, bigEndian), "jpg"));

    [Theory]
    [InlineData((ushort)1)]
    [InlineData((ushort)9)]
    public void Jpeg_khong_can_xoay_thi_khong_con_EXIF(ushort orientation)
        => Assert.Equal(ExpectedJpeg([]), Cleaned(DirtyJpeg(orientation, bigEndian: false), "jpg"));

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Png_bo_chunk_chu_va_EXIF_giu_huong_xoay(bool exifAfterData)
    {
        var colour = Chunk("iCCP", A("icc\0\0mau"));
        var data = Chunk("IDAT", 1, 2, 3);
        var exif = Chunk("eXIf", Tiff(8, bigEndian: false));
        var input = Join(
            PngSignature,
            Ihdr,
            Chunk("tEXt", A("Comment\0COMMENT-SECRET")),
            Chunk("zTXt", A("a\0SECRET")),
            Chunk("iTXt", A("XML:com.adobe.xmp\0\0\0\0\0XMP-SECRET")),
            Chunk("tIME", 7, 0xEA, 1, 1, 0, 0, 0),
            Chunk("prVt", A("SECRET")),
            colour,
            exifAfterData ? Join(data, exif) : Join(exif, data),
            Iend,
            A("TRAILING-SECRET"));

        Assert.Equal(
            Join(PngSignature, Ihdr, Chunk("eXIf", OnlyOrientation(8)), colour, data, Iend),
            Cleaned(input, "png"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Exif\0\0")]
    public void WebP_bo_EXIF_XMP_va_chunk_la_giu_huong_xoay(string exifPrefix)
    {
        static byte[] Header(byte flags) => RiffChunk("VP8X", flags, 0, 0, 0, 0, 0, 0, 0, 0, 0);
        var colour = RiffChunk("ICCP", A("mau"));
        var frameHeader = new byte[16];
        var input = Riff(
            Header(0x20 | 0x08 | 0x04 | 0x02),
            colour,
            RiffChunk("ANIM", 0, 0, 0, 0, 0, 0),
            RiffChunk("ANMF", Join(frameHeader, Vp8, RiffChunk("junk", A("SECRET")))),
            RiffChunk("EXIF", Join(A(exifPrefix), Tiff(3, bigEndian: true))),
            RiffChunk("XMP ", A("XMP-SECRET")),
            RiffChunk("junk", A("SECRET")));

        Assert.Equal(
            Riff(
                Header(0x20 | 0x08 | 0x02),
                colour,
                RiffChunk("ANIM", 0, 0, 0, 0, 0, 0),
                RiffChunk("ANMF", Join(frameHeader, Vp8)),
                RiffChunk("EXIF", OnlyOrientation(3))),
            Cleaned(input, "webp"));
    }

    [Fact]
    public void Anh_sach_giu_nguyen_tung_byte()
    {
        Assert.Equal(Png(), Cleaned(Png(), "png"));
        Assert.Equal(Jpeg(), Cleaned(Jpeg(), "jpg"));
        Assert.Equal(WebP(), Cleaned(WebP(), "webp"));
        var lossless = Riff(RiffChunk("VP8L", 0x2F, 0, 0, 0, 0));
        Assert.Equal(lossless, Cleaned(lossless, "webp"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("<html><script>alert(1)</script></html>")]
    [InlineData("%PDF-1.7 khong phai anh")]
    [InlineData("GIF89a..................................")]
    [InlineData("<svg xmlns=\"http://www.w3.org/2000/svg\"></svg>")]
    [InlineData("RIFF0000WAVEfmt ........")]
    public void Noi_dung_khong_phai_anh_duoc_nhan_bi_loai(string content)
        => Assert.Null(JobImage.Clean(A(content)));

    public static TheoryData<string, byte[]> Broken() => new()
    {
        { "jpg thieu EOI", Jpeg()[..^2] },
        { "jpg segment dai qua file", Join([0xFF, 0xD8, 0xFF, 0xE1, 0xFF, 0xFF], Jpeg()) },
        { "jpg rac giua segment", Join([0xFF, 0xD8], Sof, [0x00], Sos, [1, 0xFF, 0xD9]) },
        { "jpg khong co SOF", Join([0xFF, 0xD8], Sos, [1, 0xFF, 0xD9]) },
        { "jpg khong co SOS", Join([0xFF, 0xD8], Sof, [0xFF, 0xD9]) },
        { "png sai CRC", Join(PngSignature, Ihdr, Chunk("IDAT", 1)[..^1], [0], Iend) },
        { "png chunk dai qua file", Join(PngSignature, Ihdr, [0x7F, 0xFF, 0xFF, 0xFF], A("IDAT"), Iend) },
        { "png thieu IEND", Join(PngSignature, Ihdr, Chunk("IDAT", 1)) },
        { "png thieu IDAT", Join(PngSignature, Ihdr, Iend) },
        { "png IHDR khong dung dau", Join(PngSignature, Chunk("IDAT", 1), Ihdr, Iend) },
        { "png IEND co du lieu", Join(PngSignature, Ihdr, Chunk("IDAT", 1), Chunk("IEND", A("SECRET"))) },
        { "png chunk do dai co dinh co byte thua", Join(PngSignature, Ihdr, Chunk("gAMA", A("0000SECRET")), Chunk("IDAT", 1), Iend) },
        { "png chunk bat buoc la", Join(PngSignature, Ihdr, Chunk("CgBI", 0), Chunk("IDAT", 1), Iend) },
        { "webp RIFF dai qua file", WebP()[..^2] },
        { "webp chunk dai qua RIFF", Riff([.. A("VP8 "), 0xFF, 0, 0, 0, 1, 2]) },
        { "webp ANIM co byte thua", Riff(RiffChunk("VP8X", new byte[10]), RiffChunk("ANIM", A("000000SECRET")), Vp8) },
        { "webp khong co du lieu anh", Riff(RiffChunk("EXIF", Tiff(1, bigEndian: true))) },
        { "webp VP8 sai chu ky", Riff(RiffChunk("VP8 ", new byte[12])) },
        { "webp VP8X khong dung dau", Riff(Vp8, RiffChunk("VP8X", new byte[10])) },
    };

    [Theory]
    [MemberData(nameof(Broken))]
    public void File_hong_cau_truc_bi_loai(string reason, byte[] content)
        => Assert.True(JobImage.Clean(content) is null, reason);

    [Fact]
    public void File_cat_cut_hay_bi_sua_byte_khong_lam_no_ngoai_le()
    {
        var frame = Riff(RiffChunk("VP8X", 0x0A, 0, 0, 0, 0, 0, 0, 0, 0, 0), RiffChunk("ANMF", Join(new byte[16], Vp8)), RiffChunk("EXIF", Tiff(6, false)));
        var png = Join(PngSignature, Ihdr, Chunk("eXIf", Tiff(6, true)), Chunk("IDAT", 1, 2), Iend);
        foreach (var image in new[] { DirtyJpeg(6, bigEndian: true), png, frame })
        {
            for (var i = 0; i < image.Length; i++)
            {
                JobImage.Clean(image.AsSpan(0, i));
                foreach (byte value in new byte[] { 0x00, 0x01, 0x7F, 0xFF })
                {
                    var mutated = (byte[])image.Clone();
                    mutated[i] = value;
                    JobImage.Clean(mutated);
                }
            }
        }
    }
}
