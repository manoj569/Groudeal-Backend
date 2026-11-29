using System.Buffers.Binary;
using System.IO.Compression;
using GroupBuy.Domain;
using GroupBuy.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace GroupBuy.UnitTests;

public class First10ImageTests
{
    private sealed class EnvironmentStub(string name) : IHostEnvironment
    {
        public string EnvironmentName {get;set;}=name;
        public string ApplicationName {get;set;}="image-test";
        public string ContentRootPath {get;set;}=Path.GetTempPath();
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider {get;set;}=new Microsoft.Extensions.FileProviders.NullFileProvider();
    }
    [Fact] public void First10_production_image_store_fails_closed_without_provider()
    {
        var config=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{["Media:Enabled"]="true"}).Build();
        Assert.False(new DevelopmentImageStore(new EnvironmentStub("Production"),config).Available);
        config["Operations:ReadOnlyVerificationMode"]="true";Assert.False(new DevelopmentImageStore(new EnvironmentStub("Development"),config).Available);
    }
    [Fact] public async Task First10_path_traversal_is_rejected_before_file_access()
    {
        var config=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{["Media:Enabled"]="true"}).Build();
        var store=new DevelopmentImageStore(new EnvironmentStub("Development"),config);
        await Assert.ThrowsAsync<InvalidOperationException>(()=>store.Read("../../private.png",default));
    }
    [Fact] public async Task First10_configured_development_media_root_stays_backend_local()
    {
        var environment=new EnvironmentStub("Development");
        var config=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?> { ["Media:Enabled"]="true",["Media:DevelopmentRoot"]=Path.Combine(environment.ContentRootPath,".local","dedicated-fixture-media") }).Build();
        var store=new DevelopmentImageStore(environment,config);var key=Guid.NewGuid().ToString("N")+".png";
        Assert.Null(await store.Read(key,default));
        config["Media:DevelopmentRoot"]=Path.GetPathRoot(environment.ContentRootPath);
        await Assert.ThrowsAsync<InvalidOperationException>(()=>store.Read(key,default));
    }
    [Fact] public async Task First10_existing_blob_survives_a_duplicate_storage_key()
    {
        var config=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{["Media:Enabled"]="true"}).Build();
        var root=Path.Combine(Path.GetTempPath(),"first10-image-"+Guid.NewGuid().ToString("N"));
        var store=new DevelopmentImageStore(new EnvironmentStub("Development"){ContentRootPath=root},config);
        var key=Guid.NewGuid().ToString("N")+".png";var original=Png();
        try {
            await store.Write(key,original,default);
            await Assert.ThrowsAsync<IOException>(()=>store.Write(key,[1,2,3],default));
            Assert.Equal(original,await store.Read(key,default));
        } finally {
            await store.Delete(key,default);
            // Only remove the exact empty directories created by this test.
            Directory.Delete(Path.Combine(root,".local","catalog-media"));Directory.Delete(Path.Combine(root,".local"));Directory.Delete(root);
        }
        Assert.Null(await store.Read(key,default));
    }
    public static byte[] Png()
    {
        using var result=new MemoryStream();result.Write(new byte[]{137,80,78,71,13,10,26,10});
        var header=new byte[13];BinaryPrimitives.WriteInt32BigEndian(header,1);BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4),1);header[8]=8;header[9]=6;
        Chunk("IHDR",header);using var data=new MemoryStream();using(var z=new ZLibStream(data,CompressionMode.Compress,true))z.Write(new byte[]{0,255,0,0,255});
        Chunk("IDAT",data.ToArray());Chunk("IEND",[]);return result.ToArray();
        void Chunk(string type,byte[] payload) {
            var size=new byte[4];BinaryPrimitives.WriteInt32BigEndian(size,payload.Length);result.Write(size);
            var bytes=System.Text.Encoding.ASCII.GetBytes(type).Concat(payload).ToArray();result.Write(bytes);uint crc=0xffffffff;
            foreach(var value in bytes){crc^=value;for(var bit=0;bit<8;bit++)crc=(crc>>1)^((crc&1)==1?0xedb88320u:0);}
            BinaryPrimitives.WriteUInt32BigEndian(size,~crc);result.Write(size);
        }
    }
    [Fact] public void First10_valid_pixels_are_decoded() => Assert.Equal((1,1),PngImage.Validate(Png()));
    [Theory] [InlineData("crc")] [InlineData("truncated")] [InlineData("script")] [InlineData("oversize")] [InlineData("trailing")]
    public void First10_invalid_or_disguised_upload_rejected(string kind)
    {
        var bytes=Png();
        if(kind=="crc")bytes[29]^=1;
        if(kind=="truncated")bytes=bytes[..40];
        if(kind=="script")bytes=System.Text.Encoding.UTF8.GetBytes("<svg onload='alert(1)'><script/></svg>");
        if(kind=="oversize")bytes=new byte[PngImage.MaximumBytes+1];
        if(kind=="trailing")bytes=bytes.Concat(new byte[]{1}).ToArray();
        Assert.Throws<BusinessException>(()=>PngImage.Validate(bytes));
    }
}
