using AmongUs.Data;
using DHMO.Events.Player;
using DHMO.Roles.Abilities;
using Virial.Events.Configurations;
using Virial.Runtime;
using Object = UnityEngine.Object;

namespace DHMO.Modules;

[NebulaPreprocess(PreprocessPhase.PostFixStructure)]
[NebulaRPCHolder]
public class HydrogenGameManager : AbstractModule<Virial.Game.Game>, IGameOperator
{
    public static IEnumerator Preprocess(NebulaPreprocessor preprocessor)
    {
        yield return preprocessor;

        (GeneralConfigurations.MapOptions as ConfigurationHolder)?.myConfigurations.Insert(5, GeneralConfigurations.Group("options.map.group.sabotage", CommsEffectEnhancementOption));
        Lover.MyRole.ConfigurationHolder?.AppendConfiguration(TriangleModeOption);

        ChatOptions.AppendConfiguration(NumOfChatHistory);
        ChatOptions.AppendConfiguration(NumOfFreeChatMaxChar);

        string[] simpleSwitch = ["options.switch.off", "options.switch.on"];
        new ClientOption((ClientOption.ClientOptionType)73, "introRoleTextBold", simpleSwitch, 0);

        NebulaInput.modInput[(VirtualKeyInput)120] = new(GetModKeyCodeGetter("pass", KeyCode.Space));
    }

    public static IConfigurationHolder ChatOptions = NebulaAPI.Configurations.Holder("options.chat", [ConfigurationTab.Settings], [Virial.Game.GameModes.FreePlay, Virial.Game.GameModes.Standard]);
    static internal readonly IntegerConfiguration NumOfChatHistory = NebulaAPI.Configurations.Configuration("options.chat.numOfchatHistory", (20, 100, 10), 50);
    static internal readonly IntegerConfiguration NumOfFreeChatMaxChar = NebulaAPI.Configurations.Configuration("options.chat.numOffreeChatMaxChar", (100, 300, 25), 100, () => DataManager.Settings.Multiplayer.ChatMode != InnerNet.QuickChatModes.QuickChatOnly);
    public static BoolConfiguration CommsEffectEnhancementOption = NebulaAPI.Configurations.Configuration("options.map.commsEffectEnhancement", false);
    public static BoolConfiguration TriangleModeOption = NebulaAPI.Configurations.Configuration("options.lover.triangleMode", false, () => !Lover.AvengerModeOption);

    static HydrogenGameManager() => DIManager.Instance.RegisterModule(() => new HydrogenGameManager());
    public HydrogenGameManager() => ModSingleton<HydrogenGameManager>.Instance = this;

    protected override void OnInjected(Game container)
    {
        this.Register(container);

        string[] audioStrings =
        [
            "AMB_EngineShock",
            "AMB_EngineSteam",
            "Decontamination_doorOpen",
            "Decontamination_doorClose",
            "Door_balconyClose",
            "Door_balconyOpen",
            "Decontamination_Spray",
            "door_close",
            "door_open",
            "AMB_shower",
            "AMB_Electricshock1",
            "AMB_Electricshock2",
            "AMB_Electricshock3",
            "AMB_Electricshock4",
            "AMB_Jungle",
            "AMB_Reactor"
        ];

        List<AudioClip> clips = [];
        foreach (var name in audioStrings)
        {
            var clip = VanillaAsset.GetAudioClip(name);
            if (clip == null)
            {
                DLog.Log($"{name} is null.");
                continue;
            }
            
            clips.Add(clip);
        }

        shouldChangeInMeeting = [.. clips];
    }

    private static Func<KeyCode> GetModKeyCodeGetter(string translationKey, KeyCode defaultKey)
    {
        KeyAssignment assignment = new(translationKey, defaultKey);
        return () => assignment.KeyInput;
    }

    public int? GetPlayerDeadTurn(GamePlayer player)
    {
        if (deadPlayers.TryGetValue(player.PlayerId, out var round)) 
            return round;
        
        return null;
    }

