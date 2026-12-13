namespace DHMO.Roles.Crewmate;

public class Liar : DefinedRoleTemplate, HasCitation, DefinedRole, IAssignableDocument
{
    private Liar() : base("liar", VColor.ImpostorColor, RoleCategory.CrewmateRole, NebulaTeams.CrewmateTeam,
        [LieCooldown, LieUsesOf, NumOfLie, new GroupConfiguration("options.common.group.task", [..TaskConfiguration.Configurations, RequiredTasksToLira], VColor.ImpostorColor.RGBMultiplied(0.65f), () => LieUsesOf.GetValue() == 1), CanLieImp, CanLieNeu, ShatterOf])
    {
    }

    public static FloatConfiguration LieCooldown = NebulaAPI.Configurations.Configuration("options.role.liar.lieCooldown", (5, 60, 5), 20, FloatConfigurationDecorator.Second);
    public static ValueConfiguration<int> LieUsesOf = NebulaAPI.Configurations.Configuration("options.role.liar.lieUsesOf", ["options.role.liar.lieUsesOf.default", "options.role.liar.lieUsesOf.task"], 0);
    public static IntegerConfiguration NumOfLie = NebulaAPI.Configurations.Configuration("options.role.liar.numOfLie", (1, 5, 1), 3, predicate:() => LieUsesOf.GetValue() == 0);
    static private ITaskConfiguration TaskConfiguration = NebulaAPI.Configurations.TaskConfiguration("options.role.liar.task", false, true, translationKey: "options.role.liar.task", predicate:() => LieUsesOf.GetValue() == 1);
    static private IntegerConfiguration RequiredTasksToLira = NebulaAPI.Configurations.Configuration("options.role.liar.requiredTasksToLira", (1, 10), 3, predicate: () => LieUsesOf.GetValue() == 1);
    public static BoolConfiguration CanLieImp = NebulaAPI.Configurations.Configuration("options.role.liar.canLieImp", true);
    public static BoolConfiguration CanLieNeu = NebulaAPI.Configurations.Configuration("options.role.liar.canLieNeu", true);
    public static ValueConfiguration<int> ShatterOf = NebulaAPI.Configurations.Configuration("options.role.liar.shatterOf", ["options.role.liar.shatterOf.original", "options.role.liar.shatterOf.current", "options.role.liar.shatterOf.special"], 0);

    Image? DefinedAssignable.IconImage => NebulaAPI.AddonAsset?.GetResource("RoleIcon/LiarIcon.png")?.AsImage();
    Citation? HasCitation.Citation => DHMOCitations.DHMO;

    bool IAssignableDocument.HasAbility => true;
    bool IAssignableDocument.HasTips => true;

    RuntimeRole RuntimeAssignableGenerator<RuntimeRole>.CreateInstance(GamePlayer player, int[] arguments) => new Instance(player, arguments.Get(0, LieUsesOf.GetValue() == 0 ? NumOfLie : 0));

    bool DefinedRole.IsMadmate => true;
    static public readonly Liar MyRole = new();

    [NebulaRPCHolder]
    public class Instance : RuntimeAssignableTemplate, RuntimeRole
    {
        DefinedRole RuntimeRole.Role => MyRole;
        RoleTaskType RuntimeRole.TaskType => TaskConfiguration.RequiresTasks && LieUsesOf.GetValue() == 1 ? RoleTaskType.RoleTask : RoleTaskType.NoTask;

        static Image? buttonImage = NebulaAPI.AddonAsset.GetResource("Button/LieButton.png")?.AsImage(110f);
        ModAbilityButton? lieButton;
        int leftUses, completedTasks;
        List<(GamePlayer, GamePlayer, int)> liedPlayers = [];

        public Instance(GamePlayer player, int uses) : base(player)
        {
            leftUses = uses;
            SetLiarTasks();
        }

        void SetLiarTasks()
        {
            if (LieUsesOf.GetValue() != 1 || !TaskConfiguration.RequiresTasks) return;
            if (AmOwner)
            {
                using (RPCRouter.CreateSection("LiarTask"))
                {
                    TaskConfiguration.GetTasks(out var s, out var l, out var c);
                    MyPlayer.Tasks.Unbox().ReplaceTasksAndRecompute(s, l, c);
                    MyPlayer.Tasks.Unbox().BecomeToOutsider();
                }
            }
        }

