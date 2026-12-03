using System;
using System.IO;

namespace LazyMoons
{
    /// <summary>The LZ4 decoder for a bundle's compressed file list (Unity uses LZ4 and LZ4HC; both decode the same way).</summary>
    static class Lz4
    {
        /// <summary>One LZ4 block. Bad data throws (array bounds), and the caller then leaves the file to LLL.</summary>
        public static byte[] DecodeBlock(byte[] src, int size)
        {
            var dst = new byte[size];
            int s = 0, d = 0;
            while (s < src.Length)
            {
                int token = src[s++];
                int n = token >> 4;
                if (n == 15) { int b; do { b = src[s++]; n += b; } while (b == 255); }
                Buffer.BlockCopy(src, s, dst, d, n);
                s += n; d += n;
                if (s >= src.Length) break; // the last part has no match
                int back = src[s] | src[s + 1] << 8;
                s += 2;
                if (back == 0 || back > d) throw new InvalidDataException("bad LZ4 data");
                n = token & 15;
                if (n == 15) { int b; do { b = src[s++]; n += b; } while (b == 255); }
                for (n += 4; n > 0; n--, d++) dst[d] = dst[d - back];
            }
            if (d != size) throw new InvalidDataException("bad LZ4 length");
            return dst;
        }
    }
}
