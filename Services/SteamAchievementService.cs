using System.IO;
using System.Threading;
using Steamworks;

namespace LongYinEditor.Services;

public static class SteamAchievementService
{
    private const uint LongYinAppId = 3202030;
    private static bool _initialized;
    private static bool _statsReceived;
    private static Callback<UserStatsReceived_t>? _statsReceivedCallback;

    private static bool EnsureInitialized()
    {
        if (_initialized) return true;

        // steam_appid.txt is shipped via csproj Content/CopyToOutputDirectory and tells
        // Steam which game to associate this process with. If it's missing for any reason
        // (xcopy deploy etc.) write a fallback next to the running exe.
        try
        {
            var appIdFile = Path.Combine(AppContext.BaseDirectory, "steam_appid.txt");
            if (!File.Exists(appIdFile))
                File.WriteAllText(appIdFile, LongYinAppId.ToString());
        }
        catch { }

        try
        {
            if (!SteamAPI.Init()) return false;
        }
        catch
        {
            return false;
        }

        _statsReceivedCallback ??= Callback<UserStatsReceived_t>.Create(_ => _statsReceived = true);
        SteamUserStats.RequestCurrentStats();

        // Pump callbacks until we've received stats (or timeout). Without stats the
        // achievement list is empty and SetAchievement silently no-ops.
        for (int i = 0; i < 30 && !_statsReceived; i++)
        {
            SteamAPI.RunCallbacks();
            Thread.Sleep(100);
        }

        _initialized = true;
        return true;
    }

    public static (bool ok, int unlocked, int total, string? error) UnlockAll()
    {
        if (!EnsureInitialized())
            return (false, 0, 0, "Steam API init failed. Make sure Steam is running and you own 龙胤立志传.");

        if (!_statsReceived)
            return (false, 0, 0, "Timed out waiting for Steam stats. Try again with Steam in the foreground.");

        try
        {
            uint count = SteamUserStats.GetNumAchievements();
            int unlocked = 0;
            for (uint i = 0; i < count; i++)
            {
                var apiName = SteamUserStats.GetAchievementName(i);
                if (string.IsNullOrEmpty(apiName)) continue;

                // Skip ones already achieved so we don't trigger the toast popup again.
                if (SteamUserStats.GetAchievement(apiName, out bool already) && already) continue;

                if (SteamUserStats.SetAchievement(apiName))
                    unlocked++;
            }

            SteamUserStats.StoreStats();
            // Pump a couple of callbacks so the StoreStats request actually flushes.
            for (int i = 0; i < 5; i++)
            {
                SteamAPI.RunCallbacks();
                Thread.Sleep(80);
            }

            return (true, unlocked, (int)count, null);
        }
        catch (Exception ex)
        {
            return (false, 0, 0, ex.Message);
        }
    }

    public static void Shutdown()
    {
        if (!_initialized) return;
        try { SteamAPI.Shutdown(); } catch { }
        _initialized = false;
        _statsReceived = false;
    }
}