    public bool IsMeeting { get => AmongUsUtil.InMeeting && field; set; }
    public int CurrentTurn { get; private set; }
    private Dictionary<byte, int> deadPlayers = [];

    internal List<GamePlayer> leavePlayers = [];

    private readonly static RemoteProcess<(GamePlayer, bool)> RpcSetLeaveMeeting = new("SetLeaveMeeting", (m, _) =>
    {
        var players = ModSingleton<HydrogenGameManager>.Instance.leavePlayers;

        if (!MeetingHud.Instance.AsBoolFast())
        {
            players.Clear();
            return;
        }

        if (m.Item2) players.Add(m.Item1);
        else
            players.Remove(m.Item1);
    });

    void OnConfigurationChanged(SharableEntryUpdateEvent ev)
    {
        var pool = AmongUsLLImpl.HudManagerBridge.Chat.chatBubblePool;

        if (NumOfChatHistory is not IntegerConfigurationImpl integerConfigurationImpl) return;
        if (!pool.AsBoolFast() || ev.SharableEntry.Id != integerConfigurationImpl.val.Id) return;

        int count = NumOfChatHistory - pool.poolSize;
        pool.poolSize = NumOfChatHistory;
        NebulaManager.Instance.StartCoroutine(CoChangeSize(pool, count).WrapToIl2Cpp());
    }

    static IEnumerator CoChangeSize(ObjectPoolBehavior pool, int count)
    {
        if (count == 0) yield break;

        if (count > 0)
        {
            for (int i = 0; i < count; i++)
            {
                lock (pool.inactiveChildren)
                {
                    pool.CreateOneInactive(pool.Prefab);
                }
                yield return null;
            }
        }
        else
        {
            int removeCount = -count;

            var difference = pool.NotInUse - removeCount;
            if (difference <= 0)
            {
                for (int i = 0; i < difference; i++)
                    pool.Reclaim(pool.activeChildren[0]);

                AmongUsLLImpl.HudManagerBridge.Chat.AlignAllBubbles();
            }

            List<PoolableBehavior> toRemove = [];

            for (int i = 0; i < removeCount; i++)
            {
                int lastIdx = pool.inactiveChildren.Count - 1;
                var p = pool.inactiveChildren[lastIdx];
                toRemove.Add(p);

                lock (pool.inactiveChildren)
                {
                    pool.inactiveChildren.RemoveAt(lastIdx);
                }
            }

            toRemove.Do(p => p.gameObject.Destroy());
            yield return null;
        }

        DLog.Log($"ObjectPoolSize is changed to {pool.poolSize} now.(Active: {pool.InUse}, Inactive: {pool.NotInUse})");
    }

    void OnGameStart(GameStartEvent ev)
    {
        if (GamePlayer.LocalPlayer == null) return;

        CurrentTurn = 1;
        RefreshHudButton(GamePlayer.LocalPlayer);

        GameOperatorManager.Instance?.Subscribe<PlayerUpdateCrewRecognitionEvent>(ev => RefreshHudButton(ev.Player), base.MyContainer);
        GameOperatorManager.Instance?.Subscribe<PlayerRoleSetEvent>(ev => RefreshHudButton(ev.Player), base.MyContainer);

        if (RoleMarkAbility.CanUseMark)
        {
            var markAbility = new RoleMarkAbility(this.MyContainer, GamePlayer.LocalPlayer);
            markAbility.RegisterSelf();
        }
    }

    void OnLobbyDestroy(LobbyDestroyEvent ev)
    {
        CurrentTurn = 0;
        deadPlayers = [];
    }

    void OnTaskPhaseRestart(TaskPhaseRestartEvent ev)
    {
        IsMeeting = false;
        CurrentTurn += 1;
    }

