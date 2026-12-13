using Image = Virial.Media.Image;
using Object = UnityEngine.Object;

namespace DHMO.Roles.Impostor;

[NebulaPreprocess(PreprocessPhase.PostFixStructure)]
public class AdjudicatorMeetingManager : AbstractModule<Virial.Game.Game>, IGameOperator
{
    static AdjudicatorMeetingManager() => DIManager.Instance.RegisterModule(() => new AdjudicatorMeetingManager());
    public AdjudicatorMeetingManager() => ModSingleton<AdjudicatorMeetingManager>.Instance = this;

    protected override void OnInjected(Game container) => this.Register(container);
    
    public bool IsAdjournment { get; private set; }
    public bool IsSpecialMeeting { get; private set; }
    public float LastMeetingDiscussionTime { get; internal set; }
    public float LastMeetingVotingTime { get; internal set; }

    public GamePlayer? Reporter => MyContainer.CurrentMeeting?.InvokedBy;
    public GamePlayer? Reported => MyContainer.CurrentMeeting?.ReportedDeadBody;

    private float? timer = null;
    public GamePlayer? WillSacrificialExile { get; internal set; }
    
    public void MarkAsAdjournment(bool value = true) => IsAdjournment = value;
    public void MarkAsSpecialMeeting(bool value = true) => IsSpecialMeeting = value;
    
    [EventPriority(EventPriority.VeryLow)]
    void OnFixExiled(MeetingFixExiledHostEvent ev)
    {
        if (!IsSpecialMeeting) return;

        List<GamePlayer> skipStates = [];

        foreach (var state in MeetingHud.Instance.playerStates.GetFastEnumerator())
        {
            if (!state.DidVote || state.VotedForId != 253) continue;

            var p = GamePlayer.GetPlayer(state.PlayerId);
            if (p == null) continue;

            skipStates.Add(p);
        }

        var alivePlayers = APICompat.AlivePlayers;
        var adjudicators = GamePlayer.AllPlayers.Where(p => p.TryGetAbility<EvilAdjudicator.Ability>(out _)).ToArray();
        if (adjudicators.Length <= 0) return;

        GamePlayer[] skipVoters = [.. skipStates.Where(p => p.IsAlive)];

        if (skipVoters.Length < (alivePlayers.Length / 2)) return;

        GamePlayer[] sacrificeTargets = [.. skipVoters
             .Where(p => !adjudicators.Any(j => j.IsSameSideOf(p))
                        && EvilAdjudicator.RoleFilterOption.Contains(p.Role.Role)
                        && p.Role is not Jester.Instance)];

        if (sacrificeTargets.Length <= 0) return;

        var sacrificialExile = sacrificeTargets.Random();

        SyncWillSacrificialExile.Invoke(sacrificialExile);
        ev.SetExiledPlayers([.. ev.Exiled, WillSacrificialExile]);
    }

    [EventPriority(EventPriority.Low)]
    void FixExileText(FixExileTextEvent ev)
    {
        if (!IsSpecialMeeting) return;

        if (ExileController.Instance.AsBoolFast(out var exileController))
        {
            exileController.initData.confirmImpostor = false;
        }

        if (WillSacrificialExile != null)
        {   
            ev.SetExileText(Language.Translate("role.evilAdjudicator.sacrificialExileText").Replace("%PLAYER%", WillSacrificialExile.Name));
        }
    }
    
    void CheckCanPushEmergencyButton(CheckCanPushEmergencyButtonEvent ev)
    {
        if (IsAdjournment && !MeetingHud.Instance.AsBoolFast())
        {
            ev.DenyButton("role.evilAdjudicator.presentPushEmergencyMeetingText");
        }
    }
    void OnTaskPhaseRestart(TaskPhaseRestartEvent ev)
    {
        WillSacrificialExile = null;
        
        if (!IsAdjournment) return;
        timer = EvilAdjudicator.ResumeCountdownOption;
    }

    void GameHudUpdate(GameHudUpdateEvent ev)
    {
        if (!IsAdjournment || timer == null) return;

        if (!ModSingleton<HydrogenGameManager>.Instance.IsMeeting)
        {
            timer -= ev.DeltaTime;
        }

        if (timer < 0f)
        {
            if (Reporter == null || Reporter.IsDead || (Reported?.IsAlive ?? false))
            {
                MarkAsAdjournment(false);
                timer = null;
                return;
            }

            if (!AmongUsUtil.InMeeting)
            {
                if (Reporter.AmOwner)
                {
                    NebulaManager.Instance.StartCoroutine(CoCallEmergencyMeeting(Reporter.VanillaPlayer).WrapToIl2Cpp());
                }

                timer = null;
                MarkAsSpecialMeeting();
            }
            else 
                timer = 5f;
        }
    }
    
    void AppendTaskPanel(PlayerTaskTextLocalEvent ev)
    {
        if (!IsAdjournment || timer == null) return;

        ev.AppendText(Language.Translate("role.evilAdjudicator.resumeText").Replace("%TIME%", Mathn.CeilToInt(timer.Value).ToString()).Color(VColor.ImpostorColor));
    }
    
