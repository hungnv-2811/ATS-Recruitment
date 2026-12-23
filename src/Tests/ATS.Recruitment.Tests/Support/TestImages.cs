using System.Buffers.Binary;

namespace ATS.Recruitment.Tests.Support;

/// <summary>Khung file anh toi thieu (dung cau truc, khong can giai ma duoc) de thu loc metadata.</summary>
internal static class TestImages
{
    public static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    /// <summary>Hang so theo dac ta PNG — CRC nay khong do test tu tinh.</summary>
    public static readonly byte[] Iend = [0, 0, 0, 0, (byte)'I', (byte)'E', (byte)'N', (byte)'D', 0xAE, 0x42, 0x60, 0x82];

    public static byte[] Join(params byte[][] parts) => parts.SelectMany(p => p).ToArray();

    // ---- PNG ----

    public static byte[] Chunk(string name, params byte[] data)
    {
        var chunk = new byte[12 + data.Length];
        BinaryPrimitives.WriteUInt32BigEndian(chunk, (uint)data.Length);
        System.Text.Encoding.ASCII.GetBytes(name, chunk.AsSpan(4));
        data.CopyTo(chunk, 8);
        var crc = uint.MaxValue;
        foreach (var value in chunk.AsSpan(4, 4 + data.Length))
        {
            crc ^= value;
            for (var bit = 0; bit < 8; bit++)
            {
                crc = (crc >> 1) ^ (0xEDB88320u * (crc & 1));
            }
        }

        BinaryPrimitives.WriteUInt32BigEndian(chunk.AsSpan(8 + data.Length), ~crc);
        return chunk;
    }

    public static byte[] Ihdr => Chunk("IHDR", 0, 0, 0, 1, 0, 0, 0, 1, 8, 2, 0, 0, 0);

    /// <summary>PNG dung <paramref name="size"/> byte (don vao IDAT).</summary>
    public static byte[] Png(int size = 64) => Join(PngSignature, Ihdr, Chunk("IDAT", new byte[size - 57]), Iend);

    // ---- JPEG ----

    public static byte[] Segment(byte marker, params byte[] payload)
        => [0xFF, marker, (byte)((payload.Length + 2) >> 8), (byte)(payload.Length + 2), .. payload];

    public static byte[] Sof => Segment(0xC0, 8, 0, 1, 0, 1, 1, 1, 0x11, 0);

    public static byte[] Sos => Segment(0xDA, 1, 1, 0, 0, 63, 0);

    public static byte[] Jpeg() => Join([0xFF, 0xD8], Sof, Sos, [0x12, 0x34], [0xFF, 0xD9]);

    // ---- WebP ----

    public static byte[] RiffChunk(string name, params byte[] data)
    {
        var chunk = new byte[8 + data.Length + (data.Length & 1)];
        System.Text.Encoding.ASCII.GetBytes(name, chunk);
        BinaryPrimitives.WriteUInt32LittleEndian(chunk.AsSpan(4), (uint)data.Length);
        data.CopyTo(chunk, 8);
        return chunk;
    }

    public static byte[] Riff(params byte[][] chunks)
    {
        var body = Join(chunks);
        var size = new byte[4];
        BinaryPrimitives.WriteUInt32LittleEndian(size, (uint)(body.Length + 4));
        return [.. "RIFF"u8, .. size, .. "WEBP"u8, .. body];
    }

    public static byte[] Vp8 => RiffChunk("VP8 ", 0x30, 0x01, 0x00, 0x9D, 0x01, 0x2A, 1, 0, 1, 0, 0x22);

    public static byte[] WebP() => Riff(Vp8);

    // ---- EXIF ----

    /// <summary>TIFF little-endian hoac big-endian: the Orientation + chuoi "bi mat" (dong vai GPS).</summary>
    public static byte[] Tiff(ushort orientation, bool bigEndian, string secret = "GPS-SECRET")
    {
        byte[] header = bigEndian
            ? [(byte)'M', (byte)'M', 0, 42, 0, 0, 0, 8, 0, 1, 0x01, 0x12, 0, 3, 0, 0, 0, 1, 0, (byte)orientation, 0, 0]
            : [(byte)'I', (byte)'I', 42, 0, 8, 0, 0, 0, 1, 0, 0x12, 0x01, 3, 0, 1, 0, 0, 0, (byte)orientation, 0, 0, 0];
        return [.. header, 0, 0, 0, 0, .. System.Text.Encoding.ASCII.GetBytes(secret)];
    }
}
