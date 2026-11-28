using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;
using Elvorysa.Api.Account;
using Elvorysa.Application.Catalog;
using Xunit;
namespace Elvorysa.IntegrationTests;
public sealed class AvatarValidationTests
{
    [Fact] public void RejectsNonPng()=>Assert.Throws<CatalogException>(()=>AvatarStore.Validate(Encoding.UTF8.GetBytes("<svg/>")));
    [Fact] public void RejectsCorruptedPng(){var png=Image();png[29]^=1;Assert.Throws<CatalogException>(()=>AvatarStore.Validate(png));}
    [Fact] public void RemovesAncillaryMetadata(){var png=Image();var sanitized=AvatarStore.Validate(png);Assert.True(sanitized.Length<png.Length);Assert.Equal(sanitized,AvatarStore.Validate(sanitized));}
    private static byte[] Image()
    {
        using var output=new MemoryStream();output.Write(new byte[]{137,80,78,71,13,10,26,10});
        var header=new byte[13];BinaryPrimitives.WriteInt32BigEndian(header,1);BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4),1);header[8]=8;header[9]=2;
        Chunk(output,"IHDR",header);Chunk(output,"tEXt",Encoding.ASCII.GetBytes("Comment\0sample"));
        using var data=new MemoryStream();using(var zip=new ZLibStream(data,CompressionMode.Compress,true))zip.Write(new byte[]{0,255,255,255});
        Chunk(output,"IDAT",data.ToArray());Chunk(output,"IEND",[]);return output.ToArray();
    }
    private static void Chunk(Stream output,string kind,byte[] data)
    {Span<byte> size=stackalloc byte[4];BinaryPrimitives.WriteInt32BigEndian(size,data.Length);output.Write(size);var body=Encoding.ASCII.GetBytes(kind).Concat(data).ToArray();output.Write(body);uint crc=0xffffffff;foreach(var b in body){crc^=b;for(int i=0;i<8;i++)crc=(crc>>1)^((crc&1)!=0?0xedb88320u:0u);}BinaryPrimitives.WriteUInt32BigEndian(size,~crc);output.Write(size);}
}