    private static IEnumerator CoCallEmergencyMeeting(PlayerControl player)
    {
        yield return ManagedEffects.Wait(0.4f);
        if (MeetingHud.Instance.AsBoolFast()) yield break;
            
        player.CmdReportDeadBody(null);
    }

    void OnMeetingEnd(MeetingEndEvent ev)
    {
        if (!IsSpecialMeeting) return;
     
        LastMeetingDiscussionTime = 0f;
        LastMeetingVotingTime = 0f;
        
        IsAdjournment = false;
        IsSpecialMeeting = false;
    }

    private readonly static RemoteProcess<GamePlayer> SyncWillSacrificialExile = new("SyncWillSacrificialExile", (msg, _) => ModSingleton<AdjudicatorMeetingManager>.Instance.WillSacrificialExile = msg);
}

public class EvilAdjudicator : DefinedSingleAbilityRoleTemplate<EvilAdjudicator.Ability>, DefinedRole, IGuessed, IAssignableDocument
{
    private EvilAdjudicator() : base("evilAdjudicator", VColor.ImpostorColor, RoleCategory.ImpostorRole, NebulaTeams.ImpostorTeam, [NumOfAdjournOption, ResumeCountdownOption, RoleFilterOption])
    {
    }

    private static readonly IntegerConfiguration NumOfAdjournOption = NebulaAPI.Configurations.Configuration("options.role.evilAdjudicator.numOfadjourn", (1, 5), 1);
    public static readonly FloatConfiguration ResumeCountdownOption = NebulaAPI.Configurations.Configuration("options.role.evilAdjudicator.resumeCountdown", (20f, 180f, 5f), 30f, FloatConfigurationDecorator.Second);
    public static readonly SimpleRoleFilterConfiguration RoleFilterOption = new("options.role.evilAdjudicator.sacrificialExileFilter")
    {
        RolePredicate = r => !r.IsSystemRole && r is not Jester,
        ScrollerTag = "evilJudgeFilter",
        InvertOption = true,
        PreviewOnlySpawnableRoles = true,
    };

    public bool HasAbility => true;
    public bool HasTips => true;

    IEnumerable<AssignableDocumentImage> IAssignableDocument.GetDocumentImages()
    {
        yield return new(Ability.buttonImage!, "role.adjudicator.ability.adjourn");
    }

    Image? DefinedAssignable.IconImage => NebulaAPI.AddonAsset.GetResource("RoleIcon/EvilJudgeIcon.png")?.AsImage(220f);

    public override Ability CreateAbility(Player player, int[] arguments) => new(player, arguments.Get(0, NumOfAdjournOption));
    AbilityAssignmentStatus DefinedRole.AssignmentStatus => AbilityAssignmentStatus.Killers;
    public static readonly EvilAdjudicator MyRole = new();

    [NebulaRPCHolder]
    public class Ability : AbstractPlayerAbility, IGameOperator, IPlayerAbility
    {
        private int leftUses;

        internal static Image? buttonImage = NebulaAPI.AddonAsset.GetResource("Button/AdjournButton.png")?.AsImage(120f);

        public Ability(GamePlayer player, int uses) : base(player)
        {
            leftUses = uses;

            if (AmOwner)
            {
                var adjournButton = NebulaAPI.Modules.AbilityButton(this, false, false, 0, true);
                adjournButton.SetLabel("evilAdjudicator.adjourn").SetLabelType(ModAbilityButton.LabelType.Impostor).BindKey(VirtualKeyInput.Ability).SetImage(buttonImage!);
                adjournButton.ShowUsesIcon(0, leftUses.ToString());
                adjournButton.Visibility = button => leftUses > 0 && !MyPlayer.IsDead && ModSingleton<HydrogenGameManager>.Instance.IsMeeting;
                adjournButton.Availability = button => ModSingleton<HydrogenGameManager>.Instance.IsMeeting && APICompat.ModAbilityMeetingButton() && !ModSingleton<AdjudicatorMeetingManager>.Instance.IsAdjournment;
                adjournButton.OnClick = button =>
                {
                    leftUses--;
                    button.UpdateUsesIcon(leftUses.ToString());

                    RpcAdjourn.Invoke(MyPlayer);
                    NebulaAPI.CurrentGame?.CurrentMeeting?.EndVotingForcibly(false);
                };
            }
        }

        public static readonly RemoteProcess<GamePlayer> RpcAdjourn = new("EvilJudgeAdjourn", (player, _) =>
        {
            if (!MeetingHud.Instance.AsBoolFast(out var meetingHud)) return;
            MeetingHudExtension.ExileEvenIfTie = false;
            var gameObject = Object.Instantiate(meetingHud.judgeGavelPrefab, meetingHud.transform);

            var text = gameObject.transform.GetChild(0);
            text.GetComponent<TextTranslatorTMP>().Destroy();
            text.GetComponent<TextMeshPro>().text = Language.Translate("role.evilAdjudicator.adjournText");

            var adjudicatorMeetingManager = ModSingleton<AdjudicatorMeetingManager>.Instance;
            adjudicatorMeetingManager.MarkAsAdjournment();
            adjudicatorMeetingManager.LastMeetingDiscussionTime = MeetingHudExtension.DiscussionTimer;
            adjudicatorMeetingManager.LastMeetingVotingTime = MeetingHudExtension.VotingTimer;
        });
    }
}