        void RuntimeAssignable.OnActivated()
        {
            if (AmOwner)
            {
                GamePlayer? target1 = null, target2 = null;

                var iconHolder = new PlayersIconHolder(true).Register(this);
                iconHolder.XInterval = 0.35f;

                void ClearPlayers()
                {
                    for (int i = 0; i < iconHolder.icons.Count; i++)
                    {
                        iconHolder.icons[i].Icon.gameObject.Destroy();
                    }

                    iconHolder.icons.Clear();
                    iconHolder.UpdateIcons();
                }

                ObjectTracker<GamePlayer> tracker = ObjectTrackers.ForPlayer(this, null, MyPlayer, (p) => ObjectTrackers.StandardPredicate(p) && p != target1 && p != target2 && MyPlayer.IsAlive, MyRole.UnityColor);

                lieButton = NebulaAPI.Modules.AbilityButton(this).SetLabel("liar.lie").SetImage(buttonImage!).SetLabelType(ModAbilityButton.LabelType.Impostor).BindKey(VirtualKeyInput.Ability);
                lieButton.ShowUsesIcon(0, leftUses.ToString());
                lieButton.CoolDownTimer = NebulaAPI.Modules.Timer(this, LieCooldown).SetAsAbilityTimer().Start();
                lieButton.Visibility = button => MyPlayer.IsAlive;
                lieButton.Availability = button => MyPlayer.CanMove && tracker.CurrentTarget != null && (target1 == null || target2 == null);
                lieButton.OnClick = button =>
                {
                    if (tracker.CurrentTarget == null) return;

                    if (target1 == null)
                    {
                        target1 = tracker.CurrentTarget;
                    }
                    else
                    {
                        target2 = tracker.CurrentTarget;
                        leftUses--;
                        RpcSetLiedPlayers.Invoke((MyPlayer, target1, target2, ModSingleton<HydrogenGameManager>.Instance.CurrentTurn));
                        MyRole.AddNotification("role.liar.lieNotification", [new("%PLAYER1%", target1.ColoredName), new("%PLAYER2%", target2.ColoredName)]);
                    }

                    iconHolder.AddPlayer(tracker.CurrentTarget);

                    button.UpdateUsesIcon(leftUses.ToString());
                    button.StartCoolDown();
                };

                GameOperatorManager.Instance?.Subscribe<MeetingEndEvent>(ev =>
                {
                    target1 = null;
                    target2 = null;

                    ClearPlayers();
                }, this);
            }
        }

        static void ExChangeTasks(GamePlayer target1, GamePlayer target2)
        {
            int t1LeftTask = 0, t1LeftQuota = 0;
            if (target1.Tasks.IsCrewmateTask && target1.Tasks.HasExecutableTasks)
            {
                t1LeftTask = Mathn.Max(0, target1.Tasks.CurrentTasks - target1.Tasks.CurrentCompleted);
                t1LeftQuota = Mathn.Max(0, target1.Tasks.Quota - target1.Tasks.TotalCompleted);
            }

            int t2LeftTask = 0, t2LeftQuota = 0;
            if (target2.Tasks.IsCrewmateTask && target2.Tasks.HasExecutableTasks)
            {
                t2LeftTask = Mathn.Max(0, target2.Tasks.CurrentTasks - target2.Tasks.CurrentCompleted);
                t2LeftQuota = Mathn.Max(0, target2.Tasks.Quota - target2.Tasks.TotalCompleted);
            }

            var gameOptions = AmongUsLLImpl.CurrentGameOptionsInstance;
            int commonTasks = gameOptions.GetInt(AmongUs.GameOptions.Int32OptionNames.NumCommonTasks);
            int shortTasks = gameOptions.GetInt(AmongUs.GameOptions.Int32OptionNames.NumShortTasks);
            int longTasks = gameOptions.GetInt(AmongUs.GameOptions.Int32OptionNames.NumLongTasks);
            float longWeight = (float)longTasks / (float)(commonTasks + shortTasks + longTasks);
            float commonWeight = (float)commonTasks / (float)(commonTasks + shortTasks + longTasks);

            if (t1LeftTask > 0)
            {
                int actualLongTasks = (int)(System.Random.Shared.NextDouble() * longWeight * t1LeftTask);
                int actualCommonTasks = (int)(System.Random.Shared.NextDouble() * commonWeight * t1LeftTask);
                target2.Tasks.Unbox().ReplaceTasksAndRecompute(t1LeftTask - actualLongTasks - actualCommonTasks, actualLongTasks, actualCommonTasks);
                target2.Tasks.Unbox().BecomeToCrewmate();
                target2.Tasks.Unbox().ReplaceTasks(t1LeftTask, t1LeftQuota - t1LeftTask);
            }
            else
            {
                target2.Tasks.Unbox().ReleaseAllTaskState();
            }

            if (t2LeftTask > 0)
            {
                int actualLongTasks = (int)(System.Random.Shared.NextDouble() * longWeight * t2LeftTask);
                int actualCommonTasks = (int)(System.Random.Shared.NextDouble() * commonWeight * t2LeftTask);
                target1.Tasks.Unbox().ReplaceTasksAndRecompute(t2LeftTask - actualLongTasks - actualCommonTasks, actualLongTasks, actualCommonTasks);
                target1.Tasks.Unbox().BecomeToCrewmate();
                target1.Tasks.Unbox().ReplaceTasks(t2LeftTask, t2LeftQuota - t2LeftTask);
            }
            else
            {
                target1.Tasks.Unbox().ReleaseAllTaskState();
            }
        }

