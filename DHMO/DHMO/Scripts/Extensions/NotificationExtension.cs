namespace DHMO.Extensions;

public static class NotificationExtension
{
    public static Image? WarningImage = new CacheSpriteLoader(() => UnityHelper.FindAsset<Sprite>("ICON-Timeout")!);

    public readonly static RemoteProcess<(string key, string message, VColor color, int sprtieId, bool playSound)> RpcAddLobbyNotification = new("AddLobbyNotificationMod", (message, _) =>
    {
        Image? image = null;
        switch (message.sprtieId)
        {
            case 0: break;
            case 1: image = WarningImage; break;
        }

        AddMessageNotification(message.key, message.message, message.color, image, message.playSound);
    });

    public readonly static RemoteProcess<(string key, string message)> RpcAddWarningNotification = new("AddWarningNotification", (message, _) => AddWarningNotification(message.key, message.message));

    public static void AddNotification(this DefinedAssignable assignable, string translationKey, params (string, string?)[] replaces)
    {
        string message = Language.Translate(translationKey).Color(assignable.Color);

        if (replaces.Length > 0)
        {
            foreach (var replace in replaces)
            {
                message = message.Replace(replace.Item1, replace.Item2);
            }
        }

        AddMessageNotification(assignable.Id.ToString(), message, VColor.Clear, null, false, m =>
        {
            m.Icon.gameObject.SetActive(false);
            m.gameObject.transform.SetLocalX(-0.225f);
            m.Text.text = $"{assignable.GetRoleIconTag(false, 120)} {m.Text.text}";
            m.Text.UseRoleIcon();
        });
    }

    public static void AddWarningNotification(string key, string message)
    {
        AddMessageNotification(key, message, AmongUsLLImpl.HudManagerInstance.Notifier.disconnectColor, WarningImage?.GetSprite(), true, message =>
        {
            message.Icon.transform.localScale = new VVector3(1.009f, 1.009f, 1.009f);
        });
    }

    public static void AddMessageNotification(string key, string message, VColor color, Image? sprite = null, bool playSound = true, Action<LobbyNotificationMessage>? onAddToQueue = null)
    {
        AddMessageNotification(key, message, color.ToUnityColor(), sprite?.GetSprite(), playSound, onAddToQueue);
    }

    public static void AddMessageNotification(string key, string message, UnityEngine.Color color, Sprite? sprite = null, bool playSound = true, Action<LobbyNotificationMessage>? onAddToQueue = null)
    {
        var notifier = AmongUsLLImpl.HudManagerInstance.Notifier;
        int messageKey = key.Sum(c => c);
        string text = $"<font=\"Barlow-Black SDF\" material=\"Barlow-Black Outline\">{message}</font>";

        bool isClear = color.Compare((UColor)VColor.Clear);

        if (notifier.lastMessageKey == messageKey && notifier.activeMessages.Count > 0)
            notifier.activeMessages[^1].UpdateMessage(text);
        else
        {
            notifier.lastMessageKey = messageKey;
            LobbyNotificationMessage newMessage = UnityEngine.Object.Instantiate<LobbyNotificationMessage>(notifier.notificationMessageOrigin, VVector3.Zero, UnityEngine.Quaternion.identity, notifier.transform);
            newMessage.transform.localPosition = new VVector3(0f, 0f, -2f);

            newMessage.SetUp(text, sprite ?? notifier.settingsChangeSprite, isClear ? notifier.settingsChangeColor : color, (Il2CppSystem.Action)(() => notifier.OnMessageDestroy(newMessage)));

            onAddToQueue?.Invoke(newMessage);
            notifier.ShiftMessages();
            notifier.AddMessageToQueue(newMessage);
        }

        if (playSound) AmongUsLLImpl.SoundManagerInstance.PlaySoundImmediate(notifier.settingsChangeSound, false, 1f, 1f, null);
    }
}