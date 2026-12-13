namespace DHMO.Patches;

[HarmonyPatch]
public static class CertificationPatch
{
    [HarmonyPatch(typeof(UncertifiedPlayer), nameof(UncertifiedPlayer.Reject))]
    public static void Postfix(UncertifiedPlayer __instance, UncertifiedReason reason)
    {
        if (!AmongUsLLImpl.AmongUsClientInstance.AmHost || !__instance.MyControl.AsBoolFast(out var player) || player.AmHost()) return;
        NotificationExtension.RpcAddWarningNotification.Invoke((player.Data.PlayerId.ToString(), Language.Translate("certification.notification").Replace("%REASON%", Language.Translate(UncertifiedPlayer.ReasonToTranslationKey(reason))).Replace("%PLAYER%", player.Data.PlayerName)));
    }
}