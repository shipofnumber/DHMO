using Nebula.Patches;

namespace DHMO.Patches;

[HarmonyPatch]
public static class PlayerPatches
{
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.CanMove), MethodType.Getter)]
    [HarmonyPrefix]
    public static bool PlayerCanMovePatch(PlayerControl __instance, ref bool __result)
    {
        if (Minigame.Instance.AsBoolFast() || TextField.AnyoneValid || !Nebula.Patches.PlayerCanMovePatch.CameraAllowMoving() || !__instance.moveable || __instance.MyPhysics.DoingCustomAnimation
            || AmongUsLLImpl.HudManagerBridge.Chat.IsOpenOrOpening
            || AmongUsLLImpl.HudManagerInstance.KillOverlay.IsOpen
            || AmongUsLLImpl.HudManagerInstance.GameMenu.IsOpen) return true;

        var modInfo = __instance.GetModInfo();
        if (modInfo != null && !__result && APICompat.IsOutMeeting() && !modInfo.IsTeleporting &&
            (modInfo.Role is Raven.Instance || modInfo.TryGetAbility<LucidDreamer.Ability>(out _)))
        {
            __result = true;
            return false;
        }

        return true;
    }

    [HarmonyPatch(typeof(PlayerDisconnectPatch), nameof(PlayerDisconnectPatch.Postfix))]
    [HarmonyPrefix]
    static bool DisconnectedPrefix([HarmonyArgument(1)] PlayerControl player)
    {
        if (NebulaGameManager.Instance?.GameState < NebulaGameStates.Initialized) return false;

        var modInfo = player.GetModInfo()?.Unbox();
        if (modInfo == null) return false;

        modInfo.IsDisconnected = true;

        if (modInfo.MyState == null || modInfo.MyState == PlayerStates.Alive)
        {
            modInfo.MyState = PlayerState.Disconnected;
        }

        GameOperatorManager.Instance?.Run(new PlayerDisconnectEvent(modInfo), true);
        NebulaGameManager.Instance?.GameStatistics.RecordEvent(new GameStatistics.Event(GameStatistics.EventVariation.Disconnect, player.PlayerId, 0) { RelatedTag = EventDetail.Disconnect });

        return false;
    }

    [HarmonyPatch(typeof(PlayerModInfo), nameof(PlayerModInfo.GetStateText))]
    [HarmonyPostfix]
    static void GetStateTextPostfix(PlayerModInfo __instance, ref string __result)
    {
        if (__instance.MyState != null && __instance.IsDisconnected && __instance.MyState != PlayerState.Disconnected)
        {
            string newText = __result.Replace(__instance.MyState.Text, Language.Translate(__instance.MyState.TranslationKey).Color(Virial.Color.Gray));
            __result = newText;
        }
    }

    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.CmdReportDeadBody))]
    [HarmonyPriority(100)]
    [HarmonyPrefix]
    public static bool ReportDeadBodyPatch(PlayerControl __instance, NetworkedPlayerInfo target)
    {
        if (NebulaGameManager.Instance == null || target == null) return true;
        if (ModSingleton<TimeHuntManager>.Instance.IsAnyTimeRun) return false;

        try
        {
            var reporter = __instance.GetModInfo();
            var reported = target.Object.GetModInfo();

            if (reporter == null || reported == null || reporter.Role.GetAbility<Bomber.Ability>() == null)
                return true;

            if (!(reported.Role.GetAbility<Bait.Ability>() != null || reported.Modifiers.Any(m => m.Modifier.InternalName.Contains("bait")))) return true;

            int reportDelay = NebulaAPI.Configurations.GetSharableVariable<int>("options.role.bait.reportDelay")?.Value ?? 0;
            int dispersion = NebulaAPI.Configurations.GetSharableVariable<int>("options.role.bait.reportDelayDispersion")?.Value ?? 0;

            float totalDelay = reportDelay + dispersion;
            float threshold = Mathn.Min(0.5f, totalDelay + 1f);
            float deathTime = reported.DeathTime ?? NebulaGameManager.Instance.CurrentTime;

            return NebulaGameManager.Instance.HavePassed(deathTime, threshold);
        }
        catch (Exception ex)
        {
            DLog.Log(ex);
        }

        return true;
    }

    [HarmonyPatch(typeof(PlayerPhysics), "HandleAnimation"), HarmonyPrefix]
    public static void PlayerHandleAnimationPatch(PlayerPhysics __instance, ref bool amDead)
    {
        if (!amDead && NebulaAPI.CurrentGame != null)
        {
            PlayerControl playerControl = __instance.myPlayer;
            var player = playerControl.GetModInfo();
            if (player == null) return;

            bool outMeet = player.IsLeavingMeeting;
            bool forceGhost = false;

            if (player?.Role is Raven.Instance)
            {
                forceGhost = outMeet || Raven.Instance.IsInRavenTime;
            }

            if (forceGhost)
            {
                amDead = true; 
            }
        }
    }
}