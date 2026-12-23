using System.Buffers.Binary;
using System.Text;

namespace ATS.Recruitment.Domain;

/// <summary>Anh cua tin tuyen dung: PNG, JPEG, WebP, toi da <see cref="MaxBytes"/>.</summary>
public static class JobImage
{
    public const int MaxBytes = 2 * 1024 * 1024;

    // Chunk duoc giu va do dai dac ta quy dinh (null = thay doi). Sai do dai → tu choi: byte thua la cho
    // du lieu an di theo anh.
    private static readonly Dictionary<string, int?> PngKept = new(StringComparer.Ordinal)
    {
        ["IHDR"] = 13,
        ["IEND"] = 0,
        ["gAMA"] = 4,
        ["cHRM"] = 32,
        ["sRGB"] = 1,
        ["pHYs"] = 9,
        ["cICP"] = 4,
        ["mDCv"] = 24,
        ["cLLi"] = 8,
        ["acTL"] = 8,
        ["fcTL"] = 26,
        ["PLTE"] = null,
        ["IDAT"] = null,
        ["tRNS"] = null,
        ["iCCP"] = null,
        ["sBIT"] = null,
        ["bKGD"] = null,
        ["fdAT"] = null,
    };

    private static ReadOnlySpan<byte> PngSignature => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    /// <summary>
    /// Loai anh ("png" | "jpg" | "webp", suy tu NOI DUNG) va ban da bo metadata.
    /// Null = khong phai anh duoc nhan hoac hong cau truc.
    /// </summary>
    /// <remarks>
    /// Chi giu phan can de ve anh (danh sach CHO PHEP), nen EXIF, XMP, IPTC, comment, thumbnail nhung va du lieu
    /// noi sau anh deu mat. Rieng huong xoay duoc ghi lai trong mot khoi EXIF chi co the Orientation, de anh
    /// hien thi nhu truoc. Ho so mau ICC duoc giu de mau khong doi.
    /// shortcut: kiem khung file (va CRC cua PNG), khong giai ma diem anh — anh hong du lieu nen van lot;
    /// them thu vien anh khi can ma hoa lai.
    /// </remarks>
    public static (string Type, byte[] Content)? Clean(ReadOnlySpan<byte> content)
    {
        var (type, cleaned) = content switch
        {
            _ when content.StartsWith(PngSignature) => ("png", CleanPng(content)),
            [0xFF, 0xD8, 0xFF, ..] => ("jpg", CleanJpeg(content)),
            _ when content.Length >= 12 && content.StartsWith("RIFF"u8) && content[8..12].SequenceEqual("WEBP"u8)
                => ("webp", CleanWebP(content)),
            _ => (string.Empty, null),
        };
        return cleaned is null ? null : (type, cleaned);
    }

    public static string ContentType(string path) => Path.GetExtension(path) switch
    {
        ".png" => "image/png",
        ".webp" => "image/webp",
        _ => "image/jpeg",
    };

    // ---- JPEG: chuoi segment FF xx [do dai] ..., sau SOS la du lieu nen ---------------------------------

    private static byte[]? CleanJpeg(ReadOnlySpan<byte> data)
    {
        byte[] jfif = [];
        using var body = new MemoryStream(data.Length);
        ushort orientation = 1;
        var hasFrame = false;
        var hasScan = false;
        var i = 2;
        while (true)
        {
            if (i + 1 >= data.Length || data[i] != 0xFF)
            {
                return null;
            }

            var marker = data[i + 1];
            if (marker == 0xFF)
            {
                i++; // byte dem truoc marker
                continue;
            }

            if (marker == 0xD9)
            {
                break; // het anh: moi thu phia sau (anh phu, video, trailer co GPS) bi bo
            }

            // TEM, RSTn, SOI lan hai khong duoc dung o day.
            if (marker < 0xC0 || marker is >= 0xD0 and <= 0xD8 || i + 4 > data.Length)
            {
                return null;
            }

            int length = BinaryPrimitives.ReadUInt16BigEndian(data[(i + 2)..]);
            if (length < 2 || i + 2 + length > data.Length)
            {
                return null;
            }

            var segment = data.Slice(i, 2 + length);
            var payload = segment[4..];
            i += segment.Length;

            if (marker == 0xE0 && payload.Length >= 14 && payload.StartsWith("JFIF\0"u8))
            {
                jfif = [0xFF, 0xE0, 0, 16, .. payload[..12], 0, 0]; // 0x0: bo thumbnail
            }
            else if (marker == 0xE1 && payload.StartsWith("Exif\0\0"u8))
            {
                orientation = ReadOrientation(payload[6..]);
            }
            else if (marker == 0xE2 && payload.StartsWith("ICC_PROFILE\0"u8))
            {
                body.Write(segment);
            }
            else if (marker == 0xEE && payload.Length >= 12 && payload.StartsWith("Adobe"u8))
            {
                body.Write([0xFF, 0xEE, 0, 14]); // can de giai dung mau CMYK / RGB
                body.Write(payload[..12]);
            }
            else if (marker is (>= 0xC0 and <= 0xCF and not 0xC8) or (>= 0xDA and <= 0xDF))
            {
                body.Write(segment);
                hasFrame |= marker is <= 0xCF and not 0xC4 and not 0xCC;
                if (marker == 0xDA)
                {
                    var end = ScanEnd(data, i);
                    if (end < 0)
                    {
                        return null; // bi cat cut
                    }

                    hasScan = true;
                    body.Write(data[i..end]);
                    i = end;
                }
            }

            // Con lai (APPn khac, XMP, IPTC, COM, JPGn) bo.
        }

        if (!hasFrame || !hasScan)
        {
            return null;
        }

        byte[] exif = orientation == 1 ? [] : [0xFF, 0xE1, 0, 34, .. "Exif\0\0"u8, .. OrientationTiff(orientation)];
        return [0xFF, 0xD8, .. jfif, .. exif, .. body.ToArray(), 0xFF, 0xD9];
    }

