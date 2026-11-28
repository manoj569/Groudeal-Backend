using GroupBuy.Application;
using GroupBuy.Domain;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace GroupBuy.Infrastructure;

public sealed class DevelopmentImageStore(IHostEnvironment environment, IConfiguration config) : IImageStore
{
    public bool Available => environment.IsDevelopment() && config.GetValue<bool>("Media:Enabled") &&
        !config.GetValue<bool>("Operations:ReadOnlyVerificationMode");
    private string PathFor(string key)
    {
        if (!Available) throw new BusinessException(503,"media_unconfigured","A production image-storage provider has not been configured.");
        if(key.Length!=36 || !key.EndsWith(".png",StringComparison.Ordinal) || !Guid.TryParseExact(key[..32],"N",out _)) throw new InvalidOperationException("Invalid storage key.");
        var root=config["Media:DevelopmentRoot"] ?? Path.Combine(environment.ContentRootPath,".local","catalog-media");
        var resolved=Path.GetFullPath(root);var allowed=Path.GetFullPath(Path.Combine(environment.ContentRootPath,".local"))+Path.DirectorySeparatorChar;
        if(!resolved.StartsWith(allowed,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Development media must remain under the content root's ignored .local directory.");
        return Path.Combine(resolved,key);
    }
    public async Task Write(string key, byte[] bytes, CancellationToken ct)
    {
        var path=PathFor(key); Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var created=false;
        try {
            await using var file=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None,81920,true);
            created=true;
            await file.WriteAsync(bytes,ct);
        } catch { if(created && File.Exists(path))File.Delete(path);throw; }
    }
    public async Task<byte[]?> Read(string key,CancellationToken ct)
    {
        var path=PathFor(key);
        try { return await File.ReadAllBytesAsync(path,ct); }
        catch(FileNotFoundException) { return null; }
        catch(DirectoryNotFoundException) { return null; }
    }
    public Task Delete(string key,CancellationToken ct) { File.Delete(PathFor(key)); return Task.CompletedTask; }
}
