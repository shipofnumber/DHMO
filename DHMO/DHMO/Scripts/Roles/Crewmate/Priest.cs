namespace DHMO.Roles.Crewmate;

/*public class Priest : DefinedRoleTemplate, HasCitation, DefinedRole, IAssignableDocument
{
    private Priest() : base("priest", new VColor(223, 229, 238), RoleCategory.CrewmateRole, NebulaTeams.CrewmateTeam, [])
    {
    }

    Citation? HasCitation.Citation => DHMOCitations.DHMO;
    RuntimeRole RuntimeAssignableGenerator<RuntimeRole>.CreateInstance(Player player, int[] arguments) => new Instance(player);

    public static Priest MyRole = new();

    public class Instance : RuntimeAssignableTemplate, RuntimeRole, RuntimeAssignable, ILifespan, IBindPlayer, IGameOperator, IGameComponent, IReleasable
    {
        DefinedRole RuntimeRole.Role => MyRole;

        public Instance(GamePlayer player) : base(player)
        {
        }

        void RuntimeAssignable.OnActivated()
        {
            
        }
    }
}*/