    /// <summary>Vi tri marker dau tien sau du lieu nen (bo qua FF00 va RSTn); -1 = khong co.</summary>
    private static int ScanEnd(ReadOnlySpan<byte> data, int i)
    {
        for (; i + 1 < data.Length; i++)
        {
            if (data[i] == 0xFF && data[i + 1] is not (0x00 or 0xFF or (>= 0xD0 and <= 0xD7)))
            {
                return i;
            }
        }

        return -1;
    }

    // ---- PNG: chu ky + chuoi chunk [dai][ten][du lieu][CRC] ----------------------------------------------

    private static byte[]? CleanPng(ReadOnlySpan<byte> data)
    {
        using var kept = new MemoryStream(data.Length);
        kept.Write(PngSignature);
        ushort orientation = 1;
        var first = true;
        var hasData = false;
        var i = PngSignature.Length;
        while (i + 12 <= data.Length)
        {
            var length = BinaryPrimitives.ReadUInt32BigEndian(data[i..]);
            if (length > data.Length - i - 12)
            {
                return null;
            }

            var chunk = data.Slice(i, 12 + (int)length);
            var payload = chunk[8..^4];
            var name = Encoding.Latin1.GetString(chunk.Slice(4, 4));
            var keep = PngKept.TryGetValue(name, out var fixedLength);
            if (Crc32(chunk[4..^4]) != BinaryPrimitives.ReadUInt32BigEndian(chunk[^4..])
                || (name == "IHDR") != first
                || (fixedLength is { } expected && length != expected))
            {
                return null;
            }

            first = false;
            i += chunk.Length;
            if (keep)
            {
                kept.Write(chunk);
                hasData |= name == "IDAT";
            }
            else if (name == "eXIf")
            {
                orientation = ReadOrientation(payload);
            }
            else if (char.IsAsciiLetterUpper(name[0]))
            {
                return null; // chunk bat buoc ma khong biet: bo di thi anh sai
            }

            if (name == "IEND")
            {
                if (!hasData)
                {
                    return null;
                }

                var bytes = kept.ToArray();
                const int afterHeader = 8 + 25; // chu ky + IHDR
                byte[] exif = orientation == 1 ? [] : PngChunk("eXIf"u8, OrientationTiff(orientation));
                return [.. bytes.AsSpan(0, afterHeader), .. exif, .. bytes.AsSpan(afterHeader)];
            }
        }

        return null; // thieu IEND
    }

    private static byte[] PngChunk(ReadOnlySpan<byte> name, ReadOnlySpan<byte> data)
    {
        var chunk = new byte[12 + data.Length];
        BinaryPrimitives.WriteUInt32BigEndian(chunk, (uint)data.Length);
        name.CopyTo(chunk.AsSpan(4));
        data.CopyTo(chunk.AsSpan(8));
        BinaryPrimitives.WriteUInt32BigEndian(chunk.AsSpan(8 + data.Length), Crc32(chunk.AsSpan(4, 4 + data.Length)));
        return chunk;
    }

    private static uint Crc32(ReadOnlySpan<byte> data)
    {
        var crc = uint.MaxValue;
        foreach (var value in data)
        {
            crc ^= value;
            for (var bit = 0; bit < 8; bit++)
            {
                crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320u : crc >> 1;
            }
        }

        return ~crc;
    }

    // ---- WebP: RIFF [dai] WEBP + chuoi chunk [ten][dai][du lieu][dem cho chan] ---------------------------

