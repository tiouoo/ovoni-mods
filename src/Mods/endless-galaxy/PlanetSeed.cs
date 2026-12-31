using System.IO;
using System.Security.Cryptography;

namespace Ovoni.Mods.EndlessGalaxy
{
    internal static class PlanetSeed
    {
        internal const int CurrentRules = 1;

        internal static int Terrain(int clusterSeed, AxialI location, int rules)
        {
            // Prototype worlds used the colony seed directly, including in their frozen identity.
            if (rules == 0) return clusterSeed;
            if (rules != CurrentRules) throw new InvalidDataException($"Unsupported planet generation rules {rules}.");
            using var input = new MemoryStream();
            using var writer = new BinaryWriter(input);
            writer.Write(clusterSeed);
            writer.Write(location.q);
            writer.Write(location.r);
            writer.Write(rules);
            writer.Write("terrain");
            using var hash = SHA256.Create();
            byte[] digest = hash.ComputeHash(input.GetBuffer(), 0, (int)input.Length);
            return digest[0] | digest[1] << 8 | digest[2] << 16 | digest[3] << 24;
        }
    }
}
