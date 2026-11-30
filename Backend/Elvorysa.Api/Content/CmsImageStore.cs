using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;
using Elvorysa.Application.Catalog;
using Elvorysa.Application.Content;

namespace Elvorysa.Api.Content;

public sealed class CmsImageStore(IWebHostEnvironment env) : ICmsImageStore
{
    private const int MaxBytes = 2 * 1024 * 1024;
    private const int MaxDimension = 4096;

    public async Task<SavedCmsImage> SaveAsync(Guid id, byte[] bytes, CancellationToken ct)
    {
        var (extension, contentType, safe) = Validate(bytes);
        var root = Path.Combine(env.ContentRootPath, "App_Data", "uploads", "cms");
        Directory.CreateDirectory(root);
        var path = Path.Combine(root, id.ToString("N") + extension);
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await File.WriteAllBytesAsync(temp, safe, ct);
            File.Move(temp, path);
            return new(extension, contentType, safe.LongLength);
        }
        finally
        {
            if (File.Exists(temp))
                File.Delete(temp);
        }
    }

    private static CatalogException Invalid() =>
        new("Choose a valid PNG, JPG, or WebP image (maximum 2 MB, 4096 × 4096 pixels).");

    public static (string Extension, string ContentType, byte[] Bytes) Validate(byte[]? bytes)
    {
        if (bytes is null || bytes.Length == 0 || bytes.Length > MaxBytes)
            throw Invalid();

        byte[] pngSignature = [137, 80, 78, 71, 13, 10, 26, 10];
        if (bytes.Length >= 45 && bytes.AsSpan(0, 8).SequenceEqual(pngSignature))
            return (".png", "image/png", ValidatePng(bytes));

        if (bytes.Length >= 16 && bytes[0] == 0xFF && bytes[1] == 0xD8)
            return (".jpg", "image/jpeg", ValidateJpeg(bytes));

        if (bytes.Length >= 20 && bytes.AsSpan(0, 4).SequenceEqual("RIFF"u8) && bytes.AsSpan(8, 4).SequenceEqual("WEBP"u8))
            return (".webp", "image/webp", ValidateWebp(bytes));

        throw Invalid();
    }

    private static uint Crc(ReadOnlySpan<byte> data)
    {
        uint crc = 0xffffffff;
        foreach (var b in data)
        {
            crc ^= b;
            for (int i = 0; i < 8; i++)
                crc = (crc >> 1) ^ ((crc & 1) != 0 ? 0xedb88320u : 0u);
        }
        return ~crc;
    }

    // Accept only bounded, non-interlaced RGB/RGBA PNG; discard ancillary chunks.
    private static byte[] ValidatePng(byte[] png)
    {
        byte[] signature = [137, 80, 78, 71, 13, 10, 26, 10];
        using var clean = new MemoryStream();
        clean.Write(signature);
        using var compressed = new MemoryStream();
        int offset = 8, width = 0, height = 0, channels = 0;
        bool ended = false, header = false;

        while (offset <= png.Length - 12)
        {
            var len = BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(offset, 4));
            if (len > png.Length - offset - 12)
                throw Invalid();
            int n = (int)len;
            if (Crc(png.AsSpan(offset + 4, n + 4)) != BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(offset + 8 + n, 4)))
                throw Invalid();

            var kind = Encoding.ASCII.GetString(png, offset + 4, 4);
            var data = png.AsSpan(offset + 8, n);
            if (!header && kind != "IHDR")
                throw Invalid();

            if (kind == "IHDR")
            {
                if (header || n != 13)
                    throw Invalid();
                header = true;
                width = BinaryPrimitives.ReadInt32BigEndian(data);
                height = BinaryPrimitives.ReadInt32BigEndian(data[4..]);
                channels = data[9] switch { 2 => 3, 6 => 4, _ => 0 };
                if (width is < 1 or > MaxDimension || height is < 1 or > MaxDimension || channels == 0 || data[8] != 8 || data[10] != 0 || data[11] != 0 || data[12] != 0)
                    throw Invalid();
            }
            else if (kind == "IDAT")
            {
                if (n == 0)
                    throw Invalid();
                compressed.Write(data);
            }
            else if (kind == "IEND")
            {
                if (n != 0 || offset + n + 12 != png.Length)
                    throw Invalid();
                ended = true;
            }
            else if ((png[offset + 4] & 32) == 0)
            {
                throw Invalid();
            }

            if (kind is "IHDR" or "IDAT" or "IEND")
                clean.Write(png, offset, n + 12);
            offset += n + 12;
            if (ended)
                break;
        }

        if (!ended || compressed.Length == 0)
            throw Invalid();

        try
        {
            compressed.Position = 0;
            using var z = new ZLibStream(compressed, CompressionMode.Decompress);
            var row = new byte[width * channels + 1];
            for (int i = 0; i < height; i++)
            {
                z.ReadExactly(row);
                if (row[0] > 4)
                    throw Invalid();
            }
            if (z.ReadByte() != -1)
                throw Invalid();
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException)
        {
            throw Invalid();
        }

        return clean.ToArray();
    }

    private static byte[] ValidateJpeg(byte[] jpeg)
    {
        int offset = 2, width = 0, height = 0;
        bool hasFrame = false, hasScan = false, ended = false;

        while (offset < jpeg.Length)
        {
            if (jpeg[offset] != 0xFF)
                throw Invalid();
            while (offset < jpeg.Length && jpeg[offset] == 0xFF)
                offset++;
            if (offset >= jpeg.Length)
                throw Invalid();

            byte marker = jpeg[offset++];
            if (marker == 0x00)
                throw Invalid();
            if (marker == 0xD9)
            {
                ended = true;
                break;
            }
            if (marker is >= 0xD0 and <= 0xD7 or 0x01)
                continue;

            if (offset + 2 > jpeg.Length)
                throw Invalid();
            int segmentLength = BinaryPrimitives.ReadUInt16BigEndian(jpeg.AsSpan(offset, 2));
            if (segmentLength < 2 || offset + segmentLength > jpeg.Length)
                throw Invalid();

            if (marker is 0xC0 or 0xC1 or 0xC2 or 0xC3 or 0xC5 or 0xC6 or 0xC7 or 0xC9 or 0xCA or 0xCB or 0xCD or 0xCE or 0xCF)
            {
                if (segmentLength < 8)
                    throw Invalid();
                int precision = jpeg[offset + 2];
                height = BinaryPrimitives.ReadUInt16BigEndian(jpeg.AsSpan(offset + 3, 2));
                width = BinaryPrimitives.ReadUInt16BigEndian(jpeg.AsSpan(offset + 5, 2));
                int components = jpeg[offset + 7];
                if (precision is not (8 or 12) || width is < 1 or > MaxDimension || height is < 1 or > MaxDimension || components is not (1 or 3 or 4))
                    throw Invalid();
                hasFrame = true;
            }

            if (marker == 0xDA)
            {
                if (!hasFrame)
                    throw Invalid();
                hasScan = true;
                offset += segmentLength;
                while (offset < jpeg.Length)
                {
                    if (jpeg[offset] != 0xFF)
                    {
                        offset++;
                        continue;
                    }
                    int markerPos = offset;
                    while (markerPos < jpeg.Length && jpeg[markerPos] == 0xFF)
                        markerPos++;
                    if (markerPos >= jpeg.Length)
                        throw Invalid();
                    byte next = jpeg[markerPos];
                    if (next == 0x00 || next is >= 0xD0 and <= 0xD7)
                    {
                        offset = markerPos + 1;
                        continue;
                    }
                    offset = markerPos - 1;
                    break;
                }
                continue;
            }

            offset += segmentLength;
        }

        if (!hasFrame || !hasScan || !ended || offset != jpeg.Length)
            throw Invalid();

        return jpeg;
    }

    private static byte[] ValidateWebp(byte[] webp)
    {
        uint riffSize = BinaryPrimitives.ReadUInt32LittleEndian(webp.AsSpan(4, 4));
        if (riffSize < 12 || riffSize + 8L != webp.Length)
            throw Invalid();

        int offset = 12, width = 0, height = 0;
        bool hasDimensions = false;

        while (offset <= webp.Length - 8)
        {
            var fourCc = Encoding.ASCII.GetString(webp, offset, 4);
            uint chunkSize = BinaryPrimitives.ReadUInt32LittleEndian(webp.AsSpan(offset + 4, 4));
            if (chunkSize > webp.Length - offset - 8)
                throw Invalid();

            var data = webp.AsSpan(offset + 8, (int)chunkSize);
            if (!hasDimensions)
            {
                if (fourCc == "VP8 " && data.Length >= 10 && (data[0] & 1) == 0 && data[3] == 0x9D && data[4] == 0x01 && data[5] == 0x2A)
                {
                    width = BinaryPrimitives.ReadUInt16LittleEndian(data.Slice(6, 2)) & 0x3FFF;
                    height = BinaryPrimitives.ReadUInt16LittleEndian(data.Slice(8, 2)) & 0x3FFF;
                    hasDimensions = true;
                }
                else if (fourCc == "VP8L" && data.Length >= 5 && data[0] == 0x2F)
                {
                    uint bits = BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(1, 4));
                    width = (int)((bits & 0x3FFF) + 1);
                    height = (int)(((bits >> 14) & 0x3FFF) + 1);
                    hasDimensions = true;
                }
                else if (fourCc == "VP8X" && data.Length >= 10)
                {
                    width = 1 + (data[4] | (data[5] << 8) | (data[6] << 16));
                    height = 1 + (data[7] | (data[8] << 8) | (data[9] << 16));
                    hasDimensions = true;
                }
            }

            long paddedSize = (long)chunkSize + (chunkSize & 1);
            if (offset + 8L + paddedSize > webp.Length)
                throw Invalid();
            offset += 8 + (int)paddedSize;
        }

        if (!hasDimensions || width is < 1 or > MaxDimension || height is < 1 or > MaxDimension || offset != webp.Length)
            throw Invalid();

        return webp;
    }
}
