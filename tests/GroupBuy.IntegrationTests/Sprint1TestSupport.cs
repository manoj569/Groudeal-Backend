using System.Buffers.Binary;
using System.Diagnostics;
using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace GroupBuy.IntegrationTests;

internal static class Sprint1TestSupport
{
    // A valid PNG of exactly 2 MiB, using uncompressed zlib rows and legal empty IDAT chunks.
    internal static byte[] MaximumPng()
    {
        const int maximum = 2 * 1024 * 1024;
        for (var height = 990; height < 1020; height++)
        {
            var rows = new byte[(512 * 4 + 1) * height];
            RandomNumberGenerator.Fill(rows);
            for (var row = 0; row < height; row++) rows[row * (512 * 4 + 1)] = 0;
            using var compressed = new MemoryStream();
            using (var z = new ZLibStream(compressed, CompressionLevel.NoCompression, true)) z.Write(rows);
            var remaining = maximum - (57 + (int)compressed.Length);
            if (remaining < 0 || remaining % 12 != 0) continue;
            using var png = new MemoryStream();
            png.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
            var header = new byte[13]; BinaryPrimitives.WriteInt32BigEndian(header, 512);
            BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), height); header[8] = 8; header[9] = 6;
            Chunk(png, "IHDR", header); Chunk(png, "IDAT", compressed.ToArray());
            for (var i = 0; i < remaining / 12; i++) Chunk(png, "IDAT", []);
            Chunk(png, "IEND", []); return png.ToArray();
        }
        throw new InvalidOperationException("Could not construct boundary PNG.");
    }

    private static void Chunk(Stream output, string type, byte[] payload)
    {
        Span<byte> word = stackalloc byte[4]; BinaryPrimitives.WriteInt32BigEndian(word, payload.Length); output.Write(word);
        var name = Encoding.ASCII.GetBytes(type); output.Write(name); output.Write(payload);
        uint crc = 0xffffffff;
        foreach (var b in name.Concat(payload)) { crc ^= b; for (var i = 0; i < 8; i++) crc = (crc >> 1) ^ ((crc & 1) == 1 ? 0xedb88320u : 0u); }
        BinaryPrimitives.WriteUInt32BigEndian(word, ~crc); output.Write(word);
    }

    internal sealed class ChunkedBody(byte[] bytes) : HttpContent
    {
        protected override bool TryComputeLength(out long length) { length = 0; return false; }
        protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context) => stream.WriteAsync(bytes).AsTask();
    }

    internal sealed class NginxProxy : IDisposable
    {
        private readonly string executable;
        private readonly string directory;
        private Process? master;
        internal HttpClient Client { get; } = null!;

        internal NginxProxy(string repository, Uri upstream)
        {
            executable = Environment.GetEnvironmentVariable("GROUPBUY_SPRINT1_NGINX") ?? "";
            Assert.True(File.Exists(executable), "Set GROUPBUY_SPRINT1_NGINX to an isolated official Nginx test binary.");
            var evidence = Path.GetFullPath(Environment.GetEnvironmentVariable("GROUPBUY_SPRINT1_EVIDENCE") ?? "");
            Assert.StartsWith(Path.Combine(repository, ".local") + Path.DirectorySeparatorChar, evidence, StringComparison.OrdinalIgnoreCase);
            directory = Path.Combine(evidence, "nginx-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory); Directory.CreateDirectory(Path.Combine(directory, "logs"));
            using var key = RSA.Create(2048);
            var request = new CertificateRequest("CN=localhost", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-1), DateTimeOffset.UtcNow.AddHours(1));
            File.WriteAllText(Path.Combine(directory, "certificate.pem"), certificate.ExportCertificatePem());
            File.WriteAllText(Path.Combine(directory, "key.pem"), key.ExportPkcs8PrivateKeyPem());
            var listener = new TcpListener(IPAddress.Loopback, 0); listener.Start(); var port = ((IPEndPoint)listener.LocalEndpoint).Port; listener.Stop();
            Assert.NotEqual(55432, port);
            // Adapt fixture bindings/paths only; preserve routing, budgets, forwarding and rate limits.
            var config = File.ReadAllText(Path.Combine(repository, "deployment", "nginx.conf"))
                .Replace("pid /tmp/nginx.pid;", "pid logs/nginx.pid;")
                .Replace("/dev/stdout", "logs/access.log").Replace("/dev/stderr", "logs/error.log")
                .Replace("/tmp/", "temp/").Replace("listen 443 ssl;", $"listen 127.0.0.1:{port} ssl;")
                .Replace("/run/secrets/edge_certificate", "certificate.pem").Replace("/run/secrets/edge_private_key", "key.pem")
                .Replace("http://api:8080", upstream.GetLeftPart(UriPartial.Authority));
            Directory.CreateDirectory(Path.Combine(directory, "temp"));
            File.WriteAllText(Path.Combine(directory, "fixture.conf"), config);
            try
            {
                Run("-t");
                File.Copy(Path.Combine(directory, "fixture.conf"), Path.Combine(directory, "tls-template.conf"));
                // Validate the SSL template above, then isolate body-limit testing from host antivirus
                // interception of self-signed localhost certificates. Production TLS stays unchanged.
                // No certificate-validation callback/trust bypass or antivirus configuration change.
                config = config.Replace($"listen 127.0.0.1:{port} ssl;", $"listen 127.0.0.1:{port};");
                File.WriteAllText(Path.Combine(directory, "fixture.conf"), config);
                Run("-t");
                master = Start();
                Client = new HttpClient(new HttpClientHandler { UseProxy = false }) { BaseAddress = new Uri($"http://127.0.0.1:{port}") };
                var ready = false;
                for (var i = 0; i < 40 && !master.HasExited; i++)
                {
                    try { using var probe = new TcpClient(); probe.Connect(IPAddress.Loopback, port); ready = true; break; }
                    catch (SocketException) { Thread.Sleep(50); }
                }
                Assert.True(ready, "Owned Nginx listener failed to start.");
            }
            catch { Dispose(); throw; }
        }

        private Process Start(params string[] arguments)
        {
            var info = new ProcessStartInfo(executable) { WorkingDirectory = directory, UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardError = true, RedirectStandardOutput = true };
            foreach (var arg in new[] { "-p", directory.Replace('\\', '/') + "/", "-c", "fixture.conf" }.Concat(arguments)) info.ArgumentList.Add(arg);
            return Process.Start(info)!;
        }
        private void Run(params string[] arguments)
        {
            using var process = Start(arguments); var error = process.StandardError.ReadToEnd();
            Assert.True(process.WaitForExit(10000), "Owned Nginx control timed out.");
            Assert.True(process.ExitCode == 0, "Nginx validation/control failed: " + error);
            File.AppendAllText(Path.Combine(directory, "control.log"), error);
        }
        public void Dispose()
        {
            Client?.Dispose();
            try { if (master is not null && !master.HasExited) { Run("-s", "quit"); Assert.True(master.WaitForExit(10000), "Owned Nginx failed to stop."); } }
            finally
            {
                master?.Dispose();
                File.Delete(Path.Combine(directory, "key.pem")); File.Delete(Path.Combine(directory, "certificate.pem"));
            }
        }
    }
}
