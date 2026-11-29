using System.Buffers.Binary;
using System.IO.Compression;
using GroupBuy.Domain;

namespace GroupBuy.Infrastructure;

// Intentionally narrow decoder: noninterlaced 8-bit RGB/RGBA PNG, no metadata,
// animation or executable formats. Validate structure, CRC, pixels and EOF.
public static class PngImage
{
    public const int MaximumBytes = 2 * 1024 * 1024;
    public static (int Width, int Height) Validate(byte[] bytes)
    {
        static BusinessException Invalid() => new(400, "invalid_image", "Use a valid noninterlaced 8-bit RGB/RGBA PNG, up to 2 MiB and 4096 pixels per side, without metadata.");
        if (bytes.Length is < 57 or > MaximumBytes || !bytes.AsSpan(0, 8).SequenceEqual(new byte[] {137,80,78,71,13,10,26,10})) throw Invalid();
        var pos = 8; int width = 0, height = 0, channels = 0; var ended = false; var dataStarted = false;
        using var compressed = new MemoryStream();
        while (pos < bytes.Length)
        {
            if (bytes.Length - pos < 12) throw Invalid();
            var length = BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(pos, 4));
            if (length > MaximumBytes || length > bytes.Length - pos - 12) throw Invalid();
            var count = (int)length; var type = System.Text.Encoding.ASCII.GetString(bytes, pos + 4, 4);
            uint crc = 0xffffffff;
            foreach (var value in bytes.AsSpan(pos + 4, count + 4)) {
                crc ^= value; for (var bit=0;bit<8;bit++) crc = (crc >> 1) ^ ((crc & 1) == 1 ? 0xedb88320u : 0u);
            }
            if (~crc != BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(pos + 8 + count, 4))) throw Invalid();
            var payload = bytes.AsSpan(pos + 8, count);
            switch (type)
            {
                case "IHDR":
                    if (pos != 8 || count != 13) throw Invalid();
                    var w=BinaryPrimitives.ReadUInt32BigEndian(payload); var h=BinaryPrimitives.ReadUInt32BigEndian(payload[4..]);
                    if (w is < 1 or > 4096 || h is < 1 or > 4096 || payload[8]!=8 || payload[9] is not (2 or 6) || payload[10]!=0 || payload[11]!=0 || payload[12]!=0) throw Invalid();
                    width=(int)w; height=(int)h; channels=payload[9]==2?3:4; break;
                case "IDAT":
                    if (width==0 || ended) throw Invalid(); dataStarted=true; compressed.Write(payload); break;
                case "IEND":
                    if (!dataStarted || count!=0 || pos+12!=bytes.Length) throw Invalid(); ended=true; break;
                default: throw Invalid();
            }
            pos += count + 12;
        }
        if (!ended || (long)width * height * channels > 32 * 1024 * 1024) throw Invalid();
        compressed.Position=0;
        try {
            using var zlib=new ZLibStream(compressed, CompressionMode.Decompress);
            var row=new byte[width*channels];
            for(var y=0;y<height;y++) { var filter=zlib.ReadByte(); if(filter is < 0 or > 4) throw Invalid(); zlib.ReadExactly(row); }
            if(zlib.ReadByte()!=-1) throw Invalid();
        } catch(InvalidDataException) { throw Invalid(); } catch(EndOfStreamException) { throw Invalid(); }
        return (width,height);
    }
}
