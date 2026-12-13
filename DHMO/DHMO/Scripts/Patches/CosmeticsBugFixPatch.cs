using Nebula.Modules.Cosmetics;

namespace DHMO.Patches;

[HarmonyPatch]
public static class CosmeticsBugFixPatch
{
    [HarmonyPatch(typeof(SetVisorMaterialPatch), nameof(SetVisorMaterialPatch.Postfix))]
    [HarmonyPrefix]
    public static bool SetVisorMaterialPrefix([HarmonyArgument(0)] VisorLayer layer)
    {
        return layer.AsBoolFast();
    }

    [HarmonyPatch(typeof(SkinLayerUpdateMaterialPatch), nameof(SkinLayerUpdateMaterialPatch.Prefix))]
    [HarmonyPrefix]
    public static bool SkinLayerUpdateMaterialPatchPrefix([HarmonyArgument(0)] SkinLayer layer)
    {
        return layer.AsBoolFast();
    }

    [HarmonyPatch(typeof(HatParentUpdateMaterialPatch), nameof(HatParentUpdateMaterialPatch.Prefix))]
    [HarmonyPrefix]
    public static bool HatParentUpdateMaterialPatchPrefix([HarmonyArgument(0)] HatParent parent)
    {
        return parent.AsBoolFast();
    }

    [HarmonyPatch(typeof(CosmeticsLayerGetBodySpriteMaskInteractionPatch), nameof(CosmeticsLayerGetBodySpriteMaskInteractionPatch.Prefix))]
    [HarmonyPrefix]
    public static bool CosmeticsLayerGetBodySpriteMaskInteractionPrefix([HarmonyArgument(0)] CosmeticsLayer layer)
    {
        return layer.AsBoolFast();
    }

    [HarmonyPatch(typeof(CosmeticsLayer), nameof(CosmeticsLayer.UpdateBodyMaterial))]
    [HarmonyPrefix]
    public static bool CosmeticsLayerUpdateBodyMaterialPrefix(CosmeticsLayer __instance)
    {
        return __instance.AsBoolFast();
    }

    [HarmonyPatch(typeof(SkinLayer), nameof(SkinLayer.UpdateMaterial))]
    [HarmonyPrefix]
    public static bool SkinLayerUpdateMaterialPrefix(SkinLayer __instance)
    {
        return __instance.AsBoolFast();
    }

    [HarmonyPatch(typeof(VisorLayer), nameof(VisorLayer.UpdateMaterial))]
    [HarmonyPrefix]
    public static bool VisorLayerUpdateMaterialPrefix(VisorLayer __instance)
    {
        return __instance.AsBoolFast();
    }

    [HarmonyPatch(typeof(HatParent), nameof(HatParent.UpdateMaterial))]
    [HarmonyPrefix]
    public static bool HatParentUpdateMaterialPrefix(HatParent __instance)
    {
        return __instance.AsBoolFast();
    }
}