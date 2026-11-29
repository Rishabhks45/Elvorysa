using System.Buffers.Binary;
using System.IO.Compression;
using Elvorysa.Application.Auth;
using Elvorysa.Application.Catalog;
namespace Elvorysa.Api.Account;

public sealed class AvatarStore(IWebHostEnvironment env) : ICustomerAvatarStore
{
    private string PathFor(Guid actor)=>Path.Combine(env.ContentRootPath,"App_Data","uploads","profiles",actor.ToString("N")+".png");
    public bool Exists(Guid actor)=>File.Exists(PathFor(actor));
    public async Task<byte[]?> Read(Guid actor,CancellationToken ct)
    {try{return await File.ReadAllBytesAsync(PathFor(actor),ct);}catch(FileNotFoundException){return null;}catch(DirectoryNotFoundException){return null;}}
    public async Task Save(Guid actor,byte[]? png,CancellationToken ct)
    {
        var safe=Validate(png);var path=PathFor(actor);Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{await File.WriteAllBytesAsync(temp,safe,ct);File.Move(temp,path,true);}finally{if(File.Exists(temp))File.Delete(temp);}
    }
    public void Remove(Guid actor)=>File.Delete(PathFor(actor));
    private static uint Crc(ReadOnlySpan<byte> data){uint crc=0xffffffff;foreach(var b in data){crc^=b;for(int i=0;i<8;i++)crc=(crc>>1)^((crc&1)!=0?0xedb88320u:0u);}return ~crc;}
    // Accept only bounded, non-interlaced RGB/RGBA PNG; discard ancillary chunks.
    public static byte[] Validate(byte[]? png)
    {
        static CatalogException Invalid()=>new("Choose a valid PNG profile image (maximum 1 MB, 512 × 512 pixels).");
        byte[] signature=[137,80,78,71,13,10,26,10];
        if(png is null||png.Length<45||png.Length>1024*1024||!png.AsSpan(0,8).SequenceEqual(signature))throw Invalid();
        using var clean=new MemoryStream();clean.Write(signature);using var compressed=new MemoryStream();
        int offset=8,width=0,height=0,channels=0;bool ended=false,header=false;
        while(offset<=png.Length-12)
        {
            var len=BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(offset,4));
            if(len>png.Length-offset-12)throw Invalid();
            int n=(int)len;if(Crc(png.AsSpan(offset+4,n+4))!=BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(offset+8+n,4)))throw Invalid();var kind=System.Text.Encoding.ASCII.GetString(png,offset+4,4);var data=png.AsSpan(offset+8,n);
            if(!header&&kind!="IHDR")throw Invalid();
            if(kind=="IHDR")
            {
                if(header||n!=13)throw Invalid();header=true;width=BinaryPrimitives.ReadInt32BigEndian(data);height=BinaryPrimitives.ReadInt32BigEndian(data[4..]);
                channels=data[9] switch{2=>3,6=>4,_=>0};
                if(width is <1 or >512||height is <1 or >512||channels==0||data[8]!=8||data[10]!=0||data[11]!=0||data[12]!=0)throw Invalid();
            }
            else if(kind=="IDAT"){if(n==0)throw Invalid();compressed.Write(data);}
            else if(kind=="IEND"){if(n!=0||offset+n+12!=png.Length)throw Invalid();ended=true;}
            else if((png[offset+4]&32)==0)throw Invalid();
            if(kind is "IHDR" or "IDAT" or "IEND")clean.Write(png,offset,n+12);
            offset+=n+12;if(ended)break;
        }
        if(!ended||compressed.Length==0)throw Invalid();
        try
        {
            compressed.Position=0;using var z=new ZLibStream(compressed,CompressionMode.Decompress);
            var row=new byte[width*channels+1];
            for(int i=0;i<height;i++){z.ReadExactly(row);if(row[0]>4)throw Invalid();}
            if(z.ReadByte()!=-1)throw Invalid();
        }
        catch(Exception ex) when(ex is IOException or InvalidDataException){throw Invalid();}
        return clean.ToArray();
    }
}
