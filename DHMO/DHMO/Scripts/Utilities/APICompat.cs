using System.Numerics;

namespace DHMO.Utilities;

[NebulaRPCHolder]
public static class APICompat
{
    // Property
    internal static Virial.Game.Player[] AlivePlayers => [.. GamePlayer.AllPlayers.Where(p => p.IsAlive)];
    static public VanillaAsset.VanillaAudioClip HnSRefreshClip { get; private set; } = new("CooldownRefresh");

    public static NebulaPreSpawnLocation[] AllPreLocations
    {
        get
        {
            byte mapId = NebulaAPI.AmongUs.MapId;
            var cand = NebulaPreSpawnLocation.Locations[mapId];

            if (cand.Length == 0) cand = [.. NebulaPreSpawnLocation.Locations[mapId].Where(l => l.VanillaIndex.HasValue)];

            return cand;
        }
    }
    
    public static bool Approximately(this float a, float b)
    {
        float tolerance = Math.Max(1e-6f * Math.Max(Math.Abs(a), Math.Abs(b)), 8f * float.Epsilon);

        return Math.Abs(b - a) < tolerance;
    }

    public static IEnumerator CoFadeFullScreen(this HudManager hudManager, VColor source, VColor target, Action callback, float duration = 0.2f, bool showLoader = false)
    {
        hudManager.GameLoadAnimation.SetActive(showLoader);
        if (hudManager.Chat.IsOpenOrOpening)
            hudManager.Chat.Close();

        var fullScreen = hudManager.FullScreen;
        var targetColor = target.ToUnityColor();

        if (fullScreen.gameObject.activeSelf && fullScreen.color == targetColor)
            yield break;

        fullScreen.gameObject.SetActive(true);
        callback.Invoke();

        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            if (!fullScreen.AsBoolFast())
                yield break;
            fullScreen.color = VColor.Lerp(source, target, t / duration).ToUnityColor();
            yield return null;
        }

        if (fullScreen.AsBoolFast())
        {
            fullScreen.color = targetColor;
            if (target.A < 0.05f)
            {
                fullScreen.gameObject.SetActive(false);
            }
        }
    }

    public static bool IsOutMeeting() => AmongUsUtil.InMeeting && MeetingHud.Instance.ModGameObject(false).LocalPosition.x > 15;

    public static bool ModAbilityMeetingButton() => AmongUsUtil.InMeeting && MeetingHud.Instance.CurrentState is not MeetingHud.MeetingStates.Animating and not MeetingHud.MeetingStates.Discussion and not MeetingHud.MeetingStates.Results and not MeetingHud.MeetingStates.Proceeding;

    public static UColor ShadeColor(this VColor color, float darkness = 0)
    {
        bool isDarker = darkness >= 0;
        if (!isDarker) darkness = -darkness;
        float weight = isDarker ? 0 : darkness;
        float r = (color.R + weight) / (darkness + 1);
        float g = (color.G + weight) / (darkness + 1);
        float b = (color.B + weight) / (darkness + 1);
        
        return new UColor(r, g, b, color.A);
    }

    extension<T>(EditableBitMask<T> mask)
    {
        public int Count => BitOperations.PopCount(mask.AsRawPattern);
    }
}