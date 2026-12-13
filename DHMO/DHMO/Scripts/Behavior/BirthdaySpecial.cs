/*using Il2CppInterop.Runtime.Injection;

namespace DHMO.Behaviour;

public class BirthdaySpecial(nint ptr) : MonoBehaviour(ptr)
{
    static BirthdaySpecial() => ClassInjector.RegisterTypeInIl2Cpp<BirthdaySpecial>();

    private readonly static NetworkedPlayerInfo.PlayerOutfit waterOutfit = new()
    {
        ColorId = 0,
        HatId = "hat_wallcap",
        SkinId = "skin_bsb2_scarfYellowGreen",
        VisorId = "visor_Plsno"
    };

    void Start()
    {
        VColor mainColor = new(212, 231, 255);
        VColor backColor = new(106, 116, 128);
        VColor visorColor = new(149, 202, 220);

        var playerDisplay = VanillaAsset.GetPlayerDisplay();

        playerDisplay.transform.localPosition = new VVector3(0.04f, 3.04f, 0.003f);
        playerDisplay.UpdateFromPlayerOutfit(waterOutfit, false, false);

        SetCosmeticsColors(playerDisplay.Cosmetics, mainColor, backColor, visorColor);
    }

    static void SetCosmeticsColors(CosmeticsLayer cosmetics, VColor bodyColor, VColor backColor, VColor visorColor)
    {
        void SetColors(Renderer renderer)
        {
            renderer.sharedMaterial.SetColor(PlayerMaterial.BackColor, backColor.ToUnityColor());
            renderer.sharedMaterial.SetColor(PlayerMaterial.BodyColor, bodyColor.ToUnityColor());
            renderer.sharedMaterial.SetColor(PlayerMaterial.VisorColor, visorColor.ToUnityColor());
        }

        SetColors(cosmetics.currentBodySprite.BodySprite);
    }
}

[HarmonyPatch(typeof(MapDecor), nameof(MapDecor.Awake))]
public static class MapDecorPatch
{
    public static void Postfix(MapDecor __instance)
    {
        if (NebulaAPI.AmongUs.MapId != 1) return;

        if (DGameManager.IsBirthday) __instance.AllDecor[1].gameObject.SetActive(true);
    }
}*/