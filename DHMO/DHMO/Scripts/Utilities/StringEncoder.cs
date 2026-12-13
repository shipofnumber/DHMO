using System.IO.Compression;

namespace DHMO.Utilities;

public static class CompactEncoder
{
    private const int Radix = 92;
    private const int CharsCount = 92;

    private static readonly string Chars = BuildAlphabet();
    private static readonly int[] charMap = BuildMap();
    private static readonly bool[] isWhite = BuildWhiteTable();

    public static string EncodeString(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        byte[] raw = Encoding.UTF8.GetBytes(text);
        return EncodeBytes(Compress(raw));
    }

    public static string DecodeString(string code)
    {
        ArgumentNullException.ThrowIfNull(code);
        byte[] raw = Decompress(DecodeBytes(code));
        return Encoding.UTF8.GetString(raw);
    }

    public static string EncodeBytes(byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (data.Length == 0) return string.Empty;

        int fullGroups = data.Length / 4;
        int tail = data.Length % 4;
        int totalChars = fullGroups * 5 + (tail > 0 ? tail + 1 : 0);

        var output = new char[totalChars];
        int pos = 0;
        int i = 0;

        for (int g = 0; g < fullGroups; g++)
        {
            uint value = (uint)data[i] << 24
                       | (uint)data[i + 1] << 16
                       | (uint)data[i + 2] << 8
                       | data[i + 3];
            i += 4;
            WriteDigits(output, ref pos, value, 5);
        }

        if (tail > 0)
        {
            uint value = 0;
            for (int j = 0; j < tail; j++)
                value = (value << 8) | data[i + j];
            WriteDigits(output, ref pos, value, tail + 1);
        }

        return new string(output);
    }

    public static byte[] DecodeBytes(string code)
    {
        ArgumentNullException.ThrowIfNull(code);

        int nonWhite = 0;
        for (int i = 0; i < code.Length; i++)
            if (!IsWhite(code[i])) nonWhite++;

        if (nonWhite == 0) return [];

        var bytes = new List<byte>(nonWhite * 4 / 5);
        int idx = 0;

        while (idx < code.Length)
        {
            while (idx < code.Length && IsWhite(code[idx])) idx++;
            if (idx >= code.Length) break;

            int groupChars = 0;
            uint value = 0;

            while (groupChars < 5 && idx < code.Length)
            {
                char c = code[idx];
                if (IsWhite(c)) { idx++; continue; }

                if (c >= 128 || charMap[c] < 0)
                    throw new FormatException($"Invalid character：'{c}'");

                value = value * Radix + (uint)charMap[c];
                groupChars++;
                idx++;
            }

            int groupBytes = groupChars - 1;
            for (int k = groupBytes - 1; k >= 0; k--)
                bytes.Add((byte)(value >> (8 * k)));
        }

        return [.. bytes];
    }

    private static void WriteDigits(char[] output, ref int pos, uint value, int digits)
    {
        int end = pos + digits;
        for (int k = digits - 1; k >= 0; k--)
        {
            uint rem = value % Radix;
            value /= Radix;
            output[pos + k] = Chars[(int)rem];
        }
        pos = end;
    }

    private static byte[] Compress(byte[] data)
    {
        using var ms = new MemoryStream();
        using (var z = new DeflateStream(ms, System.IO.Compression.CompressionLevel.Optimal, leaveOpen: true))
        {
            z.Write(data, 0, data.Length);
        }
        return ms.ToArray();
    }

    private static byte[] Decompress(byte[] data)
    {
        using var inMs = new MemoryStream(data);
        using var z = new DeflateStream(inMs, CompressionMode.Decompress);
        using var outMs = new MemoryStream();

        z.CopyTo(outMs);
        return outMs.ToArray();
    }

    private static bool IsWhite(char c) => c < 128 && isWhite[c];

    private static string BuildAlphabet()
    {
        var sb = new StringBuilder(CharsCount);
        for (int c = 33; c <= 126; c++)
            if (c != ',' && c != '|') sb.Append((char)c);
        return sb.ToString();
    }

    private static int[] BuildMap()
    {
        var map = new int[128];
        Array.Fill(map, -1);
        for (int i = 0; i < Chars.Length; i++)
            map[Chars[i]] = i;
        return map;
    }

    private static bool[] BuildWhiteTable()
    {
        var table = new bool[128];
        table[' '] = true;
        table['\t'] = true;
        table['\r'] = true;
        table['\n'] = true;
        table['\f'] = true;
        table['\v'] = true;
        return table;
    }
}
