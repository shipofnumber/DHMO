using Nebula.Patches;

namespace DHMO.Patches;

[HarmonyPatch]
[NebulaRPCHolder]
public static class MeetingHudExtensionPatch
{
    public static List<GameObject> RightContents { get; } = [];

    extension(MeetingHudExtension)
    {
        public static void AddRightContent(GameObject obj)
        {
            obj.transform.SetParent(MeetingHud.Instance.transform);
            obj.layer = LayerExpansion.GetUILayer();
            obj.transform.localPosition = new VVector3(4.625f, 1.4f - 1.2f * RightContents.Count, -40f);
            RightContents.Add(obj);
            MeetingHudExtension.ActionCoolDown = 0.8f;
        }
    }

    [HarmonyPatch(typeof(MeetingHudExtension), nameof(MeetingHudExtension.InitMeetingTimer))]
    [HarmonyPostfix]
    public static void InitMeetingTimerPostfix()
    {
        NebulaAPI.RunEvent(new MeetingStartingEvent());

        var adjudicatorMeetingManager = ModSingleton<AdjudicatorMeetingManager>.Instance;
        if (!adjudicatorMeetingManager.IsSpecialMeeting) return;

        MeetingHudExtension.DiscussionTimer = Mathn.Max(0f, adjudicatorMeetingManager.LastMeetingDiscussionTime);
        MeetingHudExtension.VotingTimer = Mathn.Max(15f, adjudicatorMeetingManager.LastMeetingVotingTime);

        GamePlayer.AllPlayers.Do(p => MeetingHudExtension.RemoveUsingAbilityMask(1 << p.PlayerId));
        MeetingHud.Instance.TitleText.GetComponent<TextTranslatorTMP>().Destroy();
    }

    [HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.Update))]
    [HarmonyPriority(Priority.High)]
    [HarmonyPrefix]
    public static void ResetTitlePostfix(MeetingHud __instance)
    {
        if (__instance.CurrentState is not MeetingHud.MeetingStates.NotVoted and not MeetingHud.MeetingStates.Voted)
            return;

        var adjudicatorMeetingManager = ModSingleton<AdjudicatorMeetingManager>.Instance;
        if (!adjudicatorMeetingManager.IsSpecialMeeting) return;

        __instance.TitleText.text = Language.Translate("role.evilAdjudicator.sacrificialExileTitle");
    }

    [HarmonyPatch(typeof(MeetingDestroyPatch), nameof(MeetingDestroyPatch.Postfix))]
    [HarmonyPrefix]
    public static bool MeetingHudOnDestoryPatch()
    {
        return false;
    }

    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.ResetForMeeting))]
    [HarmonyPrefix]
    public static bool ResetForMeetingPrefix(PlayerControl __instance)
    {
        if (!__instance.AsBoolFast()) return true;

        __instance.ModResetForMeeting(!MeetingHud.Instance.AsBoolFast());
        return false;
    }

    public static void ModResetForMeeting(this PlayerControl player, bool spawn = true)
    {
        if (!AmongUsLLImpl.TryGetShipStatus(out var ship)) return;

        if (!player.GetComponent<DummyBehaviour>().enabled)
        {
            player.MyPhysics.ExitAllVents();
            if (spawn)
            {
                ship.SpawnPlayer(player, GameData.Instance.PlayerCount, false);
            }
        }
        player.RemoveProtection();
        player.NetTransform.enabled = true;
        player.MyPhysics.ResetMoveState(true);

        foreach (var anim in player.currentRoleAnimations.GetFastEnumerator())
        {
            if (!anim.AsBoolFast())
            {
                player.logger.Error("Encountered a null Role Animation while destroying.", null);
                continue;
            }
            if (anim.gameObject.AsBoolFast(out var obj))
            {
                obj.Destroy();
            }
        }

        player.inMovingPlat = false;
        player.isKilling = false;
        player.currentRoleAnimations.Clear();
        if (player.cosmetics.CurrentPet.AsBoolFast(out var pet))
        {
            if (player.cosmetics.petHiddenByViper)
            {
                player.cosmetics.TogglePet(true);
                VVector2 vector = player.transform.position;
                if (ship is AirshipStatus)
                {
                    List<VVector2> list =
                    [
                        new VVector2(8.2f, 15.2f),
                        new VVector2(8.25f, 15.9f),
                        new VVector2(8.2f, 14.3f),
                        new VVector2(11f, 14.3f),
                        new VVector2(9.8f, 14.3f),
                        new VVector2(13f, 14.3f)
                    ];
                    vector = list[System.Random.Shared.Next(list.Count)];
                }
                pet.SetGettingPet(false, vector);
                return;
            }
            pet.SetGettingPet(false, pet.transform.position);
        }
    }
}