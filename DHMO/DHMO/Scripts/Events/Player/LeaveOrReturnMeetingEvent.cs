namespace DHMO.Events.Player;

public class LeaveOrReturnMeetingLocalEvent(GamePlayer player, bool isLeaving) : AbstractPlayerEvent(player)
{
    public bool IsLeaving { get; init; } = isLeaving;
}