namespace DHMO.Patches;

[HarmonyPatch(typeof(RPCRouter), nameof(RPCRouter.SendRpc))]
static class RPCSendPatch
{
    private static bool Prefix()
    {
        return AmongUsLLImpl.TryGetAmongUsClientInstance(out var client) && client.AsBoolFast();
    }
}