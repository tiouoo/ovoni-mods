using System.Collections.Generic;
using System.Linq;
using Ovoni.Options;
using Text = Ovoni.Mods.PlantAutoHarvest.HarvestStrings.UI.OVONIPLANTAUTOHARVEST;

namespace Ovoni.Mods.PlantAutoHarvest
{
    public sealed class HarvestOptions : OvoniOptions<HarvestOptions>
    {
        private const int Min = 1, Max = 100;
        private int cropMultiplier = 2, seedMultiplier = 2;

        public bool Enabled { get; set; } = true;
        public bool MultiplyCrops { get; set; }
        public bool MultiplySeeds { get; set; }
        [Option(Min, Max)]
        public int CropMultiplier { get => cropMultiplier; set => cropMultiplier = Clamp(value, Min, Max); }
        [Option(Min, Max)]
        public int SeedMultiplier { get => seedMultiplier; set => seedMultiplier = Clamp(value, Min, Max); }

        public Dictionary<string, bool> Plants { get; } = new();
        internal bool Allows(string species) =>
            Plants.TryGetValue(species, out bool value) ? value : !PlantPrefabs.Forage.Contains(species);

        protected internal override HarvestOptions CreateDraft()
        {
            // Keep choices for content packs that are not currently loaded.
            var draft = new HarvestOptions();
            foreach (var pair in Plants) draft.Plants[pair.Key] = pair.Value;
            return draft;
        }

        private static readonly OvoniOptionsBuilder<HarvestOptions> Page = new();

        internal static void Register(KMod.UserMod2 mod)
        {
            Page.Section(Text.GENERAL)
                .AddCheckbox(nameof(Enabled), Text.ENABLED, Text.GLOBAL_HINT, o => o.Enabled, (o, v) => o.Enabled = v)
                .AddCheckbox(nameof(MultiplyCrops), Text.FRUIT, Text.FRUIT_HINT,
                    o => o.MultiplyCrops, (o, v) => o.MultiplyCrops = v)
                .Add(nameof(CropMultiplier), Text.FRUIT_AMOUNT, Text.FRUIT_HINT, enabledWhen: o => o.MultiplyCrops)
                .AddCheckbox(nameof(MultiplySeeds), Text.SEEDS, Text.SEED_HINT,
                    o => o.MultiplySeeds, (o, v) => o.MultiplySeeds = v)
                .Add(nameof(SeedMultiplier), Text.SEED_AMOUNT, Text.SEED_HINT, enabledWhen: o => o.MultiplySeeds)
                .Register(mod);
        }

        internal static void AddPlants(IEnumerable<Tag> plants)
        {
            var species = plants.Select(tag => (Id: tag.ToString(), Name: tag.ProperNameStripLink()))
                .OrderBy(p => p.Name).ThenBy(p => p.Id).ToArray();
            Page.Section(Text.SPECIES)
                .AddCheckbox("All", Text.ALL, Text.ALL_HINT, o => species.All(p => o.Allows(p.Id)),
                    (o, v) =>
                    {
                        foreach (var plant in species) o.Plants[plant.Id] = v;
                    });
            foreach (var plant in species)
                Page.AddCheckbox(plant.Id, plant.Name,
                    PlantPrefabs.Forage.Contains(plant.Id) ? Text.FORAGE_HINT : Text.DEFAULT_HINT,
                    o => o.Allows(plant.Id), (o, v) => o.Plants[plant.Id] = v);
        }
    }
}