    private static byte[]? CleanWebP(ReadOnlySpan<byte> data)
    {
        var size = BinaryPrimitives.ReadUInt32LittleEndian(data[4..]);
        if (size < 4 || size > data.Length - 8)
        {
            return null;
        }

        using var kept = new MemoryStream(data.Length);
        ushort orientation = 1;
        if (!CopyWebPChunks(data[12..(8 + (int)size)], kept, inFrame: false, ref orientation))
        {
            return null;
        }

        var body = kept.ToArray();
        byte[] exif = [];
        if (body.AsSpan().StartsWith("VP8X"u8))
        {
            body[8] &= unchecked((byte)~0x0C); // tat co EXIF + XMP
            if (orientation != 1)
            {
                body[8] |= 0x08;
                exif = [.. "EXIF"u8, 26, 0, 0, 0, .. OrientationTiff(orientation)];
            }
        }

        var length = new byte[4];
        BinaryPrimitives.WriteUInt32LittleEndian(length, (uint)(4 + body.Length + exif.Length));
        return [.. "RIFF"u8, .. length, .. "WEBP"u8, .. body, .. exif];
    }

    /// <summary>Chep cac chunk anh sang <paramref name="output"/>. False = khung hong hoac khong co du lieu anh.</summary>
    private static bool CopyWebPChunks(ReadOnlySpan<byte> data, MemoryStream output, bool inFrame, ref ushort orientation)
    {
        var hasImage = false;
        var i = 0;
        while (i < data.Length)
        {
            if (i + 8 > data.Length)
            {
                return false;
            }

            var size = BinaryPrimitives.ReadUInt32LittleEndian(data[(i + 4)..]);
            if (size > data.Length - i - 8 || i + 8 + (int)size + (int)(size & 1) > data.Length)
            {
                return false;
            }

            var chunk = data.Slice(i, 8 + (int)size + (int)(size & 1));
            var payload = chunk.Slice(8, (int)size);
            var name = Encoding.Latin1.GetString(chunk[..4]);
            switch (name)
            {
                case "VP8 " when payload.Length >= 10 && payload[3..6].SequenceEqual((ReadOnlySpan<byte>)[0x9D, 0x01, 0x2A]):
                case "VP8L" when payload is [0x2F, _, _, _, _, ..]:
                    hasImage = true;
                    output.Write(chunk);
                    break;
                case "VP8 " or "VP8L":
                    return false;
                case "VP8X" when i != 0 || inFrame || size != 10:
                case "ANIM" when size != 6:
                    return false;
                case "VP8X" or "ALPH" or "ICCP" or "ANIM":
                    output.Write(chunk);
                    break;
                case "ANMF" when !inFrame:
                    // Khung anh dong: 16 byte dau khung roi lai la cac chunk — loc y het.
                    if (size < 16)
                    {
                        return false;
                    }

                    using (var frame = new MemoryStream())
                    {
                        frame.Write(payload[..16]);
                        if (!CopyWebPChunks(payload[16..], frame, inFrame: true, ref orientation))
                        {
                            return false;
                        }

                        var header = chunk[..8].ToArray();
                        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(4), (uint)frame.Length);
                        output.Write(header);
                        output.Write(frame.ToArray()); // cac chunk con da dem chan nen do dai khung chan
                    }

                    hasImage = true;
                    break;
                case "EXIF" when !inFrame:
                    orientation = ReadOrientation(payload.StartsWith("Exif\0\0"u8) ? payload[6..] : payload);
                    break;
                default:
                    break; // XMP va chunk la: bo
            }

            i += chunk.Length;
        }

        return hasImage;
    }

    // ---- Huong xoay --------------------------------------------------------------------------------------

    /// <summary>The Orientation (0x0112) trong khoi TIFF cua EXIF; 1 (khong xoay) khi thieu hoac khong doc duoc.</summary>
    private static ushort ReadOrientation(ReadOnlySpan<byte> tiff)
    {
        if (tiff.Length < 8 || !(tiff.StartsWith("MM"u8) || tiff.StartsWith("II"u8)))
        {
            return 1;
        }

        var big = tiff[0] == 'M';
        var ifd = big ? BinaryPrimitives.ReadUInt32BigEndian(tiff[4..]) : BinaryPrimitives.ReadUInt32LittleEndian(tiff[4..]);
        if (ifd > tiff.Length - 2)
        {
            return 1;
        }

        var count = ReadUInt16(tiff[(int)ifd..], big);
        for (var entry = 0; entry < count; entry++)
        {
            var at = (int)ifd + 2 + (entry * 12);
            if (at + 12 > tiff.Length)
            {
                break;
            }

            if (ReadUInt16(tiff[at..], big) == 0x0112)
            {
                var value = ReadUInt16(tiff[(at + 8)..], big);
                return value is >= 1 and <= 8 ? value : (ushort)1;
            }
        }

        return 1;
    }

    private static ushort ReadUInt16(ReadOnlySpan<byte> data, bool bigEndian)
        => bigEndian ? BinaryPrimitives.ReadUInt16BigEndian(data) : BinaryPrimitives.ReadUInt16LittleEndian(data);

    /// <summary>Khoi TIFF nho nhat chi co the Orientation.</summary>
    private static byte[] OrientationTiff(ushort orientation) =>
    [
        (byte)'M', (byte)'M', 0, 42, 0, 0, 0, 8,
        0, 1,
        0x01, 0x12, 0, 3, 0, 0, 0, 1, 0, (byte)orientation, 0, 0,
        0, 0, 0, 0,
    ];
}
