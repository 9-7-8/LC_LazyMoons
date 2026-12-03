using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace LazyMoons
{
    /// <summary>Reads the list of files inside a Unity bundle ("UnityFS"). It's kept apart from the moon's data and is tiny.</summary>
    static class BundleHeader
    {
        const int MaxHeader = 16 * 1024 * 1024;

        public static List<string> Scenes(string path)
        {
            byte[] dir;
            using (var f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var r = new BinaryReader(f))
            {
                if (Text(r) != "UnityFS") throw new InvalidDataException("not a UnityFS bundle");
                uint version = U32(r);
                Text(r); Text(r); // Unity versions
                r.ReadBytes(8);   // whole file's size
                uint packed = U32(r), unpacked = U32(r), flags = U32(r);
                if (packed > MaxHeader || unpacked > MaxHeader) throw new InvalidDataException("header too big");
                if (version >= 7) f.Position = (f.Position + 15) / 16 * 16;
                if ((flags & 0x80) != 0) f.Position = f.Length - packed;
                dir = r.ReadBytes((int)packed);
                if (dir.Length != packed) throw new InvalidDataException("file ends early");
                switch (flags & 0x3F)
                {
                    case 0: break;
                    case 2: case 3: dir = Lz4.DecodeBlock(dir, (int)unpacked); break;
                    default: throw new InvalidDataException("header compression " + (flags & 0x3F));
                }
            }

            var scenes = new List<string>();
            using (var r = new BinaryReader(new MemoryStream(dir)))
            {
                r.ReadBytes(16);                             // hash
                long blocks = U32(r);
                r.BaseStream.Position += blocks * 10;        // data blocks: not needed
                uint files = U32(r);
                for (uint i = 0; i < files; i++)
                {
                    r.BaseStream.Position += 20;             // offset, size, flags
                    string name = Text(r);
                    const string Prefix = "BuildPlayer-";
                    if (name.StartsWith(Prefix, StringComparison.Ordinal) && !name.EndsWith(".sharedAssets", StringComparison.Ordinal)
                        && !name.EndsWith(".resource", StringComparison.Ordinal) && !name.EndsWith(".resS", StringComparison.Ordinal))
                        scenes.Add(name.Substring(Prefix.Length));
                }
            }
            return scenes;
        }

        static uint U32(BinaryReader r) // big-endian
        {
            var b = r.ReadBytes(4);
            if (b.Length < 4) throw new EndOfStreamException();
            return (uint)(b[0] << 24 | b[1] << 16 | b[2] << 8 | b[3]);
        }

        static string Text(BinaryReader r)
        {
            var bytes = new List<byte>();
            for (byte b; (b = r.ReadByte()) != 0;)
            {
                bytes.Add(b);
                if (bytes.Count > 4096) throw new InvalidDataException("text too long");
            }
            return Encoding.UTF8.GetString(bytes.ToArray());
        }
    }
}