    [EventPriority(-10000)]
    void OnShowIntro(GameShowIntroLocalEvent ev)
    {
        IEnumerator CoDecorateRoleText()
        {
            yield return null;

            IntroCutscene intro = IntroCutscene.Instance;

            if (ClientOption.GetValue((ClientOption.ClientOptionType)73) == 1)
            {
                var roleText = intro.RoleText;

                roleText.fontWeight = TMPro.FontWeight.Thin;
                roleText.SetOutlineColor(ev.RoleColor.ShadeColor(0.1f).SetAlpha(0.38f));
                roleText.SetOutlineThickness(0.17f);
            }

            var vanillaRole = AmongUsLLImpl.LocalPlayer.Data.Role;
            var roleSound = vanillaRole.IntroSound;

            GamePlayer? localPlayer = GamePlayer.LocalPlayer;
            if (localPlayer == null) yield break;

            if (localPlayer.CognizantRole is not { } role) role = localPlayer.Role.Role;

            if (role.InternalName.Contains("justice") || role is EvilAdjudicator)
                vanillaRole.IntroSound = AmongUsUtil.GetRolePrefab<JudgeRole>()?.IntroSound;
            else if (role.InternalName.Contains("engineer"))
                vanillaRole.IntroSound = AmongUsUtil.GetRolePrefab<EngineerRole>()?.IntroSound;
            else if (localPlayer.IsKiller && localPlayer.IsNeutral)
            {
                vanillaRole.IntroSound = AmongUsUtil.GetRolePrefab<ShapeshifterRole>()?.IntroSound;
            }
            else if (localPlayer.IsMadmate)
            {
                vanillaRole.IntroSound = DHMOAsset.DuckIntroSound;
            }

            vanillaRole.IntroSound = role switch
            {
                Pelican => DHMOAsset.PelicanIntroSound,
                Raven => DHMOAsset.RavenIntroSound,
                Jester => DHMOAsset.SillyGooseIntroSound,
                Paparazzo or Journalist => NebulaAsset.GetAudioClip(NebulaAudioClip.Camera),
                Oracle or Investigator or Seer => AmongUsUtil.GetRolePrefab<DetectiveRole>()?.IntroSound,
                NiceTracker or EvilTracker => AmongUsUtil.GetRolePrefab<TrackerRole>()?.IntroSound,
                Doctor => AmongUsUtil.GetRolePrefab<ScientistRole>()?.IntroSound,
                Sheriff => APICompat.HnSRefreshClip.Clip,
                Noisemaker => AmongUsUtil.GetRolePrefab<NoisemakerRole>()?.IntroSound,
                Bubblegun => NebulaAsset.GetAudioClip(NebulaAudioClip.Bubble1),
                Sniper => NebulaAsset.GetAudioClip(NebulaAudioClip.SniperEquip),
                Effacer => AmongUsUtil.GetRolePrefab<PhantomRole>()?.IntroSound,
                Viper => AmongUsUtil.GetRolePrefab<ViperRole>()?.IntroSound,
                Vulture => DHMOAsset.VultureIntroSound,
                _ => roleSound
            };
        }

        NebulaManager.Instance.StartCoroutine(CoDecorateRoleText().WrapToIl2Cpp());
    }

    void OnPlayerDieOrDisconnected(PlayerDieOrDisconnectEvent ev)
    {
        if (deadPlayers.TryGetValue(ev.Player.PlayerId, out var round))
        {
            deadPlayers[ev.Player.PlayerId] = CurrentTurn;
            return;
        }
        
        deadPlayers.Add(ev.Player.PlayerId, CurrentTurn);
    }

    void OnPlayerRevive(PlayerReviveEvent ev)
    {
        deadPlayers.Remove(ev.Player.PlayerId);
    }

    private static AudioClip[] shouldChangeInMeeting = [];

    private static void ChangeAudiosMute(bool inMeeting)
    {
        if (!AmongUsLLImpl.SoundManagerInstance.AsBoolFast(out var soundManager)) return;
        if (shouldChangeInMeeting.Length == 0) return;

        var soundPlayers = soundManager.soundPlayers;

        foreach (var audioClip in shouldChangeInMeeting)
        {
            if (soundManager.allSources.TryGetValue(audioClip, out var source))
            {
                source.mute = inMeeting;
                continue;
            }

            foreach (var player in soundPlayers)
            {
                if (player.Player.clip.EqualsFast(audioClip))
                {
                    player.Player.mute = inMeeting;
                }
            }
        }
    }
    
