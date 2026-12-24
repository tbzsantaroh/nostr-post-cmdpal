namespace NostrPost.Nostr;

// nsec1... (bech32) と 64桁hex の両方を受け付けて 32byte の秘密鍵にする。
internal static class Bech32
{
    private const string Charset = "qpzry9x8gf2tvdw0s3jn54khce6mua7l";

    public static byte[]? ParseSecretKey(string input)
    {
        var text = input.Trim();
        if (text.Length == 64 && text.All(Uri.IsHexDigit))
        {
            return Convert.FromHexString(text);
        }

        if (!text.StartsWith("nsec1", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var decoded = Decode(text.ToLowerInvariant());
        if (decoded is not { Hrp: "nsec" } data)
        {
            return null;
        }

        var bytes = ConvertBits(data.Data, 5, 8, pad: false);
        return bytes is { Length: 32 } ? bytes : null;
    }

    private static (string Hrp, byte[] Data)? Decode(string bech32)
    {
        var pos = bech32.LastIndexOf('1');
        if (pos < 1 || pos + 7 > bech32.Length)
        {
            return null;
        }

        var hrp = bech32[..pos];
        var values = new List<byte>();
        foreach (var c in bech32[(pos + 1)..])
        {
            var v = Charset.IndexOf(c);
            if (v < 0)
            {
                return null;
            }

            values.Add((byte)v);
        }

        if (!VerifyChecksum(hrp, values))
        {
            return null;
        }

        return (hrp, values.Take(values.Count - 6).ToArray());
    }

    private static bool VerifyChecksum(string hrp, List<byte> data)
    {
        var values = new List<int>();
        foreach (var c in hrp)
        {
            values.Add(c >> 5);
        }

        values.Add(0);
        foreach (var c in hrp)
        {
            values.Add(c & 31);
        }

        values.AddRange(data.Select(b => (int)b));
        return Polymod(values) == 1;
    }

    private static int Polymod(List<int> values)
    {
        int[] gen = [0x3b6a57b2, 0x26508e6d, 0x1ea119fa, 0x3d4233dd, 0x2a1462b3];
        var chk = 1;
        foreach (var v in values)
        {
            var top = chk >> 25;
            chk = ((chk & 0x1ffffff) << 5) ^ v;
            for (var i = 0; i < 5; i++)
            {
                if (((top >> i) & 1) == 1)
                {
                    chk ^= gen[i];
                }
            }
        }

        return chk;
    }

    private static byte[]? ConvertBits(byte[] data, int fromBits, int toBits, bool pad)
    {
        var acc = 0;
        var bits = 0;
        var result = new List<byte>();
        var maxv = (1 << toBits) - 1;
        foreach (var value in data)
        {
            acc = (acc << fromBits) | value;
            bits += fromBits;
            while (bits >= toBits)
            {
                bits -= toBits;
                result.Add((byte)((acc >> bits) & maxv));
            }
        }

        if (pad)
        {
            if (bits > 0)
            {
                result.Add((byte)((acc << (toBits - bits)) & maxv));
            }
        }
        else if (bits >= fromBits || ((acc << (toBits - bits)) & maxv) != 0)
        {
            return null;
        }

        return result.ToArray();
    }
}
