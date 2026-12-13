using Cpp2IL.Core.Extensions;
using DHMO.Roles.Abilities;
using Virial.Runtime;

namespace DHMO;

[NebulaPreprocess(PreprocessPhase.PostFixStructure)]
public class DHMOAddon
{
    internal static Harmony? Harmony => DHMOHarmonyPatch.harmony;
    static void Preprocess(NebulaPreprocessor preprocessor)
    {
        NebulaGameEnd.RegisterWinCondTip(AddonGameTags.JournalistEnd, () => ((ISpawnable)Journalist.MyRole).CanSpawnInCurrentGame, "journalist");
        NebulaGameEnd.RegisterWinCondTip(AddonGameTags.LoveTriangleEnd, () => ((ISpawnable)Lover.MyRole).CanSpawnInCurrentGame && !Lover.AvengerModeOption && HydrogenGameManager.TriangleModeOption, "loveTriangle");
        NebulaGameEnd.RegisterWinCondTip(AddonGameTags.PelicanEnd, () => ((ISpawnable)Pelican.MyRole).CanSpawnInCurrentGame, "pelican.devour");
        NebulaGameEnd.RegisterWinCondTip(AddonGameTags.PelicanEnd, () => ((ISpawnable)Pelican.MyRole).CanSpawnInCurrentGame && Pelican.InvokePelicanHunt, "pelican.huntOver");
        NebulaGameEnd.RegisterWinCondTip(AddonGameTags.RavenEnd, () => ((ISpawnable)Raven.MyRole).CanSpawnInCurrentGame, "raven");
        NebulaGameEnd.RegisterWinCondTip(NebulaGameEnds.ScarletGameEnd, () => ((ISpawnable)Scarlet.MyRole).CanSpawnInCurrentGame && ScarletLoversCriteria.ScarletLoversWinOption, "scarlet.solo");
    }

    static DHMOAddon()
    {
        GeneralConfigurations.MeetingOptions.AppendConfiguration(RoleMarkAbility.CanUseMark);
    }
}

[NebulaPreprocess(PreprocessPhase.PostLoadAddons)]
file class DHMOHarmonyPatch
{
    internal static Harmony? harmony;

    static void Preprocess(NebulaPreprocessor preprocessor)
    {
        harmony = new("DHMO");
        harmony.PatchAll();
    }
}

[NebulaPreprocess(PreprocessPhase.PostLoadAddons)]
public static class DHMOAsset
{
    public static AssetBundle AddonBundle { get; private set; } = null!;

    public static AudioClip ChildSingingScaryMelodyMusic { get; private set; } = null!;
    public static AudioClip DuckIntroSound { get; private set; } = null!;
    public static AudioClip PelicanIntroSound { get; private set; } = null!;
    public static AudioClip RavenIntroSound { get; private set; } = null!;
    public static AudioClip SillyGooseIntroSound { get; private set; } = null!;
    public static AudioClip VultureIntroSound { get; private set; } = null!;

    private static T Load<T>(string path) where T : UnityEngine.Object => AddonBundle.LoadAsset<T>(path).MarkDontUnload();
    public static IEnumerator Preprocess(NebulaPreprocessor preprocessor)
    {
        yield return preprocessor;

        var stream = NebulaAPI.AddonAsset.GetResource("Asset/dhmo_asset")?.AsStream();
        if (stream == null) yield break;

        try
        {
            AddonBundle = AssetBundle.LoadFromMemory(stream.ReadBytes());
            ChildSingingScaryMelodyMusic = Load<AudioClip>("ChildSingingScaryMelody.wav");
            DuckIntroSound = Load<AudioClip>("duckintro.wav");
            PelicanIntroSound = Load<AudioClip>("pelicanIntroSound.wav");
            RavenIntroSound = Load<AudioClip>("ravenIntroSound.wav");
            SillyGooseIntroSound = Load<AudioClip>("sillyGooseIntroSound.wav");
            VultureIntroSound = Load<AudioClip>("vultureIntro.wav");
        }
        catch(Exception ex)
        {
            DLog.Log(ex);
        }
    }
}

public class DLog
{
    static Virial.Logging.ILogger Logger { get; } = NebulaAPI.Logging.NebulaLogger("DHMO");

    public static void Log(object message)
    {
        var text = message?.ToString() ?? string.Empty;
        Logger.Message(text);
    }
}