    void OnMeetingPreStart(MeetingPreStartEvent ev)
    {
        IsMeeting = true;
        ChangeAudiosMute(true);
        MeetingHudExtensionPatch.RightContents.Clear();
    }

    void OnLeaveOrReturnMeeting(LeaveOrReturnMeetingLocalEvent ev)
    {
        if (leavePlayers.Contains(ev.Player) != ev.IsLeaving)
        {
            RpcSetLeaveMeeting.Invoke((ev.Player, ev.IsLeaving));
        }

        ChangeAudiosMute(!ev.IsLeaving);
    }

    void OnMeetingPreEnd(MeetingPreEndEvent ev)
    {
        foreach (var player in GamePlayer.AllPlayers)
        {
            try
            {
                if (player.VanillaPlayer.AsBoolFast(out var pc))
                {
                    bool shouldNotReset = player.IsAlive && (NebulaAPI.CurrentGame?.CurrentMap?.IsInMap(player.TruePosition) ?? false) && player.TryGetModifier<Communicator.Instance>(out _);
                    pc.ModResetForMeeting(!shouldNotReset);
                }
            }
            catch (Exception ex)
            {
                DLog.Log(ex);
            }
        }
        
        ChangeAudiosMute(false);
        ClientOption.ChangeAmbientVolumeIfNecessary(false, true);
    }

    void CheckPlayerStepSound(PlayerCheckPlayFootSoundEvent ev)
    {
        ev.PlayFootSound &= !ev.Player.IsLeavingMeeting;
    }

    internal static Image? involveImage = NebulaAPI.AddonAsset.GetResource("Button/InvolveButton.png")?.AsImage(120f);

    void OnSetLover(PlayerModifierSetEvent ev)
    {
        if (Lover.AvengerModeOption || !TriangleModeOption || !ev.Player.AmOwner)
            return;

        if (ev.Modifier is not Lover.Instance lover || lover.MyPlayer.IsDead || lover.IsAloneLover)
            return;
        
        if (GamePlayer.AllPlayers.Any(p => p.TryGetAbility<Cupid.Ability>(out var ability) && (ability.selected1 == lover.MyPlayer || ability.selected2 == lover.MyPlayer) && ability.hasCreatedLover))
            return;

        var involveButton = NebulaAPI.Modules.AbilityButton(lover, true)
            .SetImage(involveImage!)
            .SetLabel("lover.involve")
            .SetColorLabel(Lover.MyRole.Color);

        int recordTurn = CurrentTurn == 0 ? 1 : CurrentTurn;
        int deltaTurn = (int)(float)LoveTriangle.InvolveInactiveTurnsOption - CurrentTurn + recordTurn;
        GameObject? lockSprite = null;

        if (LoveTriangle.SealUntilSecondTurnOption)
        {
            lockSprite = involveButton.AddLockedOverlay();
            GameOperatorManager.Instance?.Subscribe<TaskPhaseRestartEvent>(_ =>
            {
                if (lockSprite == null || !HudManager.InstanceExists) return;
                (involveButton as ModAbilityButtonImpl)?.PlayFlashOnce();
                Object.Destroy(lockSprite.gameObject);
                lockSprite = null;
            }, lover);
        }

        var involveTracker = ObjectTrackers.ForPlayer(
            lover,
            0.75f,
            lover.MyPlayer,
            p => ObjectTrackers.StandardPredicate(p) && lockSprite == null && p != lover.MyLover.Get(),
            Lover.MyRole.UnityColor,
            false
        );

        involveButton.Visibility = _ => lover.MyPlayer.IsAlive && lover.MyLover.Get().IsAlive &&
                                        deltaTurn > 0;

        involveButton.Availability = _ =>
            involveTracker.CurrentTarget != null && lover.MyPlayer.CanMove && lockSprite == null;
        involveButton.CoolDownTimer = NebulaAPI.Modules.Timer(lover, LoveTriangle.InvolveCooldownOption)
            .SetAsAbilityTimer().Start();
        involveButton.ShowUsesIcon(4, ((int)(float)LoveTriangle.InvolveInactiveTurnsOption).ToString());

        GameOperatorManager.Instance?.Subscribe<TaskPhaseRestartEvent>(_ =>
        {
            deltaTurn = (int)(float)LoveTriangle.InvolveInactiveTurnsOption - CurrentTurn + recordTurn;
            if (deltaTurn <= 0)
            {
                (involveTracker as FlexibleLifespan)?.Release();
                (involveButton as FlexibleLifespan)?.Release();
            }
            
            involveButton.UpdateUsesIcon(deltaTurn.ToString());
        }, lover, -10);

        involveButton.OnClick = _ =>
        {
            var target = involveTracker.CurrentTarget;
            if (target == null || target.IsDead) return;

            lover.MyPlayer.AddModifier(LoveTriangle.MyRole, [lover.LoversId]);
            lover.MyLover.Get().AddModifier(LoveTriangle.MyRole, [lover.LoversId]);
            target.AddModifier(LoveTriangle.MyRole, [lover.LoversId]);

            lover.MyPlayer.RemoveModifier(lover);
            lover.MyLover.Get().RemoveModifier(lover);
        };
    }

