namespace DHMO.Patches;

[HarmonyPatch(typeof(ModAbilityButtonImpl))]
public static class ModAbilityButtonPatch
{
    private static Sprite? commsDownSprite = UnityHelper.FindAsset<Sprite>("commsdown"); 

    [HarmonyPatch(MethodType.Constructor, [typeof(bool), typeof(bool), typeof(int), typeof(bool)])]
    [HarmonyPostfix]
    public static void Postfix(ModAbilityButtonImpl __instance)
    {
        if (commsDownSprite == null || !HydrogenGameManager.CommsEffectEnhancementOption) return;

        ActionButton vanillaButton = __instance.VanillaButton;

        var commsdown = vanillaButton.AddOverlay(commsDownSprite, 10f);
        commsdown.gameObject.name = "CoomsDown";
        
        vanillaButton.gameObject.AddComponent<ScriptBehaviour>().UpdateHandler += () =>
        {
            bool shouldActive = GamePlayer.LocalPlayer != null && AmongUsUtil.InCommSab && GamePlayer.LocalPlayer.IsCrewmate && !GamePlayer.LocalPlayer.IsMadmate && __instance.TryFindRegistered<RuntimeRole>(out _);

            if (!commsdown.gameObject.activeSelf && shouldActive)
            {
                commsdown.gameObject.SetActive(true);
            }
            else if (commsdown.gameObject.activeSelf && !shouldActive)
            {
                commsdown.gameObject.SetActive(false);
            }
        };
        commsdown.gameObject.SetActive(false);
    }

    [HarmonyPatch(nameof(ModAbilityButtonImpl.IsAvailableUnsafe), MethodType.Getter)]
    [HarmonyPostfix]
    public static void AvailablePostfix(ModAbilityButtonImpl __instance, ref bool __result)
    {
        if (!HydrogenGameManager.CommsEffectEnhancementOption) return;
        if (GamePlayer.LocalPlayer != null && AmongUsUtil.InCommSab && GamePlayer.LocalPlayer.IsCrewmate && !GamePlayer.LocalPlayer.IsMadmate)
        {
            if (__instance.TryFindRegistered<RuntimeRole>(out _))
            {
                __result = false;
            }
        }
    }

    [HarmonyPatch(nameof(ModAbilityButtonImpl.OnHudUpdate))]
    [HarmonyPrefix]
    public static bool HudUpdatePrefix(ModAbilityButtonImpl __instance)
    {
        var localPlayer = GamePlayer.LocalPlayer;
        if (localPlayer == null) return true;

        if (!localPlayer.TryGetAbility<Overclocker.Ability>(out var ability) ||
            (ability.killButton != __instance && ability.overTimeButton != __instance)) return true;
        
        __instance.UpdateVisibility();

        __instance.OnUpdate?.Invoke(__instance);

        if (__instance is { EffectActive: true, EffectTimer: not { IsProgressing: true } }) __instance.InactivateEffect();

        __instance.VanillaButton.SetCooldownFill(__instance.CurrentTimer?.Percentage ?? 0f);

        string timerText = __instance.CurrentTimer?.TimerText ?? "";
        __instance.cooldownTextObserver.Set(timerText);
        __instance.cooldownTextColorObserver.Set(__instance.EffectActive);

        if ((__instance.keyCode?.KeyDownInGame ?? false) || (__instance.canUseByMouseClick && __instance.CheckMouseClick() && !AmongUsUtil.UsingMouseMovement)) __instance.DoClick();
        if (__instance.subKeyCode?.KeyDownInGame ?? false) __instance.DoSubClick();

        return false;

    }
}