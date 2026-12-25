using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace LazyMoons
{
    /// <summary>Reads the list of files inside a Unity bundle ("UnityFS"). It's kept apart from the moon's data and is tiny.</summary>
    static class BundleHeader
    {
        const string Magic = "UnityFS";
        const string ScenePrefix = "BuildPlayer-";      // a scene inside the bundle is named BuildPlayer-<scene>
        const int MaxHeader = 16 * 1024 * 1024;         // a real file list is a few KB; more means a broken file
        const int MaxTextLength = 4096;
        const uint AlignedSinceVersion = 7;             // from this format on the file list starts on a 16-byte line
        const int Alignment = 16;
        const uint ListAtEndFlag = 0x80;                // the file list is at the end of the file, not after the header
        const uint CompressionMask = 0x3F;
        const uint NoCompression = 0, Lz4Compression = 2, Lz4HcCompression = 3;
        const int HashBytes = 16;
        const int DataBlockBytes = 10;                  // unpacked size, packed size, flags
        const int FileEntryBytes = 20;                  // offset, size, flags

        /// <summary>The names of the scenes in the bundle at <paramref name="path"/>. Throws when the header can't be read
        /// (not a bundle, cut short, or a compression this doesn't decode); the caller then leaves the file to LLL.</summary>
        public static List<string> Scenes(string path)
        {
            byte[] dir;
            using (var f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var r = new BinaryReader(f))
            {
                if (Text(r) != Magic) throw new InvalidDataException("not a UnityFS bundle");
                uint version = U32(r);
                Text(r); Text(r); // Unity versions
                r.ReadBytes(8);   // whole file's size
                uint packed = U32(r), unpacked = U32(r), flags = U32(r);
                if (packed > MaxHeader || unpacked > MaxHeader) throw new InvalidDataException("header too big");
                if (version >= AlignedSinceVersion) f.Position = (f.Position + Alignment - 1) / Alignment * Alignment;
                if ((flags & ListAtEndFlag) != 0) f.Position = f.Length - packed;
                dir = r.ReadBytes((int)packed);
                if (dir.Length != packed) throw new InvalidDataException("file ends early");
                switch (flags & CompressionMask)
                {
                    case NoCompression: break;
                    case Lz4Compression: case Lz4HcCompression: dir = Lz4.DecodeBlock(dir, (int)unpacked); break;
                    default: throw new InvalidDataException("header compression " + (flags & CompressionMask));
                }
            }

            var scenes = new List<string>();
            using (var r = new BinaryReader(new MemoryStream(dir)))
            {
                r.ReadBytes(HashBytes);
                long blocks = U32(r);
                r.BaseStream.Position += blocks * DataBlockBytes; // data blocks: not needed
                uint files = U32(r);
                for (uint i = 0; i < files; i++)
                {
                    r.BaseStream.Position += FileEntryBytes;
                    string name = Text(r);
                    if (name.StartsWith(ScenePrefix, StringComparison.Ordinal) && !name.EndsWith(".sharedAssets", StringComparison.Ordinal)
                        && !name.EndsWith(".resource", StringComparison.Ordinal) && !name.EndsWith(".resS", StringComparison.Ordinal))
                        scenes.Add(name.Substring(ScenePrefix.Length));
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
                if (bytes.Count > MaxTextLength) throw new InvalidDataException("text too long");
            }
            return Encoding.UTF8.GetString(bytes.ToArray());
        }
    }
}
