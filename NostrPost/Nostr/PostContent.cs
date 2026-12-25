using System.Text;

namespace NostrPost.Nostr;

// 投稿本文の正規化と確認。一行投稿なので、貼り付けで混ざった改行や
// 制御文字は空白に置き換える。eHagakiと同様、本文の文字数上限は
// プロトコルにもクライアントにも無いため、通常の投稿を妨げない範囲で、
// 誤貼り付けやリレーのイベントサイズ上限への対策として大きな上限だけ設ける。
internal static class PostContent
{
    // Unicodeスカラー値（絵文字等のサロゲートペアは1文字）での上限。
    // 日本語10,000文字でもUTF-8で約30KBで、一般的なリレーの上限内。
    public const int MaxLength = 10_000;

    // 表示用タイトルは長すぎると候補表示が崩れるため切り詰める（本文はそのまま）。
    public const int MaxTitleLength = 80;

    public sealed record Result(string Text, int Length, string? Error)
    {
        public bool IsValid => Error is null;
    }

    public static Result Normalize(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return new Result(string.Empty, 0, "投稿する一行を入力してください");
        }

        var builder = new StringBuilder(raw.Length);
        foreach (var rune in raw.EnumerateRunes())
        {
            // 改行・タブ・制御文字・書式文字は空白に置き換える。
            // 通常の空白はそのまま残す（前後の空白は後で落とす）。
            var isSpaceLike = rune.Value != ' '
                && (Rune.IsWhiteSpace(rune) || Rune.IsControl(rune) || IsFormatCharacter(rune));
            builder.Append(isSpaceLike ? " " : rune.ToString());
        }

        var text = builder.ToString().Trim();
        var length = text.EnumerateRunes().Count();
        if (length > MaxLength)
        {
            return new Result(text, length, $"長すぎます（{length:N0}文字）。上限は{MaxLength:N0}文字です");
        }

        return text.Length == 0
            ? new Result(string.Empty, 0, "投稿する一行を入力してください")
            : new Result(text, length, null);
    }

    public static string TitleFor(string text)
    {
        var count = 0;
        var index = 0;
        foreach (var rune in text.EnumerateRunes())
        {
            if (count == MaxTitleLength)
            {
                return text[..index] + "…";
            }

            index += rune.Utf16SequenceLength;
            count++;
        }

        return text;
    }

    private static bool IsFormatCharacter(Rune rune)
    {
        // ゼロ幅スペース、方向制御、BOM等。見えない文字だけの投稿や
        // 表示を崩す文字を本文に残さない。ZWJ/ZWNJは絵文字合成に要るため残す。
        return rune.Value is
            0x200B or // zero width space
            0x200E or 0x200F or // LRM / RLM
            >= 0x202A and <= 0x202E or // bidi embeddings/overrides
            >= 0x2066 and <= 0x2069 or // bidi isolates
            0xFEFF; // BOM / zero width no-break space
    }
}
