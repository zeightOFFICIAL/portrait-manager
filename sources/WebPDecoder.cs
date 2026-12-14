/*
    Zeight Portrait Manager
    Copyright (C) 2023-2026 Artemii "Zeight" Saganenko.
    GPL-2.0 license terms are listed in LICENSE file.
*/

using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace PortraitManager.sources
{
    // Reads WebP without a Windows codec: lossy (VP8, RFC 6386), lossless (VP8L, RFC 9649), alpha,
    // and the first frame of an animation. ImageLoading uses it only after GDI+ and the Windows
    // codecs have failed, which is the case on Wine and on Windows editions without the
    // "WebP Image Extensions" package. Damaged data ends in an exception.
    // The constant tables are in WebPDecoder.Tables.cs.
    internal static partial class WebPDecoder
    {
        public static bool IsWebP(byte[] data) =>
            data != null && data.Length >= 20 && Tag(data, 0) == "RIFF" && Tag(data, 8) == "WEBP";

        // orientation is the EXIF value (1 = upright); the caller turns the picture.
        public static Bitmap Decode(byte[] data, out int orientation)
        {
            orientation = 1;
            if (!IsWebP(data)) throw new InvalidDataException("Not a WebP file.");
            int canvasWidth = 0, canvasHeight = 0;
            int[] canvas = null;
            var frame = new Frame();
            for (int at = 12; at + 8 <= data.Length;)
            {
                string tag = Tag(data, at);
                int start = at + 8, size = ChunkSize(data, at);
                if (tag == "VP8X" && size >= 10)
                {
                    canvasWidth = UInt24(data, start + 4) + 1;
                    canvasHeight = UInt24(data, start + 7) + 1;
                }
                else if (tag == "ANMF" && size >= 16 && canvas == null)
                {
                    var first = new Frame();
                    for (int sub = start + 16; sub + 8 <= start + size;)
                    {
                        int subSize = Math.Min(ChunkSize(data, sub), start + size - sub - 8);
                        first.Read(data, Tag(data, sub), sub + 8, subSize);
                        sub += 8 + subSize + (subSize & 1);
                    }
                    if (first.Pixels == null) throw new InvalidDataException("The animation has no first frame.");
                    if (canvasWidth == 0) { canvasWidth = first.Width; canvasHeight = first.Height; }
                    canvas = Place(first, UInt24(data, start) * 2, UInt24(data, start + 3) * 2, canvasWidth, canvasHeight);
                }
                else if (tag == "EXIF") orientation = ReadOrientation(data, start, size);
                else frame.Read(data, tag, start, size);
                at = start + size + (size & 1);
            }
            if (canvas != null) return ToBitmap(canvas, canvasWidth, canvasHeight);
            if (frame.Pixels == null) throw new InvalidDataException("The file has no picture.");
            return ToBitmap(frame.Pixels, frame.Width, frame.Height);
        }

        // One picture: its pixels, and the ALPH chunk that came before a lossy one.
        private sealed class Frame
        {
            public int Width, Height;
            public int[] Pixels;
            private int _alphaStart, _alphaSize;

            public void Read(byte[] data, string tag, int start, int size)
            {
                if (Pixels != null) return;
                if (tag == "ALPH") { _alphaStart = start; _alphaSize = size; }
                else if (tag == "VP8L") Pixels = Lossless.Decode(data, start, size, out Width, out Height);
                else if (tag == "VP8 ")
                {
                    Pixels = new Lossy(data, start, size).Decode(out Width, out Height);
                    if (_alphaSize > 0) ApplyAlpha(data, _alphaStart, _alphaSize, Pixels, Width, Height);
                }
            }
        }

        private static string Tag(byte[] data, int at) => Encoding.ASCII.GetString(data, at, 4);
        private static int UInt24(byte[] data, int at) => data[at] | data[at + 1] << 8 | data[at + 2] << 16;

        // Cut to what the file holds, so a truncated last chunk is still looked at.
        private static int ChunkSize(byte[] data, int at) =>
            (int)Math.Min(BitConverter.ToUInt32(data, at + 4), (uint)(data.Length - at - 8));

        private static int[] Place(Frame frame, int left, int top, int width, int height)
        {
            if (left == 0 && top == 0 && frame.Width == width && frame.Height == height) return frame.Pixels;
            var canvas = new int[checked(width * height)];
            int columns = Math.Min(frame.Width, width - left);
            for (int y = 0; y < frame.Height && y + top < height && columns > 0; y++)
                Array.Copy(frame.Pixels, y * frame.Width, canvas, (y + top) * width + left, columns);
            return canvas;
        }

        private static Bitmap ToBitmap(int[] pixels, int width, int height)
        {
            var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
            BitmapData target = bitmap.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            try
            {
                for (int y = 0; y < height; y++)
                    Marshal.Copy(pixels, y * width, target.Scan0 + y * target.Stride, width);
            }
            finally { bitmap.UnlockBits(target); }
            return bitmap;
        }

        // The orientation tag in the first directory of the TIFF block that EXIF data is.
        private static int ReadOrientation(byte[] data, int start, int size)
        {
            int end = start + size;
            if (size > 6 && Tag(data, start) == "Exif") start += 6;
            if (end - start < 14) return 1;
            bool little = data[start] == 'I';
            int U16(int at) => little ? data[at] | data[at + 1] << 8 : data[at] << 8 | data[at + 1];
            long directory = little ? BitConverter.ToUInt32(data, start + 4)
                : (uint)(data[start + 4] << 24 | data[start + 5] << 16 | data[start + 6] << 8 | data[start + 7]);
            if (directory + 2 > end - start) return 1;
            int entry = start + (int)directory, count = U16(entry);
            entry += 2;
            for (int i = 0; i < count && entry + 12 <= end; i++, entry += 12)
                if (U16(entry) == 0x0112) return U16(entry + 8);
            return 1;
        }

        private static void ApplyAlpha(byte[] data, int start, int size, int[] pixels, int width, int height)
        {
            int method = data[start] & 3, filter = data[start] >> 2 & 3, count = width * height;
            var alpha = new byte[count];
            if (method == 0)
            {
                if (size - 1 < count) throw new InvalidDataException("The alpha data is cut off.");
                Buffer.BlockCopy(data, start + 1, alpha, 0, count);
            }
            else if (method == 1)
            {
                int[] decoded = Lossless.DecodeBody(data, start + 1, size - 1, width, height);
                for (int i = 0; i < count; i++) alpha[i] = (byte)(decoded[i] >> 8);
            }
            else throw new InvalidDataException("Unknown alpha compression.");

            if (filter != 0)
                for (int y = 0, i = 0; y < height; y++)
                    for (int x = 0; x < width; x++, i++)
                    {
                        int guess;
                        if (y == 0) guess = x == 0 ? 0 : alpha[i - 1];
                        else if (x == 0 || filter == 2) guess = alpha[i - width];
                        else if (filter == 1) guess = alpha[i - 1];
                        else guess = Clamp(alpha[i - 1] + alpha[i - width] - alpha[i - width - 1]);
                        alpha[i] = (byte)(alpha[i] + guess);
                    }
            for (int i = 0; i < count; i++) pixels[i] = pixels[i] & 0xFFFFFF | alpha[i] << 24;
        }

        private static int Clamp(int value) => value < 0 ? 0 : value > 255 ? 255 : value;

        // ---- Lossless (VP8L)

        private static class Lossless
        {
            private const int Opaque = unchecked((int)0xFF000000);
            private static readonly byte[] CodeLengthOrder = { 17, 18, 0, 1, 2, 3, 4, 5, 16, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15 };

            private struct Transform { public int Type, Bits, Width; public int[] Data; }

            public static int[] Decode(byte[] data, int start, int size, out int width, out int height)
            {
                var bits = new BitReader(data, start, size);
                if (bits.Read(8) != 0x2F) throw new InvalidDataException("Bad lossless header.");
                width = bits.Read(14) + 1;
                height = bits.Read(14) + 1;
                bool hasAlpha = bits.Read(1) == 1;
                if (bits.Read(3) != 0) throw new InvalidDataException("Unknown lossless version.");
                int[] pixels = DecodeTransformed(bits, width, height);
                if (!hasAlpha)
                    for (int i = 0; i < pixels.Length; i++) pixels[i] |= Opaque;
                return pixels;
            }

            // A stream without the header, as the ALPH chunk stores it.
            public static int[] DecodeBody(byte[] data, int start, int size, int width, int height) =>
                DecodeTransformed(new BitReader(data, start, size), width, height);

            private static int Blocks(int size, int bits) => (size + (1 << bits) - 1) >> bits;

            private static int[] DecodeTransformed(BitReader bits, int width, int height)
            {
                var transforms = new Transform[4];
                int count = 0, seen = 0, codedWidth = width;
                while (bits.Read(1) == 1)
                {
                    var t = new Transform { Type = bits.Read(2), Width = codedWidth };
                    if ((seen & 1 << t.Type) != 0) throw new InvalidDataException("A transform repeats.");
                    seen |= 1 << t.Type;
                    if (t.Type == 0 || t.Type == 1)
                    {
                        t.Bits = bits.Read(3) + 2;
                        t.Data = DecodePixels(bits, Blocks(codedWidth, t.Bits), Blocks(height, t.Bits), false);
                    }
                    else if (t.Type == 3)
                    {
                        int colors = bits.Read(8) + 1;
                        t.Bits = colors > 16 ? 0 : colors > 4 ? 1 : colors > 2 ? 2 : 3;
                        t.Data = DecodePixels(bits, colors, 1, false);
                        for (int i = 1; i < colors; i++) t.Data[i] = Add(t.Data[i], t.Data[i - 1]);
                        codedWidth = Blocks(codedWidth, t.Bits);
                    }
                    transforms[count++] = t;
                }
                int[] pixels = DecodePixels(bits, codedWidth, height, true);
                while (count-- > 0)
                {
                    Transform t = transforms[count];
                    switch (t.Type)
                    {
                        case 0: UndoPredictor(pixels, t, height); break;
                        case 1: UndoCrossColor(pixels, t, height); break;
                        case 2: UndoSubtractGreen(pixels); break;
                        default: pixels = UndoPalette(pixels, t, height); break;
                    }
                }
                return pixels;
            }

            private static int[] DecodePixels(BitReader bits, int width, int height, bool isMain)
            {
                int cacheBits = 0;
                if (bits.Read(1) == 1)
                {
                    cacheBits = bits.Read(4);
                    if (cacheBits < 1 || cacheBits > 11) throw new InvalidDataException("Bad color cache.");
                }
                int[] cache = cacheBits > 0 ? new int[1 << cacheBits] : null;

                // The main picture may use another set of codes in every block.
                int[] groupMap = null;
                int groupBits = 0, groupWidth = 0, groupCount = 1;
                if (isMain && bits.Read(1) == 1)
                {
                    groupBits = bits.Read(3) + 2;
                    groupWidth = Blocks(width, groupBits);
                    groupMap = DecodePixels(bits, groupWidth, Blocks(height, groupBits), false);
                    for (int i = 0; i < groupMap.Length; i++)
                    {
                        groupMap[i] = groupMap[i] >> 8 & 0xFFFF;
                        groupCount = Math.Max(groupCount, groupMap[i] + 1);
                    }
                }
                var groups = new Huffman[groupCount][];
                for (int g = 0; g < groupCount; g++)
                    groups[g] = new[]
                    {
                        ReadCode(bits, 256 + 24 + (cache?.Length ?? 0)),
                        ReadCode(bits, 256), ReadCode(bits, 256), ReadCode(bits, 256), ReadCode(bits, 40)
                    };

                var pixels = new int[checked(width * height)];
                int at = 0, x = 0, y = 0, mask = (1 << groupBits) - 1;
                Huffman[] group = groups[0];
                while (at < pixels.Length)
                {
                    if (groupMap != null && (x & mask) == 0)
                        group = groups[groupMap[(y >> groupBits) * groupWidth + (x >> groupBits)]];
                    int symbol = group[0].Read(bits);
                    if (symbol >= 256 && symbol < 280)
                    {
                        int length = ReadDistance(bits, symbol - 256);
                        int distance = PlaneDistance(ReadDistance(bits, group[4].Read(bits)), width);
                        if (distance > at || length > pixels.Length - at) throw new InvalidDataException("Bad back reference.");
                        for (int i = 0; i < length; i++, at++)
                        {
                            int copied = pixels[at - distance];
                            pixels[at] = copied;
                            if (cache != null) cache[CacheIndex(copied, cacheBits)] = copied;
                        }
                        x += length;
                        while (x >= width) { x -= width; y++; }
                        if (groupMap != null && at < pixels.Length)
                            group = groups[groupMap[(y >> groupBits) * groupWidth + (x >> groupBits)]];
                    }
                    else
                    {
                        int pixel;
                        if (symbol < 256)
                        {
                            int red = group[1].Read(bits), blue = group[2].Read(bits), alpha = group[3].Read(bits);
                            pixel = alpha << 24 | red << 16 | symbol << 8 | blue;
                        }
                        else pixel = cache[symbol - 280];
                        if (cache != null) cache[CacheIndex(pixel, cacheBits)] = pixel;
                        pixels[at++] = pixel;
                        if (++x == width) { x = 0; y++; }
                    }
                    bits.ThrowIfPastEnd();
                }
                return pixels;
            }

            private static int CacheIndex(int pixel, int bits) => (int)(unchecked(0x1E35A7BDu * (uint)pixel) >> (32 - bits));

            private static int ReadDistance(BitReader bits, int symbol)
            {
                if (symbol < 4) return symbol + 1;
                int extra = (symbol - 2) >> 1;
                return ((2 + (symbol & 1)) << extra) + bits.Read(extra) + 1;
            }

            // Codes 1-120 name a nearby pixel by row and column.
            private static int PlaneDistance(int code, int width)
            {
                if (code > 120) return code - 120;
                int near = PlaneCodes[code - 1];
                return Math.Max(1, (near >> 4) * width + 8 - (near & 15));
            }

            private static Huffman ReadCode(BitReader bits, int symbols)
            {
                var lengths = new byte[symbols];
                if (bits.Read(1) == 1)
                {
                    int count = bits.Read(1) + 1;
                    int first = bits.Read(bits.Read(1) == 1 ? 8 : 1);
                    int second = count == 2 ? bits.Read(8) : first;
                    if (first >= symbols || second >= symbols) throw new InvalidDataException("Bad symbol.");
                    lengths[first] = 1;
                    lengths[second] = 1;
                    return new Huffman(lengths);
                }
                var codeLengths = new byte[19];
                int given = bits.Read(4) + 4;
                for (int i = 0; i < given; i++) codeLengths[CodeLengthOrder[i]] = (byte)bits.Read(3);
                var code = new Huffman(codeLengths);
                int left = symbols;
                if (bits.Read(1) == 1)
                {
                    left = 2 + bits.Read(2 + 2 * bits.Read(3));
                    if (left > symbols) throw new InvalidDataException("Too many code lengths.");
                }
                byte previous = 8;
                for (int symbol = 0; symbol < symbols && left-- > 0;)
                {
                    int length = code.Read(bits);
                    if (length < 16)
                    {
                        lengths[symbol++] = (byte)length;
                        if (length != 0) previous = (byte)length;
                        continue;
                    }
                    int repeat = length == 16 ? 3 + bits.Read(2) : length == 17 ? 3 + bits.Read(3) : 11 + bits.Read(7);
                    if (symbol + repeat > symbols) throw new InvalidDataException("Too many code lengths.");
                    while (repeat-- > 0) lengths[symbol++] = length == 16 ? previous : (byte)0;
                }
                bits.ThrowIfPastEnd();
                return new Huffman(lengths);
            }

            private static void UndoSubtractGreen(int[] pixels)
            {
                for (int i = 0; i < pixels.Length; i++)
                {
                    int p = pixels[i], green = p >> 8 & 255;
                    int red = (p >> 16) + green & 255, blue = p + green & 255;
                    pixels[i] = p & unchecked((int)0xFF00FF00) | red << 16 | blue;
                }
            }

            private static void UndoPredictor(int[] pixels, Transform t, int height)
            {
                int width = t.Width, blocks = Blocks(width, t.Bits);
                pixels[0] = Add(pixels[0], Opaque);
                for (int x = 1; x < width; x++) pixels[x] = Add(pixels[x], pixels[x - 1]);
                for (int y = 1, at = width; y < height; y++)
                {
                    pixels[at] = Add(pixels[at], pixels[at - width]);
                    at++;
                    for (int x = 1; x < width; x++, at++)
                    {
                        // At the right edge, "top right" is the first pixel of this row, as the format demands.
                        int mode = t.Data[(y >> t.Bits) * blocks + (x >> t.Bits)] >> 8 & 15;
                        pixels[at] = Add(pixels[at], Predict(mode, pixels[at - 1], pixels[at - width - 1], pixels[at - width], pixels[at - width + 1]));
                    }
                }
            }

            private static int Predict(int mode, int left, int topLeft, int top, int topRight)
            {
                switch (mode)
                {
                    case 1: return left;
                    case 2: return top;
                    case 3: return topRight;
                    case 4: return topLeft;
                    case 5: return Average(Average(left, topRight), top);
                    case 6: return Average(left, topLeft);
                    case 7: return Average(left, top);
                    case 8: return Average(topLeft, top);
                    case 9: return Average(top, topRight);
                    case 10: return Average(Average(left, topLeft), Average(top, topRight));
                    case 11:
                        int difference = 0;
                        for (int s = 0; s < 32; s += 8)
                        {
                            int corner = topLeft >> s & 255;
                            difference += Math.Abs((left >> s & 255) - corner) - Math.Abs((top >> s & 255) - corner);
                        }
                        return difference <= 0 ? top : left;
                    case 12:
                        int full = 0;
                        for (int s = 0; s < 32; s += 8)
                            full |= Clamp((left >> s & 255) + (top >> s & 255) - (topLeft >> s & 255)) << s;
                        return full;
                    case 13:
                        int average = Average(left, top), half = 0;
                        for (int s = 0; s < 32; s += 8)
                        {
                            int a = average >> s & 255;
                            half |= Clamp(a + (a - (topLeft >> s & 255)) / 2) << s;
                        }
                        return half;
                    default: return Opaque;
                }
            }

            // Both work on the four channels of a pixel at once.
            private static int Average(int a, int b) => unchecked(
                (int)((((uint)(a ^ b) & 0xFEFEFEFEu) >> 1) + (uint)(a & b)));

            private static int Add(int a, int b) => unchecked((int)(
                (((uint)a & 0xFF00FF00u) + ((uint)b & 0xFF00FF00u) & 0xFF00FF00u) |
                (((uint)a & 0x00FF00FFu) + ((uint)b & 0x00FF00FFu) & 0x00FF00FFu)));

            private static void UndoCrossColor(int[] pixels, Transform t, int height)
            {
                int blocks = Blocks(t.Width, t.Bits);
                for (int y = 0, at = 0; y < height; y++)
                    for (int x = 0; x < t.Width; x++, at++)
                    {
                        int code = t.Data[(y >> t.Bits) * blocks + (x >> t.Bits)], p = pixels[at];
                        sbyte green = unchecked((sbyte)(p >> 8));
                        int red = (p >> 16) + (unchecked((sbyte)code) * green >> 5) & 255;
                        int blue = p + (unchecked((sbyte)(code >> 8)) * green >> 5)
                                     + (unchecked((sbyte)(code >> 16)) * unchecked((sbyte)red) >> 5) & 255;
                        pixels[at] = p & unchecked((int)0xFF00FF00) | red << 16 | blue;
                    }
            }

            private static int[] UndoPalette(int[] packed, Transform t, int height)
            {
                int width = t.Width, stride = Blocks(width, t.Bits), perByte = (1 << t.Bits) - 1, size = 8 >> t.Bits;
                var pixels = new int[checked(width * height)];
                for (int y = 0, at = 0; y < height; y++)
                    for (int x = 0; x < width; x++, at++)
                    {
                        int green = packed[y * stride + (x >> t.Bits)] >> 8 & 255;
                        int index = green >> ((x & perByte) * size) & ((1 << size) - 1);
                        pixels[at] = index < t.Data.Length ? t.Data[index] : 0;
                    }
                return pixels;
            }
        }

        // Bits from the lowest up. Past the end it gives zeros; ThrowIfPastEnd reports that.
        private sealed class BitReader
        {
            private readonly byte[] _data;
            private readonly int _end;
            private int _at, _count;
            private ulong _value;

            public BitReader(byte[] data, int start, int size) { _data = data; _at = start; _end = start + size; }

            public int Read(int bits)
            {
                int value = Peek() & ((1 << bits) - 1);
                Skip(bits);
                return value;
            }

            // The next 24 bits.
            public int Peek()
            {
                if (_count < 24)
                    while (_count <= 48)
                    {
                        if (_at < _end) _value |= (ulong)_data[_at] << _count;
                        _at++;
                        _count += 8;
                    }
                return (int)(_value & 0xFFFFFF);
            }

            public void Skip(int bits) { _value >>= bits; _count -= bits; }

            public void ThrowIfPastEnd()
            {
                if (_at - _count / 8 > _end) throw new EndOfStreamException();
            }
        }

        // A canonical prefix code: codes up to 8 bits come from a table, longer ones are walked.
        private sealed class Huffman
        {
            private const int Fast = 8, Longest = 15;
            private readonly int _only = -1;     // the single symbol of a code that takes no bits
            private readonly ushort[] _fast;     // symbol << 4 | length; 0 = longer than Fast
            private readonly ushort[] _sorted;
            private readonly ushort[] _count;

            public Huffman(byte[] lengths)
            {
                var count = new ushort[Longest + 1];
                int used = 0, last = 0;
                for (int s = 0; s < lengths.Length; s++)
                    if (lengths[s] != 0) { count[lengths[s]]++; used++; last = s; }
                if (used == 0) throw new InvalidDataException("An empty prefix code.");
                if (used == 1) { _only = last; return; }

                var offset = new int[Longest + 2];
                var next = new int[Longest + 2];
                int free = 1;
                for (int length = 1; length <= Longest; length++)
                {
                    free = (free << 1) - count[length];
                    if (free < 0) throw new InvalidDataException("Too many prefix codes.");
                    offset[length + 1] = offset[length] + count[length];
                    next[length + 1] = (next[length] + count[length]) << 1;
                }
                if (free != 0) throw new InvalidDataException("An incomplete prefix code.");

                _count = count;
                _sorted = new ushort[used];
                _fast = new ushort[1 << Fast];
                for (int s = 0; s < lengths.Length; s++)
                {
                    int length = lengths[s];
                    if (length == 0) continue;
                    _sorted[offset[length]++] = (ushort)s;
                    int code = next[length]++;
                    if (length > Fast) continue;
                    int reversed = 0;
                    for (int i = 0; i < length; i++) reversed |= (code >> i & 1) << (length - 1 - i);
                    for (int i = reversed; i < _fast.Length; i += 1 << length) _fast[i] = (ushort)(s << 4 | length);
                }
            }

            public int Read(BitReader bits)
            {
                if (_only >= 0) return _only;
                int peek = bits.Peek(), hit = _fast[peek & ((1 << Fast) - 1)];
                if (hit != 0) { bits.Skip(hit & 15); return hit >> 4; }
                for (int length = 1, code = 0, first = 0, index = 0; length <= Longest; length++)
                {
                    code |= peek & 1;
                    peek >>= 1;
                    int count = _count[length];
                    if (code - count < first) { bits.Skip(length); return _sorted[index + code - first]; }
                    index += count;
                    first = (first + count) << 1;
                    code <<= 1;
                }
                throw new InvalidDataException("Bad prefix code.");
            }
        }

        // ---- Lossy (a VP8 key frame)

        // The arithmetic decoder of RFC 6386, section 7. Past the end it reads zeros.
        private sealed class BoolReader
        {
            private readonly byte[] _data;
            private readonly int _end;
            private int _at, _bits = -8;         // _bits: how many bits lie below the top byte
            private uint _value, _range = 255;

            public BoolReader(byte[] data, int start, int size) { _data = data; _at = start; _end = start + size; }

            public bool PastEnd => _at > _end + 4;

            public int Bit(int probability)
            {
                while (_bits < 0)
                {
                    _value = _value << 8 | (_at < _end ? _data[_at] : 0u);
                    _at++;
                    _bits += 8;
                }
                uint split = 1 + ((_range - 1) * (uint)probability >> 8), scaled = split << _bits;
                int bit = 0;
                if (_value >= scaled) { _value -= scaled; _range -= split; bit = 1; }
                else _range = split;
                while (_range < 128) { _range <<= 1; _bits--; }
                return bit;
            }

            public bool Flag() => Bit(128) == 1;
            public int Value(int bits) { int v = 0; while (bits-- > 0) v = v << 1 | Bit(128); return v; }
            public int Signed(int bits) { int v = Value(bits); return Flag() ? -v : v; }
            public int OptionalSigned(int bits) => Flag() ? Signed(bits) : 0;
        }

        private sealed class Lossy
        {
            // Prediction modes. The first four also serve whole macroblocks and the color planes.
            private const int DC = 0, TM = 1, VE = 2, HE = 3, RD = 4, VR = 5, LD = 6, VL = 7, HD = 8, HU = 9;
            private static readonly byte[] ZigZag = { 0, 1, 4, 8, 5, 2, 3, 6, 9, 12, 13, 10, 7, 11, 14, 15 };
            private static readonly byte[] Bands = { 0, 1, 2, 3, 6, 4, 5, 6, 6, 6, 6, 6, 6, 6, 6, 7, 0 };
            private static readonly byte[][] LargeValues =
            {
                new byte[] { 173, 148, 140 }, new byte[] { 176, 155, 140, 135 }, new byte[] { 180, 157, 141, 134, 130 },
                new byte[] { 254, 254, 243, 230, 196, 177, 153, 140, 133, 130, 129 }
            };

            // Quantizer steps: index 0 for the DC value, 1 for the others.
            private sealed class Segment { public readonly int[] Y1 = new int[2], Y2 = new int[2], UV = new int[2]; }

            private readonly BoolReader _header;
            private readonly BoolReader[] _parts;
            private readonly int _width, _height, _columns, _rows, _strideY, _strideUV;
            private readonly byte[] _y, _u, _v;
            private readonly Segment[] _segments = new Segment[4];
            private readonly byte[] _probabilities = new byte[4 * 8 * 3 * 11];
            private readonly bool _mapSegments;
            private readonly int[] _segmentMap = { 255, 255, 255 };
            private readonly int _skipProbability = -1;

            private readonly int _filterType, _sharpness;            // type: 0 none, 1 simple, 2 normal
            private readonly int[,] _filterLevels = new int[4, 2];   // by segment; second index 1 = 4x4 prediction
            private readonly byte[] _level;                          // by macroblock
            private readonly bool[] _inner;

            private readonly short[] _coefficients = new short[25 * 16];   // 16 luma, 4 U, 4 V, then the luma DCs
            private readonly int[] _temp = new int[16];
            private readonly int[] _edge = new int[13];                    // left bottom-up, corner, top and top right

            public Lossy(byte[] data, int start, int size)
            {
                if (size < 10 || (data[start] & 1) != 0 || data[start + 3] != 0x9D || data[start + 4] != 0x01 || data[start + 5] != 0x2A)
                    throw new InvalidDataException("Bad lossy header.");
                int firstSize = UInt24(data, start) >> 5, end = start + size;
                _width = (data[start + 6] | data[start + 7] << 8) & 0x3FFF;
                _height = (data[start + 8] | data[start + 9] << 8) & 0x3FFF;
                int at = start + 10;
                if (_width == 0 || _height == 0 || firstSize > end - at) throw new InvalidDataException("Bad lossy header.");
                _columns = (_width + 15) >> 4;
                _rows = (_height + 15) >> 4;

                BoolReader h = _header = new BoolReader(data, at, firstSize);
                h.Flag();   // color space
                h.Flag();   // clamping; every value is clamped anyway
                bool useSegments = h.Flag(), absolute = false;
                var quantizers = new int[4];
                var strengths = new int[4];
                if (useSegments)
                {
                    _mapSegments = h.Flag();
                    if (h.Flag())
                    {
                        absolute = h.Flag();
                        for (int i = 0; i < 4; i++) quantizers[i] = h.OptionalSigned(7);
                        for (int i = 0; i < 4; i++) strengths[i] = h.OptionalSigned(6);
                    }
                    if (_mapSegments)
                        for (int i = 0; i < 3; i++) _segmentMap[i] = h.Flag() ? h.Value(8) : 255;
                }

                bool simple = h.Flag();
                int level = h.Value(6);
                _sharpness = h.Value(3);
                _filterType = level == 0 ? 0 : simple ? 1 : 2;
                int frameDelta = 0, smallDelta = 0;
                if (h.Flag() && h.Flag())
                    for (int i = 0; i < 8; i++)
                    {
                        int delta = h.OptionalSigned(6);
                        if (i == 0) frameDelta = delta;
                        else if (i == 4) smallDelta = delta;   // the others are for frames of a video
                    }

                _parts = new BoolReader[1 << h.Value(2)];
                int sizes = at + firstSize, part = sizes + 3 * (_parts.Length - 1);
                if (part > end) throw new InvalidDataException("The picture is cut off.");
                for (int i = 0; i < _parts.Length; i++)
                {
                    int partSize = i == _parts.Length - 1 ? end - part : Math.Min(UInt24(data, sizes + 3 * i), end - part);
                    _parts[i] = new BoolReader(data, part, partSize);
                    part += partSize;
                }

                int baseQuantizer = h.Value(7);
                int y1Dc = h.OptionalSigned(4), y2Dc = h.OptionalSigned(4), y2Ac = h.OptionalSigned(4);
                int uvDc = h.OptionalSigned(4), uvAc = h.OptionalSigned(4);
                for (int i = 0; i < 4; i++)
                {
                    int q = useSegments ? quantizers[i] + (absolute ? 0 : baseQuantizer) : baseQuantizer;
                    Segment s = _segments[i] = new Segment();
                    s.Y1[0] = DcSteps[Limit(q + y1Dc, 127)];
                    s.Y1[1] = AcSteps[Limit(q, 127)];
                    s.Y2[0] = DcSteps[Limit(q + y2Dc, 127)] * 2;
                    s.Y2[1] = Math.Max(8, AcSteps[Limit(q + y2Ac, 127)] * 101581 >> 16);
                    s.UV[0] = DcSteps[Limit(q + uvDc, 117)];
                    s.UV[1] = AcSteps[Limit(q + uvAc, 127)];
                    int strength = (useSegments ? strengths[i] + (absolute ? 0 : level) : level) + frameDelta;
                    _filterLevels[i, 0] = Limit(strength, 63);
                    _filterLevels[i, 1] = Limit(strength + smallDelta, 63);
                }

                h.Flag();   // whether later frames keep the probabilities
                for (int i = 0; i < _probabilities.Length; i++)
                    _probabilities[i] = h.Bit(CoefficientUpdates[i]) == 1 ? (byte)h.Value(8) : CoefficientDefaults[i];
                if (h.Flag()) _skipProbability = h.Value(8);

                _strideY = _columns * 16;
                _strideUV = _columns * 8;
                _y = new byte[checked(_strideY * _rows * 16)];
                _u = new byte[_strideUV * _rows * 8];
                _v = new byte[_strideUV * _rows * 8];
                _level = new byte[_columns * _rows];
                _inner = new bool[_columns * _rows];
            }

            private static int Limit(int value, int max) => value < 0 ? 0 : value > max ? max : value;

            public int[] Decode(out int width, out int height)
            {
                var topModes = new byte[_columns * 4];
                var leftModes = new byte[4];
                var modes = new byte[16];
                var topNonZero = new byte[_columns * 9];   // 4 luma, 2 U, 2 V, 1 luma DC
                var leftNonZero = new byte[9];
                for (int my = 0; my < _rows; my++)
                {
                    BoolReader part = _parts[my & (_parts.Length - 1)];
                    Array.Clear(leftModes, 0, 4);
                    Array.Clear(leftNonZero, 0, 9);
                    for (int mx = 0; mx < _columns; mx++)
                    {
                        int segment = !_mapSegments ? 0
                            : _header.Bit(_segmentMap[0]) == 0 ? _header.Bit(_segmentMap[1]) : 2 + _header.Bit(_segmentMap[2]);
                        bool skip = _skipProbability >= 0 && _header.Bit(_skipProbability) == 1;
                        bool small = _header.Bit(145) == 0;   // 16 blocks with a mode of their own
                        int mode = DC;
                        if (small) ReadSmallModes(topModes, mx * 4, leftModes, modes);
                        else
                        {
                            mode = _header.Bit(156) == 1 ? (_header.Bit(128) == 1 ? TM : HE) : (_header.Bit(163) == 1 ? VE : DC);
                            for (int i = 0; i < 4; i++) topModes[mx * 4 + i] = leftModes[i] = (byte)mode;
                        }
                        int colorMode = _header.Bit(142) == 0 ? DC : _header.Bit(114) == 0 ? VE : _header.Bit(183) == 1 ? TM : HE;

                        bool hasData = false;
                        if (!skip) hasData = ReadCoefficients(part, _segments[segment], small, topNonZero, mx * 9, leftNonZero);
                        else
                        {
                            int cleared = small ? 8 : 9;   // with 4x4 modes there is no DC block to note
                            Array.Clear(topNonZero, mx * 9, cleared);
                            Array.Clear(leftNonZero, 0, cleared);
                        }
                        Draw(mx, my, small, mode, modes, colorMode, hasData);

                        int block = my * _columns + mx;
                        _level[block] = (byte)_filterLevels[segment, small ? 1 : 0];
                        _inner[block] = small || hasData;
                    }
                    if (_header.PastEnd || part.PastEnd) throw new EndOfStreamException();
                }
                // Prediction uses unfiltered pixels, so the filter runs once everything is drawn.
                if (_filterType != 0)
                    for (int my = 0; my < _rows; my++)
                        for (int mx = 0; mx < _columns; mx++) FilterBlock(mx, my);
                width = _width;
                height = _height;
                return ToArgb();
            }

            private void ReadSmallModes(byte[] top, int at, byte[] left, byte[] modes)
            {
                BoolReader h = _header;
                byte[] t = ModeProbabilities;
                for (int y = 0; y < 4; y++)
                    for (int x = 0; x < 4; x++)
                    {
                        int p = (top[at + x] * 10 + left[y]) * 9;
                        int mode = h.Bit(t[p]) == 0 ? DC : h.Bit(t[p + 1]) == 0 ? TM : h.Bit(t[p + 2]) == 0 ? VE
                            : h.Bit(t[p + 3]) == 0
                                ? (h.Bit(t[p + 4]) == 0 ? HE : h.Bit(t[p + 5]) == 0 ? RD : VR)
                                : (h.Bit(t[p + 6]) == 0 ? LD : h.Bit(t[p + 7]) == 0 ? VL : h.Bit(t[p + 8]) == 0 ? HD : HU);
                        modes[y * 4 + x] = top[at + x] = left[y] = (byte)mode;
                    }
            }

            // Returns whether any block got a value.
            private bool ReadCoefficients(BoolReader part, Segment s, bool small, byte[] top, int at, byte[] left)
            {
                short[] c = _coefficients;
                Array.Clear(c, 0, c.Length);
                bool any = false;
                int first = 0, type = 3;
                if (!small)
                {
                    int count = ReadBlock(part, 1, top[at + 8] + left[8], s.Y2, 0, 24 * 16);
                    top[at + 8] = left[8] = (byte)(count > 0 ? 1 : 0);
                    if (count > 0) SpreadDc();
                    first = 1;
                    type = 0;
                }
                for (int b = 0; b < 24; b++)
                {
                    int topAt, leftAt;
                    if (b < 16) { topAt = at + (b & 3); leftAt = b >> 2; }
                    else
                    {
                        int plane = b < 20 ? 4 : 6;
                        topAt = at + plane + (b & 1);
                        leftAt = plane + (b >> 1 & 1);
                        first = 0;
                        type = 2;
                    }
                    int count = ReadBlock(part, type, top[topAt] + left[leftAt], b < 16 ? s.Y1 : s.UV, first, b * 16);
                    top[topAt] = left[leftAt] = (byte)(count > first ? 1 : 0);
                    any |= count > 1 || c[b * 16] != 0;
                }
                return any;
            }

            // Reads one 4x4 block from position n on and returns the position after its last value.
            private int ReadBlock(BoolReader r, int type, int context, int[] steps, int n, int output)
            {
                byte[] t = _probabilities;
                int p = ((type * 8 + Bands[n]) * 3 + context) * 11;
                for (; n < 16; n++)
                {
                    if (r.Bit(t[p]) == 0) return n;
                    while (r.Bit(t[p + 1]) == 0)
                    {
                        if (++n == 16) return 16;
                        p = (type * 8 + Bands[n]) * 33;
                    }
                    int value, next = (type * 8 + Bands[n + 1]) * 33;
                    if (r.Bit(t[p + 2]) == 0) { value = 1; next += 11; }
                    else { value = ReadLargeValue(r, t, p); next += 22; }
                    p = next;
                    if (r.Bit(128) == 1) value = -value;
                    _coefficients[output + ZigZag[n]] = unchecked((short)(value * steps[n > 0 ? 1 : 0]));
                }
                return 16;
            }

            private static int ReadLargeValue(BoolReader r, byte[] t, int p)
            {
                if (r.Bit(t[p + 3]) == 0) return r.Bit(t[p + 4]) == 0 ? 2 : 3 + r.Bit(t[p + 5]);
                if (r.Bit(t[p + 6]) == 0)
                {
                    if (r.Bit(t[p + 7]) == 0) return 5 + r.Bit(159);
                    int seven = 7 + 2 * r.Bit(165);
                    return seven + r.Bit(145);
                }
                int high = r.Bit(t[p + 8]), category = 2 * high + r.Bit(t[p + 9 + high]), value = 0;
                foreach (byte probability in LargeValues[category]) value = value * 2 + r.Bit(probability);
                return value + 3 + (8 << category);
            }

            // The inverse Walsh-Hadamard transform: one block holds the DC values of the 16 luma blocks.
            private void SpreadDc()
            {
                const int In = 24 * 16;
                short[] c = _coefficients;
                int[] t = _temp;
                for (int i = 0; i < 4; i++)
                {
                    int a0 = c[In + i] + c[In + 12 + i], a1 = c[In + 4 + i] + c[In + 8 + i];
                    int a2 = c[In + 4 + i] - c[In + 8 + i], a3 = c[In + i] - c[In + 12 + i];
                    t[i] = a0 + a1; t[8 + i] = a0 - a1; t[4 + i] = a3 + a2; t[12 + i] = a3 - a2;
                }
                for (int i = 0; i < 4; i++)
                {
                    int dc = t[i * 4] + 3, a0 = dc + t[i * 4 + 3], a1 = t[i * 4 + 1] + t[i * 4 + 2];
                    int a2 = t[i * 4 + 1] - t[i * 4 + 2], a3 = dc - t[i * 4 + 3];
                    c[i * 64] = unchecked((short)(a0 + a1 >> 3));
                    c[i * 64 + 16] = unchecked((short)(a3 + a2 >> 3));
                    c[i * 64 + 32] = unchecked((short)(a0 - a1 >> 3));
                    c[i * 64 + 48] = unchecked((short)(a3 - a2 >> 3));
                }
            }

            private void Draw(int mx, int my, bool small, int mode, byte[] modes, int colorMode, bool hasData)
            {
                int at = my * 16 * _strideY + mx * 16, atUV = my * 8 * _strideUV + mx * 8;
                if (small) DrawSmall(mx, my, at, modes, hasData);
                else
                {
                    PredictBlock(_y, _strideY, at, 16, mode, mx, my);
                    if (hasData)
                        for (int b = 0; b < 16; b++) AddBlock(_y, _strideY, at + (b >> 2) * 4 * _strideY + (b & 3) * 4, b * 16);
                }
                PredictBlock(_u, _strideUV, atUV, 8, colorMode, mx, my);
                PredictBlock(_v, _strideUV, atUV, 8, colorMode, mx, my);
                if (!hasData) return;
                for (int b = 0; b < 4; b++)
                {
                    int offset = atUV + (b >> 1) * 4 * _strideUV + (b & 1) * 4;
                    AddBlock(_u, _strideUV, offset, (16 + b) * 16);
                    AddBlock(_v, _strideUV, offset, (20 + b) * 16);
                }
            }

            private static int Mul1(int a) => (a * 20091 >> 16) + a;
            private static int Mul2(int a) => a * 35468 >> 16;

            // The inverse DCT of one block, added to the prediction.
            private void AddBlock(byte[] plane, int stride, int at, int block)
            {
                short[] c = _coefficients;
                int[] t = _temp;
                for (int i = 0; i < 4; i++)
                {
                    int c0 = c[block + i], c1 = c[block + 4 + i], c2 = c[block + 8 + i], c3 = c[block + 12 + i];
                    int a = c0 + c2, b = c0 - c2, e = Mul2(c1) - Mul1(c3), d = Mul1(c1) + Mul2(c3);
                    t[i * 4] = a + d; t[i * 4 + 1] = b + e; t[i * 4 + 2] = b - e; t[i * 4 + 3] = a - d;
                }
                for (int i = 0; i < 4; i++, at += stride)
                {
                    int dc = t[i] + 4, a = dc + t[8 + i], b = dc - t[8 + i];
                    int e = Mul2(t[4 + i]) - Mul1(t[12 + i]), d = Mul1(t[4 + i]) + Mul2(t[12 + i]);
                    plane[at] = (byte)Clamp(plane[at] + (a + d >> 3));
                    plane[at + 1] = (byte)Clamp(plane[at + 1] + (b + e >> 3));
                    plane[at + 2] = (byte)Clamp(plane[at + 2] + (b - e >> 3));
                    plane[at + 3] = (byte)Clamp(plane[at + 3] + (a - d >> 3));
                }
            }

            // Outside the picture, the row above counts as 127 and the column on the left as 129.
            private static void PredictBlock(byte[] plane, int stride, int at, int size, int mode, int mx, int my)
            {
                if (mode == DC)
                {
                    int sum = 0, count = 0;
                    if (my > 0) { for (int i = 0; i < size; i++) sum += plane[at - stride + i]; count += size; }
                    if (mx > 0) { for (int i = 0; i < size; i++) sum += plane[at - 1 + i * stride]; count += size; }
                    byte value = (byte)(count == 0 ? 128 : (sum + count / 2) / count);
                    for (int y = 0; y < size; y++)
                        for (int x = 0; x < size; x++) plane[at + y * stride + x] = value;
                    return;
                }
                int corner = my == 0 ? 127 : mx == 0 ? 129 : plane[at - stride - 1];
                for (int y = 0; y < size; y++)
                {
                    int row = at + y * stride, left = mx == 0 ? 129 : plane[row - 1];
                    for (int x = 0; x < size; x++)
                    {
                        int top = my == 0 ? 127 : plane[at - stride + x];
                        plane[row + x] = (byte)(mode == VE ? top : mode == HE ? left : Clamp(left + top - corner));
                    }
                }
            }

            private void DrawSmall(int mx, int my, int at, byte[] modes, bool hasData)
            {
                byte[] p = _y;
                int stride = _strideY;
                int[] e = _edge;
                for (int b = 0; b < 16; b++)
                {
                    int bx = b & 3, by = b >> 2, to = at + by * 4 * stride + bx * 4;
                    bool noTop = my == 0 && by == 0, noLeft = mx == 0 && bx == 0;
                    for (int i = 0; i < 4; i++) e[3 - i] = noLeft ? 129 : p[to - 1 + i * stride];
                    e[4] = noTop ? 127 : noLeft ? 129 : p[to - stride - 1];
                    for (int i = 0; i < 4; i++) e[5 + i] = noTop ? 127 : p[to - stride + i];
                    // Top right: the last column of blocks always takes it from the macroblock row above.
                    bool fromRowAbove = bx == 3;
                    for (int i = 0; i < 4; i++)
                        e[9 + i] = noTop || (fromRowAbove && my == 0) ? 127
                            : !fromRowAbove ? p[to - stride + 4 + i]
                            : p[at - stride + (mx == _columns - 1 ? 15 : 16 + i)];
                    PredictSmall(to, modes[b]);
                    if (hasData) AddBlock(p, stride, to, b * 16);
                }
            }

            private void Dot(int at, int x, int y, int value) => _y[at + y * _strideY + x] = (byte)value;
            private static int Avg2(int a, int b) => a + b + 1 >> 1;
            private static int Avg3(int a, int b, int c) => a + 2 * b + c + 2 >> 2;

            // The letters follow the RFC: L K J I run up the left side, o is the corner (its P),
            // a to h run along the top (m stands for its E).
            private void PredictSmall(int at, int mode)
            {
                int[] e = _edge;
                int l = e[0], k = e[1], j = e[2], i = e[3], o = e[4];
                int a = e[5], b = e[6], c = e[7], d = e[8], m = e[9], f = e[10], g = e[11], h = e[12];
                switch (mode)
                {
                    case DC:
                        int dc = a + b + c + d + i + j + k + l + 4 >> 3;
                        for (int n = 0; n < 16; n++) Dot(at, n & 3, n >> 2, dc);
                        break;
                    case TM:
                        for (int n = 0; n < 16; n++) Dot(at, n & 3, n >> 2, Clamp(e[3 - (n >> 2)] + e[5 + (n & 3)] - o));
                        break;
                    case VE:
                        for (int n = 0; n < 16; n++) Dot(at, n & 3, n >> 2, Avg3(e[4 + (n & 3)], e[5 + (n & 3)], e[6 + (n & 3)]));
                        break;
                    case HE:
                        for (int x = 0; x < 4; x++)
                        {
                            Dot(at, x, 0, Avg3(o, i, j));
                            Dot(at, x, 1, Avg3(i, j, k));
                            Dot(at, x, 2, Avg3(j, k, l));
                            Dot(at, x, 3, Avg3(k, l, l));
                        }
                        break;
                    case RD:
                        for (int n = 0; n < 16; n++)
                        {
                            int q = 4 + (n & 3) - (n >> 2);
                            Dot(at, n & 3, n >> 2, Avg3(e[q - 1], e[q], e[q + 1]));
                        }
                        break;
                    case LD:
                        for (int n = 0; n < 16; n++)
                        {
                            int q = 5 + (n & 3) + (n >> 2);
                            Dot(at, n & 3, n >> 2, Avg3(e[q], e[q + 1], e[Math.Min(q + 2, 12)]));
                        }
                        break;
                    case VR:
                        Dot(at, 0, 0, Avg2(o, a)); Dot(at, 1, 2, Avg2(o, a));
                        Dot(at, 1, 0, Avg2(a, b)); Dot(at, 2, 2, Avg2(a, b));
                        Dot(at, 2, 0, Avg2(b, c)); Dot(at, 3, 2, Avg2(b, c));
                        Dot(at, 3, 0, Avg2(c, d));
                        Dot(at, 0, 3, Avg3(k, j, i)); Dot(at, 0, 2, Avg3(j, i, o));
                        Dot(at, 0, 1, Avg3(i, o, a)); Dot(at, 1, 3, Avg3(i, o, a));
                        Dot(at, 1, 1, Avg3(o, a, b)); Dot(at, 2, 3, Avg3(o, a, b));
                        Dot(at, 2, 1, Avg3(a, b, c)); Dot(at, 3, 3, Avg3(a, b, c));
                        Dot(at, 3, 1, Avg3(b, c, d));
                        break;
                    case VL:
                        Dot(at, 0, 0, Avg2(a, b));
                        Dot(at, 1, 0, Avg2(b, c)); Dot(at, 0, 2, Avg2(b, c));
                        Dot(at, 2, 0, Avg2(c, d)); Dot(at, 1, 2, Avg2(c, d));
                        Dot(at, 3, 0, Avg2(d, m)); Dot(at, 2, 2, Avg2(d, m));
                        Dot(at, 0, 1, Avg3(a, b, c));
                        Dot(at, 1, 1, Avg3(b, c, d)); Dot(at, 0, 3, Avg3(b, c, d));
                        Dot(at, 2, 1, Avg3(c, d, m)); Dot(at, 1, 3, Avg3(c, d, m));
                        Dot(at, 3, 1, Avg3(d, m, f)); Dot(at, 2, 3, Avg3(d, m, f));
                        Dot(at, 3, 2, Avg3(m, f, g)); Dot(at, 3, 3, Avg3(f, g, h));
                        break;
                    case HD:
                        Dot(at, 0, 0, Avg2(i, o)); Dot(at, 2, 1, Avg2(i, o));
                        Dot(at, 0, 1, Avg2(j, i)); Dot(at, 2, 2, Avg2(j, i));
                        Dot(at, 0, 2, Avg2(k, j)); Dot(at, 2, 3, Avg2(k, j));
                        Dot(at, 0, 3, Avg2(l, k));
                        Dot(at, 3, 0, Avg3(a, b, c)); Dot(at, 2, 0, Avg3(o, a, b));
                        Dot(at, 1, 0, Avg3(i, o, a)); Dot(at, 3, 1, Avg3(i, o, a));
                        Dot(at, 1, 1, Avg3(j, i, o)); Dot(at, 3, 2, Avg3(j, i, o));
                        Dot(at, 1, 2, Avg3(k, j, i)); Dot(at, 3, 3, Avg3(k, j, i));
                        Dot(at, 1, 3, Avg3(l, k, j));
                        break;
                    default:   // HU
                        Dot(at, 0, 0, Avg2(i, j));
                        Dot(at, 2, 0, Avg2(j, k)); Dot(at, 0, 1, Avg2(j, k));
                        Dot(at, 2, 1, Avg2(k, l)); Dot(at, 0, 2, Avg2(k, l));
                        Dot(at, 1, 0, Avg3(i, j, k));
                        Dot(at, 3, 0, Avg3(j, k, l)); Dot(at, 1, 1, Avg3(j, k, l));
                        Dot(at, 3, 1, Avg3(k, l, l)); Dot(at, 1, 2, Avg3(k, l, l));
                        Dot(at, 2, 2, l); Dot(at, 3, 2, l);
                        for (int x = 0; x < 4; x++) Dot(at, x, 3, l);
                        break;
                }
            }

            // ---- The loop filter, which smooths block edges

            private void FilterBlock(int mx, int my)
            {
                int block = my * _columns + mx, level = _level[block];
                if (level == 0) return;
                int inside = level;
                if (_sharpness > 0) inside = Math.Min(inside >> (_sharpness > 4 ? 2 : 1), 9 - _sharpness);
                inside = Math.Max(1, inside);
                int limit = 2 * level + inside, sharp = level >= 40 ? 2 : level >= 15 ? 1 : 0;
                int at = my * 16 * _strideY + mx * 16, atUV = my * 8 * _strideUV + mx * 8;
                bool simple = _filterType == 1;

                for (int direction = 0; direction < 2; direction++)
                {
                    bool across = direction == 0;   // first the vertical edges, then the horizontal ones
                    int stepY = across ? 1 : _strideY, alongY = across ? _strideY : 1;
                    int stepUV = across ? 1 : _strideUV, alongUV = across ? _strideUV : 1;
                    if (across ? mx > 0 : my > 0)
                    {
                        FilterEdge(_y, at, stepY, alongY, 16, limit + 4, inside, sharp, simple, true);
                        if (!simple)
                        {
                            FilterEdge(_u, atUV, stepUV, alongUV, 8, limit + 4, inside, sharp, false, true);
                            FilterEdge(_v, atUV, stepUV, alongUV, 8, limit + 4, inside, sharp, false, true);
                        }
                    }
                    if (!_inner[block]) continue;
                    for (int i = 4; i < 16; i += 4) FilterEdge(_y, at + i * stepY, stepY, alongY, 16, limit, inside, sharp, simple, false);
                    if (simple) continue;
                    FilterEdge(_u, atUV + 4 * stepUV, stepUV, alongUV, 8, limit, inside, sharp, false, false);
                    FilterEdge(_v, atUV + 4 * stepUV, stepUV, alongUV, 8, limit, inside, sharp, false, false);
                }
            }

            private static int Signed8(int v) => v < -128 ? -128 : v > 127 ? 127 : v;
            private static int Signed5(int v) => v < -16 ? -16 : v > 15 ? 15 : v;

            // outer: an edge between macroblocks, which is smoothed over three pixels instead of two.
            private static void FilterEdge(byte[] p, int at, int step, int along, int size, int limit, int inside, int sharp, bool simple, bool outer)
            {
                limit = 2 * limit + 1;
                for (int n = 0; n < size; n++, at += along)
                {
                    int p1 = p[at - 2 * step], p0 = p[at - step], q0 = p[at], q1 = p[at + step];
                    if (4 * Math.Abs(p0 - q0) + Math.Abs(p1 - q1) > limit) continue;
                    bool strong = simple;
                    int p2 = 0, q2 = 0;
                    if (!simple)
                    {
                        int p3 = p[at - 4 * step], q3 = p[at + 3 * step];
                        p2 = p[at - 3 * step];
                        q2 = p[at + 2 * step];
                        if (Math.Abs(p3 - p2) > inside || Math.Abs(p2 - p1) > inside || Math.Abs(p1 - p0) > inside ||
                            Math.Abs(q3 - q2) > inside || Math.Abs(q2 - q1) > inside || Math.Abs(q1 - q0) > inside) continue;
                        strong = Math.Abs(p1 - p0) > sharp || Math.Abs(q1 - q0) > sharp;
                    }
                    int a = 3 * (q0 - p0);
                    if (strong || !outer)
                    {
                        if (strong) a += Signed8(p1 - q1);
                        int a1 = Signed5(a + 4 >> 3), a2 = Signed5(a + 3 >> 3);
                        p[at - step] = (byte)Clamp(p0 + a2);
                        p[at] = (byte)Clamp(q0 - a1);
                        if (strong) continue;
                        int a3 = a1 + 1 >> 1;
                        p[at - 2 * step] = (byte)Clamp(p1 + a3);
                        p[at + step] = (byte)Clamp(q1 - a3);
                    }
                    else
                    {
                        a = Signed8(a + Signed8(p1 - q1));
                        int a1 = 27 * a + 63 >> 7, a2 = 18 * a + 63 >> 7, a3 = 9 * a + 63 >> 7;
                        p[at - 3 * step] = (byte)Clamp(p2 + a3);
                        p[at - 2 * step] = (byte)Clamp(p1 + a2);
                        p[at - step] = (byte)Clamp(p0 + a1);
                        p[at] = (byte)Clamp(q0 - a1);
                        p[at + step] = (byte)Clamp(q1 - a2);
                        p[at + 2 * step] = (byte)Clamp(q2 - a3);
                    }
                }
            }

            // ---- Color

            // Each pixel mixes its nearest color sample with the three around it, 9:3:3:1.
            private int[] ToArgb()
            {
                var pixels = new int[checked(_width * _height)];
                int lastX = (_width + 1 >> 1) - 1, lastY = (_height + 1 >> 1) - 1;
                for (int y = 0, at = 0; y < _height; y++)
                {
                    int near = (y >> 1) * _strideUV, far = Limit((y >> 1) + ((y & 1) == 1 ? 1 : -1), lastY) * _strideUV;
                    for (int x = 0; x < _width; x++, at++)
                    {
                        int cx = x >> 1, side = Limit(cx + ((x & 1) == 1 ? 1 : -1), lastX);
                        int u = Mix(_u[near + cx], _u[near + side], _u[far + cx], _u[far + side]);
                        int v = Mix(_v[near + cx], _v[near + side], _v[far + cx], _v[far + side]);
                        int luma = _y[y * _strideY + x] * 19077 >> 8;
                        int red = Scale(luma + (v * 26149 >> 8) - 14234);
                        int green = Scale(luma - (u * 6419 >> 8) - (v * 13320 >> 8) + 8708);
                        int blue = Scale(luma + (u * 33050 >> 8) - 17685);
                        pixels[at] = unchecked((int)0xFF000000) | red << 16 | green << 8 | blue;
                    }
                }
                return pixels;
            }

            private static int Mix(int near, int side, int far, int corner) =>
                (near + corner + 3 * (side + far) + 8 >> 3) + near >> 1;

            private static int Scale(int value) => value < 0 ? 0 : value > 16383 ? 255 : value >> 6;
        }
    }
}