    void OnRoleChanged(PlayerTryToChangeRoleEvent ev)
    {
        if (NebulaGameManager.Instance?.CanSeeAllInfo ?? false || ev.Player.AmOwner)
        {
            NebulaManager.Instance.ScheduleDelayAction(() => AnimationEffects.CoPlayRoleNameEffect(ev.Player.RoleText.transform, new VVector3(0f, 0f, -0.1f), ev.NextRole.Color.ToUnityColor(), ev.Player.RoleText.gameObject.layer, 1.42857146f).StartOnScene());
        }
    }

    private static Sprite? cacheImpostorVentSprite;

    internal static void RefreshHudButton(GamePlayer player)
    {
        if (!AmongUsLLImpl.TryGetHudManager(out HudManager hud) || player == null || !player.AmOwner) return;
        if (cacheImpostorVentSprite == null) cacheImpostorVentSprite = hud.ImpostorVentButton.graphic.sprite;

        UColor? color = player.CognizantRole?.UnityColor;

        if (player.IsTrueCrewmate)
        {
            hud.ImpostorVentButton.graphic.sprite = AmongUsUtil.GetRolePrefab<EngineerRole>()?.Ability.Image ?? cacheImpostorVentSprite;
            hud.ImpostorVentButton.buttonLabelText.SetOutlineColor(color ?? VColor.CrewmateColor.ToUnityColor());
        }
        else
        {
            hud.ImpostorVentButton.graphic.sprite = cacheImpostorVentSprite;
            hud.ImpostorVentButton.buttonLabelText.SetOutlineColor(color ?? VColor.ImpostorColor.ToUnityColor());
        }
    }
}

[NebulaPreprocess(PreprocessPhase.PostFixStructure)]
internal class ScarletLoversCriteria : AbstractModule<IGameModeStandard>, IGameOperator
{
    internal static BoolConfiguration ScarletLoversWinOption = NebulaAPI.Configurations.Configuration("options.role.scarlet.canSoloWin", false);

    static ScarletLoversCriteria()
    {
        DIManager.Instance.RegisterModule(() => new ScarletLoversCriteria().RegisterPermanently());
        (Scarlet.MyRole.ConfigurationHolder as ConfigurationHolder)?.myConfigurations.Insert(8, ScarletLoversWinOption);
    }

    [OnlyHost]
    void OnUpdate(GameUpdateEvent ev)
    {
        if (!ScarletLoversWinOption) return;

        var totalAlive = APICompat.AlivePlayers;
        if (totalAlive.Length > 3) return;

        foreach (var p in totalAlive)
        {
            if (p.Role is not Scarlet.Instance scarlet) continue;

            var favourite = scarlet.GetMyFavorite();
            if (favourite == null || favourite.IsDead) continue;

            NebulaAPI.CurrentGame?.TriggerGameEnd(NebulaGameEnd.ScarletWin, GameEndReason.Situation, BitMasks.AsPlayer(p).Add(favourite));
        }
    }
}