namespace Ovoni.Mods.EndlessGalaxy
{
    // Walking through a rocket door changes the occupied grid without a MinionMigration event.
    internal sealed class AsteroidVisit : KMonoBehaviour, ISim200ms
    {
        [MyCmpReq] private WorldContainer world = null;

        public void Sim200ms(float dt)
        {
            if (world.IsDupeVisited || dt <= 0) return;
            foreach (var person in Components.LiveMinionIdentities.Items)
            {
                // A docked rocket's interior is a child world, not a surface visit.
                if (person.GetMyWorldId() != world.id) continue;
                world.SetDupeVisited();
                return;
            }
        }
    }
}