        [Local]
        void OnMeetingPreEnd(MeetingPreEndEvent ev)
        {
            int currentTurn = ModSingleton<HydrogenGameManager>.Instance.CurrentTurn;

            foreach (var (player1, player2, turn) in liedPlayers)
            {
                if (turn == currentTurn)
                {
                    if (!CanLieImp && (player1.IsImpostor || player2.IsImpostor))
                    {
                        continue;
                    }
                    else if (!CanLieNeu && (player1.IsNeutral || player2.IsNeutral))
                    {
                        continue;
                    }

                    ev.PushCoroutine(CoExchange(player1, player2, true));
                }

                if (player1.IsDead || player2.IsDead)
                {
                    continue;
                }

                if (currentTurn - turn == 1)
                {
                    ev.PushCoroutine(CoExchange(player2, player1, false));
                }
            }

            IEnumerator CoExchange(GamePlayer player1, GamePlayer player2, bool swap)
            {
                if (player1.IsDead || player2.IsDead)
                {
                    if (!swap)
                    {
                        if (ShatterOf.GetValue() == 1)
                        {
                            yield break;
                        }
                        else if (ShatterOf.GetValue() == 2)
                        {
                            SetPlayerRole(player1);
                            SetPlayerRole(player2);
                        }
                    }
                }

                void SetPlayerRole(GamePlayer p)
                {
                    if (p.IsImpostor)
                    {
                        p.SetRole(Nebula.Roles.Impostor.Impostor.MyRole);
                    }
                    else if (p.IsCrewmate)
                    {
                        p.SetRole(Nebula.Roles.Crewmate.Crewmate.MyRole);
                    }
                }

                var targetRole1 = player1.Role.Role;
                var targetRole2 = player2.Role.Role;
                int[]? targetArgument1 = player1.Role.RoleArguments;
                int[]? targetArgument2 = player2.Role.RoleArguments;

                using (RPCRouter.CreateSection("LieExchange"))
                {
                    ExChangeTasks(player1, player2);

                    player1.SetRole(targetRole2, targetArgument2);
                    player2.SetRole(targetRole1, targetArgument1);

                    Nebula.Extensions.PlayerExtension.SendRoleSwapping(player1, player2, targetRole1, PlayerRoleSwapEvent.SwapType.Swap);
                    Nebula.Extensions.PlayerExtension.SendRoleSwapping(player2, player1, targetRole2, PlayerRoleSwapEvent.SwapType.Swap);

                    new NebulaRPCInvoker(() => player1.Unbox().UpdateTaskState()).InvokeSingle();
                    new NebulaRPCInvoker(() => player2.Unbox().UpdateTaskState()).InvokeSingle();
                }

                yield return new WaitForSeconds(0.2f);

                yield break;
            }
        }

        [OnlyMyPlayer]
        void OnTaskCompleteLocal(PlayerTaskCompleteLocalEvent ev)
        {
            completedTasks++;
            
            if (completedTasks >= RequiredTasksToLira)
            {
                leftUses++;
                lieButton?.UpdateUsesIcon(leftUses.ToString());
                completedTasks = 0;
            }
        }

        private static RemoteProcess<(GamePlayer liar, GamePlayer player1, GamePlayer player2, int turn)> RpcSetLiedPlayers = new("SetLiedPlayers", (message, _) =>
        {
            if (message.liar.Role is Instance liar)
            {
                liar.liedPlayers.Add((message.player1, message.player2, message.turn));
            }
        });
    }
}