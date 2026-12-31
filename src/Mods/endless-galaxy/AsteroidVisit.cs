namespace Ovoni.Mods.EndlessGalaxy
{
    [HarmonyLib.HarmonyPatch(typeof(AsteroidGridEntity), "OnSpawn")]
    internal static class GeneratedAsteroid
    {
        internal static readonly Tag Marker = new Tag("OvoniEndlessGalaxy.Asteroid");

        private static void Postfix(AsteroidGridEntity __instance)
        {
            if (__instance.HasTag(Marker)) __instance.gameObject.AddOrGet<AsteroidVisit>();
        }
    }

    // Walking through a rocket door changes the occupied grid without a MinionMigration event.
    [SkipSaveFileSerialization]
    internal sealed partial class AsteroidVisit : KMonoBehaviour, ISim200ms
    {
        [MyCmpReq] private WorldContainer world = null;

        public void Sim200ms(float dt)
        {
            if (world.id < 0 || world.IsDupeVisited || dt <= 0) return;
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
