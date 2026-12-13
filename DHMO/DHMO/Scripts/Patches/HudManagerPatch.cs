using Nebula.Patches;

namespace DHMO.Patches;

[HarmonyPatch]
public static class HudManagerPatch
{
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Start))]
    [HarmonyPostfix]
    public static void HudManagerStartPostfix(HudManager __instance)
    {
        __instance.Chat.chatBubblePool.poolSize = HydrogenGameManager.NumOfChatHistory;

        if (__instance.gameObject.transform.TryFindChild(out var infoPane, "LobbyInfoPane") && infoPane.TryGetComponent<AspectPosition>(out var aspectPosition))
        {
            infoPane.localScale = new VVector3(0.4598f, 0.4598f, 0.5598f);
            aspectPosition.DistanceFromEdge = new VVector3(0.11f, 1.0953f, -10);
        }
    }

    [HarmonyPatch(typeof(DelayPlayDropshipAmbiencePatch), nameof(DelayPlayDropshipAmbiencePatch.Postfix))]
    [HarmonyPostfix]
    static void DelayPlayDropshipAmbiencePatchPostfix()
    {
        HudManager hud = AmongUsLLImpl.HudManagerInstance;

        if (hud.gameObject.transform.TryFindChild(out var logoHolder, "NebulaLogoHolder"))
        {
            logoHolder.localScale = new VVector3(0.8f, 0.8f, 1f);
            logoHolder.localPosition = new VVector3(-4.3833f, 2.74f);
        }
    }

    static HudManagerPatch()
    {
        ClientOption.AllOptions[ClientOption.ClientOptionType.SmallHud].OnValueChanged += () =>
        {
            if (!AmongUsLLImpl.HudManagerInstance.AsBoolFast()) return;

            var value = ClientOption.GetValue(ClientOption.ClientOptionType.SmallHud) == 1;
            ResizeUpperRightButtons(ModSingleton<UpperRightButtons>.Instance, value);
        };
    }

    static VVector3 buttonOriginalScale = new(1.2f, 1.2f, 1f);
    static VVector3 listOriginalScale = new(0.3224f, 0.3224f, 1.2896f);
    static Coroutine? resizeRoutine;
    private const float normalScaleFactor = 0.85f;
    private const float smallScaleFactor = 0.75f;
    private const float animationDuration = 0.1f;
    static MultiImage? ruleButtonImage = NebulaAPI.AddonAsset.GetResource("UpperRuleButton.png")?.AsMultiImage(3, 1);

    [HarmonyPatch(typeof(UpperRightButtons), nameof(UpperRightButtons.SetUp))]
    [HarmonyPostfix]
    private static void SetUpPostfix(UpperRightButtons __instance)
    {
        if (ruleButtonImage != null)
        {
            __instance.Register(new CustomUpperRightContent(100, ruleButtonImage.AsLoader(0), ruleButtonImage.AsLoader(1), ruleButtonImage.AsLoader(2), () =>
            {
                if (!AmongUsLLImpl.TryGetAmongUsClientInstance(out var auClient)) return;

                if (RuleManager.Instance is not { } manager) return;

                LobbyRule? currentRule = manager.CurrentRule;
                byte localPlayerId = AmongUsLLImpl.LocalPlayer.PlayerId;

                string? content = RuleHelper.GetLobbyRuleContent(currentRule);

                if (!auClient.AmHost)
                {
                    if (auClient.GameState != InnerNet.InnerNetClient.GameStates.Started)
                        RuleHelper.RpcRequestRule.Invoke(localPlayerId);
                    else
                    {
                        RuleHelper.GenerateClientRuleScreen(currentRule?.Title, content);
                    }

                    return;
                }
                else if (auClient.GameState == InnerNet.InnerNetClient.GameStates.Started)
                {
                    RuleHelper.GenerateClientRuleScreen(currentRule?.Title, content);
                    return;
                }

                RuleHelper.GenerateRuleManagementScreen();
            }, () => AmongUsLLImpl.TryGetAmongUsClientInstance(out var auClient) && (auClient.GameState != InnerNet.InnerNetClient.GameStates.Started || RuleManager.Instance?.CurrentRule != null), () => RuleHelper.IsShown));
        }
        ResizeUpperRightButtons(__instance, ClientOption.GetValue(ClientOption.ClientOptionType.SmallHud) == 1, true);
    }

    private static void ResizeUpperRightButtons(UpperRightButtons upperRightButtons, bool small, bool init = false)
    {
        if (!AmongUsLLImpl.HudManagerInstance.AsBoolFast()) return;
        AspectPosition holder = upperRightButtons.holder;
        Transform holderTransform = holder.transform;
        Transform chatTransform = AmongUsLLImpl.HudManagerBridge.Chat.chatButton.transform;
        Transform settingsTransform = AmongUsLLImpl.HudManagerInstance.SettingsButton.transform;
        Transform mapTransform = AmongUsLLImpl.HudManagerBridge.MapButton.transform;
        Transform? listTransform = FriendsListManager.InstanceExists && !TutorialManager.InstanceExists
            ? FriendsListManager.Instance.FriendsListButton.transform.GetChild(0) : null;

        var targetEdge = small ? new VVector3(0.4f, 0.4f, -400f) : new VVector3(0.45f, 0.45f, -400f);
        var targetFactor = small ? smallScaleFactor : normalScaleFactor;

        if (resizeRoutine != null)
        {
            NebulaManager.Instance.StopCoroutine(resizeRoutine);
            resizeRoutine = null;
        }
        if (init)
        {
            holder.DistanceFromEdge = targetEdge;
            ApplyScales(holderTransform, chatTransform, settingsTransform, mapTransform, listTransform, targetFactor);
            return;
        }
        resizeRoutine = NebulaManager.Instance.StartCoroutine(AnimateScale(holder, targetEdge,
            holderTransform, chatTransform, settingsTransform, mapTransform, listTransform, targetFactor).WrapToIl2Cpp());
    }

    private static void ApplyScales(Transform holder, Transform chat, Transform settings, Transform map, Transform? list, float factor)
    {
        holder.localScale = Scaled(VVector3.One, factor);
        chat.localScale = Scaled(buttonOriginalScale, factor);
        settings.localScale = Scaled(buttonOriginalScale, factor);
        map.localScale = Scaled(buttonOriginalScale, factor);
        list?.localScale = Scaled(listOriginalScale, factor);
    }

    private static VVector3 Scaled(VVector3 original, float factor) =>
        new(original.x * factor, original.y * factor, original.z * factor);

    static IEnumerator AnimateScale(AspectPosition holder, VVector3 targetEdge, Transform holderTransform, Transform chatTransform, Transform settingsTransform, Transform mapTransform, Transform? listTransform, float targetFactor)
    {
        var startEdge = holder.DistanceFromEdge;
        var startFactor = holderTransform.localScale.x;
        for (float t = 0f; t < animationDuration; t += FastMethods.GetDeltaTimeFast())
        {
            var k = Mathn.SmoothStep(0f, 1f, t / animationDuration);
            holder.DistanceFromEdge = VVector3.Lerp(startEdge, targetEdge, k);
            ApplyScales(holderTransform, chatTransform, settingsTransform, mapTransform, listTransform,
                startFactor + (targetFactor - startFactor) * k);
            yield return null;
        }
        holder.DistanceFromEdge = targetEdge;
        ApplyScales(holderTransform, chatTransform, settingsTransform, mapTransform, listTransform, targetFactor);
        resizeRoutine = null;
    }
}