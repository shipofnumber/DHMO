using Nebula.Patches;

namespace DHMO.Patches;

[HarmonyPatch(typeof(MainMenuSetUpPatch), nameof(MainMenuSetUpPatch.Postfix))]
public static class MainMenuPatch
{
    public static void Postfix()
    {
        if (!MainMenuSetUpPatch.NebulaScreen.AsBoolFast(out var nebulaScreen)) return;
        var transform = nebulaScreen.transform;

        if (DebugTools.DebugMode && transform.TryFindChild(out var roomButton, transform.childCount - 1))
        {
            roomButton.gameObject.Destroy();
        }

        Application.targetFrameRate = 120;
    }
}
