namespace DHMO.Extensions;

public static class ChatExtension
{
    private static void AddChatBubble(ChatController chatController, PlayerControl sourcePlayer, string chatText, bool censor, Action<ChatBubble, bool> configureBubble)
    {
        ChatBubble pooledBubble = chatController.GetPooledBubble();

        try
        {
            pooledBubble.transform.SetParent(chatController.scroller.Inner);
            pooledBubble.transform.localScale = VVector3.One;
             
            if (sourcePlayer.AmOwner)
                pooledBubble.SetRight();
            else
                pooledBubble.SetLeft();

            var didVote = MeetingHud.Instance.AsBoolFast(out var meetingHud) && meetingHud.DidVote(sourcePlayer.PlayerId);

            configureBubble(pooledBubble, didVote);

            if (censor && AmongUs.Data.DataManager.Settings.Multiplayer.CensorChat == true)
                chatText = BlockedWords.CensorWords(chatText, false);

            pooledBubble.SetText(chatText);
            pooledBubble.AlignChildren();
            chatController.AlignAllBubbles();

            if (!chatController.IsOpenOrOpening && chatController.notificationRoutine == null)
                chatController.notificationRoutine = chatController.StartCoroutine(chatController.BounceDot());

            if (!sourcePlayer.AmOwner && !chatController.IsOpenOrOpening)
            {
                var soundPlayer = AmongUsLLImpl.SoundManagerInstance.PlaySound(chatController.messageSound, false, 1f, null);
                soundPlayer.pitch = 0.5f + sourcePlayer.PlayerId / 15f;
                chatController.chatNotification.SetUp(sourcePlayer, chatText);
            }
        }
        catch (Exception e)
        {
            DLog.Log(e);
            chatController.chatBubblePool.Reclaim(pooledBubble);
        }
    }

    extension(ChatController chatController)
    {
        public void AddCustomChat(PlayerControl sourcePlayer, PlayerControl cosmetics, string title, string chatText, bool censor = true)
        {
            var sourcePlayerData = sourcePlayer.Data;
            AddChatBubble(chatController, sourcePlayer, chatText, censor, (bubble, didVote) =>
            {
                bubble.SetCosmetics(cosmetics.Data);
                bubble.playerInfo = null;

                bubble.SetName(title ?? sourcePlayerData.PlayerName, sourcePlayerData.IsDead, didVote, PlayerNameColor.Get(sourcePlayerData));
            });
        }

        public void AddCommChat(PlayerControl sourcePlayer, string titleSuffix, string chatText, bool censor = true)
        {
            var sourcePlayerData = sourcePlayer.Data;
            AddChatBubble(chatController, sourcePlayer, chatText, censor, (bubble, didVote) =>
            {
                bubble.playerInfo = null;
                bubble.Player.UpdateFromPlayerOutfit(NebulaGameManager.Instance?.UnknownOutfit.outfit,
                    PlayerMaterial.MaskType.ScrollingUI, sourcePlayerData.IsDead, false, null);
                bubble.Player.ToggleName(false);
                bubble.maskLayer = 51 + bubble.PoolIndex;
                bubble.SetMaskLayer();
                bubble.SetColorblindText();
                bubble.ColorBlindName.text = "???";
                bubble.SetName("???" + titleSuffix, sourcePlayerData.IsDead, didVote, VColor.White.ToUnityColor());
            });
        }
    }
}