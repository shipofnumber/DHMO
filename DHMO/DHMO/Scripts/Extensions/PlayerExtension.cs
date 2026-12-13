namespace DHMO.Extensions;

[NebulaRPCHolder]
public static class PlayerExtension
{
    public static GamePlayer? GetClosestPlayer(GamePlayer myPlayer, float detectDistance)
    {
        var myPos = myPlayer.Position;

        var candidates = GamePlayer.AllPlayers
            .Where(p => p != myPlayer && p is { IsDead: false, IsInvisible: false })
            .Select(p => new
            {
                Player = p,
                p.Position,
                Distance = myPos.Distance(p.Position)
            })
            .Where(x => x.Distance <= detectDistance)
            .Where(x =>
            {
                var diff = x.Position - myPos;
                return !NebulaPhysicsHelpers.AnyNonTriggersBetween(
                    myPos,
                    diff.Normalized,
                    diff.Magnitude,
                    Constants.ShipAndObjectsMask,
                    out _);
            })
            .ToList();

        if (candidates.Count == 0)
            return null;

        var minDistance = candidates.Min(x => x.Distance);
        var closest = candidates.Where(x => x.Distance.Approximately(minDistance)).ToList();

        return closest[0].Player;
    }

    extension(GamePlayer player)
    {
        public DefinedRole? CognizantRole
        {
            get
            {
                var assignables = player.AllAssigned().Where(a => a.CanBeAwareAssignment && a.AssignableOnHelp != null).Select(a => a.AssignableOnHelp).Smooth() ?? [];
                return assignables.FirstOrDefault() as DefinedRole ?? player.Role.Role;
            }
        }

        public bool IsLeavingMeeting => MeetingHud.Instance.AsBoolFast() && ModSingleton<HydrogenGameManager>.Instance.leavePlayers.Contains(player);
        public bool IsDevoured => player.Position.Distance(new VVector2(-100f, 10f)).Approximately(0f);
        public int? DeadTurn => ModSingleton<HydrogenGameManager>.Instance.GetPlayerDeadTurn(player);

        public void GainAttributeLocal(IPlayerAttribute attribute, float duration, bool canPassMeeting, int priority, string? duplicateTag)
        {
            PlayerModInfo.RpcAttrModulator.LocalInvoke(new(player.PlayerId, new AttributeModulator(attribute, duration, canPassMeeting, priority, duplicateTag), false));
        }

        public void RemoveAttributeLocal(string duplicateTag)
        {
            PlayerModInfo.RpcRemoveAttrByTag.LocalInvoke((player.PlayerId, duplicateTag));
        }

        public void RemoveModifier(RuntimeModifier modifier)
        {
            var index = player.Modifiers.ToArray().FindIndex(m => m == modifier);
            if (index < 0) return;

            RpcRemoveModifier.Invoke((player.PlayerId, index));
        }
    }

    private readonly static RemoteProcess<(byte playerId, int index)> RpcRemoveModifier = new(
"RemoveRuntimeModifier", (writer, message) =>
{
    writer.Write(message.playerId);
    writer.Write(message.index);
},
(reader) => {
    return (reader.ReadByte(), reader.ReadInt32());
},
(message, _) =>
{
    var modinfo = NebulaGameManager.Instance?.GetPlayer(message.playerId)?.Unbox();
    if (modinfo == null) return;

    try
    {
        var count = modinfo.myModifiers.Count;
        if (message.index > count || message.index < 0) return;

        var modifier = modinfo.myModifiers[message.index];

        modifier.Inactivate();
        GameOperatorManager.Instance?.WrapUpDeadLifespans();

        GameOperatorManager.Instance?.Run(new PlayerModifierRemoveEvent(modinfo, modifier));

        NebulaGameManager.Instance?.RoleHistory.Add(new(NebulaGameManager.Instance.CurrentTime, modinfo.PlayerId, modifier, false, modinfo.IsDead));

        modinfo.myModifiers.Remove(modifier);
        if (NebulaGameManager.Instance?.GameState != NebulaGameStates.NotStarted) AmongUsLLImpl.HudManagerInstance.UpdateHudContent();
    }
    catch (Exception ex)
    {
        DLog.Log(ex);
    }
}
);
}