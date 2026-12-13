namespace DHMO.Patches;

public static class HandleTextHelper
{
    private struct VisibleChar
    {
        public char Char;
        public int EndIndex;
    }

    private static List<VisibleChar> ParseVisibleChars(string text)
    {
        var list = new List<VisibleChar>();
        int i = 0;
        while (i < text.Length)
        {
            if (text[i] == '<')
            {
                int close = text.IndexOf('>', i + 1);
                if (close < 0)
                {
                    list.Add(new VisibleChar { Char = text[i], EndIndex = i + 1 });
                    i++;
                    continue;
                }
                i = close + 1;
                continue;
            }
            list.Add(new VisibleChar { Char = text[i], EndIndex = i + 1 });
            i++;
        }
        return list;
    }

    private static string BuildSubstring(string text, List<VisibleChar> parsed, int count)
    {
        if (count <= 0) return string.Empty;
        if (count >= parsed.Count) return text;
        return text[..parsed[count - 1].EndIndex];
    }

    public static IEnumerator HandleText(ExileController exileController, float firstWaitTime, float animDuration)
    {
        yield return Effects.Wait(firstWaitTime);

        string fullText = exileController.completeString;
        var parsed = ParseVisibleChars(fullText);
        int len = parsed.Count;

        if (len == 0 || animDuration <= 0f)
        {
            exileController.Text.text = fullText;
            exileController.Text.gameObject.SetActive(true);
            yield break;
        }

        int last = 0;
        for (float t = 0f; t <= animDuration; t += FastMethods.GetDeltaTimeFast())
        {
            int target = Mathf.Clamp((int)(t / animDuration * len), 0, len);
            if (target > last)
            {
                exileController.Text.text = BuildSubstring(fullText, parsed, target);
                exileController.Text.gameObject.SetActive(true);
                for (int k = last; k < target; k++)
                {
                    if (parsed[k].Char != ' ')
                        AmongUsLLImpl.SoundManagerInstance.PlaySoundImmediate(exileController.TextSound, false, 0.8f, 1f, null);
                }
                last = target;
            }
            yield return null;
        }
        exileController.Text.text = fullText;
    }

    public static IEnumerator AirshipHandleText(AirshipExileController airshipExile, float firstWaitTime)
    {
        yield return Effects.Wait(firstWaitTime);
        if (airshipExile.initData != null && airshipExile.initData.outfit != null)
        {
            airshipExile.CloudSlowMo = 0.1f;
            airshipExile.PlayerSlowMo = 0.1f;
            AmongUsLLImpl.SoundManagerInstance.PlaySound(airshipExile.Stinger, false, 1f, null);
        }

        string fullText = airshipExile.completeString;
        var parsed = ParseVisibleChars(fullText);
        int len = parsed.Count;
        float dur = airshipExile.Duration * 0.5f;

        if (len == 0 || dur <= 0f)
        {
            airshipExile.Text.text = fullText;
            airshipExile.Text.gameObject.SetActive(true);
        }
        else
        {
            int last = 0;
            for (float t = 0f; t <= dur; t += FastMethods.GetDeltaTimeFast())
            {
                int target = Mathf.Clamp((int)(t / dur * len), 0, len);
                if (target > last)
                {
                    airshipExile.Text.text = BuildSubstring(fullText, parsed, target);
                    airshipExile.Text.gameObject.SetActive(true);
                    for (int k = last; k < target; k++)
                    {
                        if (parsed[k].Char != ' ')
                            AmongUsLLImpl.SoundManagerInstance.PlaySoundImmediate(airshipExile.TextSound, false, 0.8f, 1f, null);
                    }
                    last = target;
                }
                yield return null;
            }
            airshipExile.Text.text = fullText;
        }

        yield return Effects.Wait(1f);
        airshipExile.CloudSlowMo = 1f;
        airshipExile.PlayerSlowMo = 6f;
        yield return Effects.Wait(0.5f);

        if (airshipExile.initData?.confirmImpostor ?? false)
            airshipExile.ImpostorText.gameObject.SetActive(true);

        yield return Effects.Bloop(0f, airshipExile.ImpostorText.transform, 1f, 0.5f);
    }
}

[HarmonyPatch]
public static class ExileHandTextPatch
{
    static private ExileController._HandleText_d__21? exileCache = null;
    static private Il2CppSystem.Collections.IEnumerator? exileAlternativeCoroutine = null;

    [HarmonyPatch(typeof(ExileController._HandleText_d__21), nameof(ExileController._HandleText_d__21.MoveNext))]
    [HarmonyPrefix]
    static bool ExileHandleTextPrefix(ExileController._HandleText_d__21 __instance, ref bool __result)
    {
        if (exileCache != __instance)
        {
            exileCache = __instance;
            exileAlternativeCoroutine = HandleTextHelper.HandleText(__instance.__4__this, __instance.firstWaitTime, __instance.animDuration).WrapToIl2Cpp();
        }

        if (exileAlternativeCoroutine != null)
        {
            __result = exileAlternativeCoroutine.MoveNext();
            __instance.__2__current = exileAlternativeCoroutine.Current;

            return false;
        }

        return true;
    }

    static private AirshipExileController._HandleText_d__12? airshipExileCache = null;
    static private Il2CppSystem.Collections.IEnumerator? airshipAlternativeCoroutine = null;

    [HarmonyPatch(typeof(AirshipExileController._HandleText_d__12), nameof(AirshipExileController._HandleText_d__12.MoveNext))]
    [HarmonyPrefix]
    static bool AirshipExileHandleTextPrefix(AirshipExileController._HandleText_d__12 __instance, ref bool __result)
    {
        if (airshipExileCache != __instance)
        {
            airshipExileCache = __instance;
            airshipAlternativeCoroutine = HandleTextHelper.AirshipHandleText(__instance.__4__this, __instance.firstWaitTime).WrapToIl2Cpp();
        }

        if (airshipAlternativeCoroutine != null)
        {
            __result = airshipAlternativeCoroutine.MoveNext();
            __instance.__2__current = airshipAlternativeCoroutine.Current;

            return false;
        }

        return true;
    }
}
