using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Secp256k1Net;

namespace NostrPost.Nostr;

// kind 1 のテキスト投稿を1件作って、設定リレーへ並行送信する。それだけ。
internal static class NostrPoster
{
    // eHagaki/Rabbit合わせの既定値（実機でRabbit日本語TLへの表示を確認した4件）。
    // 日本リレー中心。設定画面・設定ファイルで変更できる。
    public static readonly string[] DefaultRelays =
    [
        "wss://nos.lol",
        "wss://relay-jp.nostr.wirednet.jp",
        "wss://yabu.me",
        "wss://r.kojira.io",
    ];

    public sealed record PostResult(int Accepted, int Total, string EventId, List<string> Errors);

    public static async Task<PostResult> PostAsync(
        byte[] secretKey,
        string content,
        IEnumerable<string> relays,
        CancellationToken cancellationToken = default)
    {
        var (xOnlyPubKey, _) = Secp256k1.CreateXOnlyPublicKey(secretKey);
        var pubkeyHex = Convert.ToHexString(xOnlyPubKey).ToLowerInvariant();
        var createdAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        // NIP-01: id は [0, pubkey, created_at, kind, tags, content] の sha256
        // 既定エンコーダは非ASCIIを \uXXXX 化するため、リレー側の再計算とidが一致しない。
        // UTF-8そのまま（最小限のエスケープのみ）でシリアライズする。
        var jsonOptions = new JsonSerializerOptions
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };
        // テスト中はclientタグを付けない（tagsは空）。
        // 最終提出時に ["client", "no_cmdpal"] を入れる。
        static JsonArray ClientTags() => new();

        var serialized = new JsonArray
        {
            0,
            pubkeyHex,
            createdAt,
            1,
            ClientTags(),
            content,
        }.ToJsonString(jsonOptions);
        var idBytes = SHA256.HashData(Encoding.UTF8.GetBytes(serialized));
        var eventId = Convert.ToHexString(idBytes).ToLowerInvariant();

        var auxRand = RandomNumberGenerator.GetBytes(32);
        var signature = Secp256k1.SignSchnorr(idBytes, secretKey, auxRand);

        var eventJson = new JsonObject
        {
            ["id"] = eventId,
            ["pubkey"] = pubkeyHex,
            ["created_at"] = createdAt,
            ["kind"] = 1,
            ["tags"] = ClientTags(),
            ["content"] = content,
            ["sig"] = Convert.ToHexString(signature).ToLowerInvariant(),
        };
        var message = new JsonArray { "EVENT", eventJson }.ToJsonString(jsonOptions);

        var relayList = relays
            .Select(r => r.Trim())
            .Where(r => r.StartsWith("wss://", StringComparison.OrdinalIgnoreCase)
                     || r.StartsWith("ws://", StringComparison.OrdinalIgnoreCase))
            .Distinct()
            .ToList();

        var tasks = relayList.Select(relay => SendToRelayAsync(relay, message, eventId, cancellationToken));
        var results = await Task.WhenAll(tasks);

        return new PostResult(
            results.Count(r => r.Ok),
            relayList.Count,
            eventId,
            results.Where(r => !r.Ok).Select(r => $"{r.Relay}: {r.Error}").ToList());
    }

    private static async Task<(string Relay, bool Ok, string Error)> SendToRelayAsync(
        string relay,
        string message,
        string eventId,
        CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(8));

        try
        {
            using var socket = new ClientWebSocket();
            await socket.ConnectAsync(new Uri(relay), timeout.Token);
            await socket.SendAsync(
                Encoding.UTF8.GetBytes(message),
                WebSocketMessageType.Text,
                endOfMessage: true,
                timeout.Token);

            var buffer = new byte[8192];
            while (true)
            {
                var received = await socket.ReceiveAsync(buffer, timeout.Token);
                var text = Encoding.UTF8.GetString(buffer, 0, received.Count);
                var node = JsonNode.Parse(text)?.AsArray();
                if (node is null || node.Count < 2)
                {
                    continue;
                }

                // ["OK", <event_id>, <true|false>, <message>]
                if (node[0]?.GetValue<string>() == "OK" && node[1]?.GetValue<string>() == eventId)
                {
                    var accepted = node.Count >= 3 && node[2]?.GetValue<bool>() == true;
                    var reason = node.Count >= 4 ? node[3]?.GetValue<string>() ?? string.Empty : string.Empty;
                    return (relay, accepted, accepted ? string.Empty : reason);
                }

                if (node[0]?.GetValue<string>() == "NOTICE")
                {
                    return (relay, false, node[1]?.GetValue<string>() ?? "NOTICE");
                }
            }
        }
        catch (Exception ex)
        {
            return (relay, false, ex.Message);
        }
    }
}
