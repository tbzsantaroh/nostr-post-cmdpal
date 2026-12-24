namespace NostrPost;

// 切り分け用簡易ログ。ユーザープロファイル直下 nostr-post-cmdpal.log へ追記する。
// 秘密鍵の値は書かない。ログ失敗で本処理は止めない。
internal static class DebugLog
{
    public static void Write(string message)
    {
        try
        {
            var dir = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            var path = Path.Combine(dir, "nostr-post-cmdpal.log");
            File.AppendAllText(path, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {message}\n");
        }
        catch
        {
            // ログ失敗で本処理を止めない
        }
    }
}
