using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;
using Elvorysa.Api.Content;
using Elvorysa.Application.Catalog;
using Xunit;

namespace Elvorysa.IntegrationTests;

public sealed class CmsImageValidationTests
{
    [Fact]
    public void AcceptsValidPngAndStripsMetadata()
    {
        var png = BuildPng(withMetadata: true);
        var (ext, mime, sanitized) = CmsImageStore.Validate(png);

        Assert.Equal(".png", ext);
        Assert.Equal("image/png", mime);
        Assert.True(sanitized.Length < png.Length);
        Assert.Equal(sanitized, CmsImageStore.Validate(sanitized).Bytes);
    }

    [Fact]
    public void AcceptsValidJpeg()
    {
        var jpeg = BuildJpeg(width: 1200, height: 600);
        var (ext, mime, validated) = CmsImageStore.Validate(jpeg);

        Assert.Equal(".jpg", ext);
        Assert.Equal("image/jpeg", mime);
        Assert.Equal(jpeg, validated);
    }

    [Fact]
    public void AcceptsValidWebpLosslessAndLossyHeaders()
    {
        var lossless = BuildLosslessWebp(width: 800, height: 600);
        var (extL, mimeL, bytesL) = CmsImageStore.Validate(lossless);
        Assert.Equal(".webp", extL);
        Assert.Equal("image/webp", mimeL);
        Assert.Equal(lossless, bytesL);

        var lossy = BuildLossyWebp(width: 1280, height: 720);
        var (ext, mime, bytes) = CmsImageStore.Validate(lossy);
        Assert.Equal(".webp", ext);
        Assert.Equal("image/webp", mime);
        Assert.Equal(lossy, bytes);
    }

    [Fact]
    public void RejectsNonImageAndEmptyInputs()
    {
        Assert.Throws<CatalogException>(() => CmsImageStore.Validate(null));
        Assert.Throws<CatalogException>(() => CmsImageStore.Validate([]));
        Assert.Throws<CatalogException>(() => CmsImageStore.Validate(Encoding.UTF8.GetBytes("<svg/>")));
    }

    [Fact]
    public void RejectsCorruptTrailingOrOversizedImages()
    {
        var corruptJpeg = BuildJpeg(width: 400, height: 300).Concat(new byte[] { 0x00 }).ToArray();
        Assert.Throws<CatalogException>(() => CmsImageStore.Validate(corruptJpeg));

        var hugeJpeg = BuildJpeg(width: 5000, height: 100);
        Assert.Throws<CatalogException>(() => CmsImageStore.Validate(hugeJpeg));

        var hugeWebp = BuildLosslessWebp(width: 5000, height: 100);
        Assert.Throws<CatalogException>(() => CmsImageStore.Validate(hugeWebp));

        var truncatedWebp = BuildLosslessWebp(width: 100, height: 100)[..^2];
        Assert.Throws<CatalogException>(() => CmsImageStore.Validate(truncatedWebp));
    }

    internal static byte[] BuildPng(bool withMetadata)
    {
        using var output = new MemoryStream();
        output.Write([137, 80, 78, 71, 13, 10, 26, 10]);

        var header = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header, 1);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), 1);
        header[8] = 8;
        header[9] = 2;
        WritePngChunk(output, "IHDR", header);

        if (withMetadata)
            WritePngChunk(output, "tEXt", Encoding.ASCII.GetBytes("Comment\0sample"));

        using var data = new MemoryStream();
        using (var zip = new ZLibStream(data, CompressionMode.Compress, true))
            zip.Write([0, 255, 255, 255]);
        WritePngChunk(output, "IDAT", data.ToArray());
        WritePngChunk(output, "IEND", []);
        return output.ToArray();
    }

    private static void WritePngChunk(Stream output, string kind, byte[] data)
    {
        Span<byte> size = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(size, data.Length);
        output.Write(size);
        var body = Encoding.ASCII.GetBytes(kind).Concat(data).ToArray();
        output.Write(body);
        uint crc = 0xffffffff;
        foreach (var b in body)
        {
            crc ^= b;
            for (int i = 0; i < 8; i++)
                crc = (crc >> 1) ^ ((crc & 1) != 0 ? 0xedb88320u : 0u);
        }
        BinaryPrimitives.WriteUInt32BigEndian(size, ~crc);
        output.Write(size);
    }

    private static byte[] BuildJpeg(int width, int height)
    {
        using var ms = new MemoryStream();
        // SOI
        ms.Write([0xFF, 0xD8]);
        // SOF0: length=17 (3 components), precision=8, height, width, 3 components
        ms.Write([0xFF, 0xC0, 0x00, 0x11, 0x08]);
        Span<byte> dims = stackalloc byte[4];
        BinaryPrimitives.WriteUInt16BigEndian(dims, (ushort)height);
        BinaryPrimitives.WriteUInt16BigEndian(dims[2..], (ushort)width);
        ms.Write(dims);
        ms.Write([0x03, 0x01, 0x11, 0x00, 0x02, 0x11, 0x01, 0x03, 0x11, 0x01]);
        // SOS: length=12, 3 components
        ms.Write([0xFF, 0xDA, 0x00, 0x0C, 0x03, 0x01, 0x00, 0x02, 0x11, 0x03, 0x11, 0x00, 0x3F, 0x00]);
        // Minimal stuffed entropy byte + EOI
        ms.Write([0x12, 0xFF, 0x00, 0x34, 0xFF, 0xD9]);
        return ms.ToArray();
    }

    private static byte[] BuildLosslessWebp(int width, int height)
    {
        var payload = new byte[6];
        payload[0] = 0x2F;
        uint packed = (uint)((width - 1) | ((height - 1) << 14));
        BinaryPrimitives.WriteUInt32LittleEndian(payload.AsSpan(1, 4), packed);
        payload[5] = 0x00;
        return WrapRiffWebp("VP8L", payload);
    }

    private static byte[] BuildLossyWebp(int width, int height)
    {
        var payload = new byte[10];
        payload[0] = 0x00; // keyframe
        payload[3] = 0x9D;
        payload[4] = 0x01;
        payload[5] = 0x2A;
        BinaryPrimitives.WriteUInt16LittleEndian(payload.AsSpan(6, 2), (ushort)width);
        BinaryPrimitives.WriteUInt16LittleEndian(payload.AsSpan(8, 2), (ushort)height);
        return WrapRiffWebp("VP8 ", payload);
    }

    private static byte[] WrapRiffWebp(string chunkId, byte[] payload)
    {
        int padded = payload.Length + (payload.Length & 1);
        var bytes = new byte[12 + 8 + padded];
        Encoding.ASCII.GetBytes("RIFF", bytes.AsSpan(0, 4));
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(4, 4), (uint)(4 + 8 + padded));
        Encoding.ASCII.GetBytes("WEBP", bytes.AsSpan(8, 4));
        Encoding.ASCII.GetBytes(chunkId, bytes.AsSpan(12, 4));
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(16, 4), (uint)payload.Length);
        payload.CopyTo(bytes, 20);
        return bytes;
    }
}
