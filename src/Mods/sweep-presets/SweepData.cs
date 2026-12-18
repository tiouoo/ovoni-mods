using System.Collections.Generic;
using KSerialization;

namespace Ovoni.Mods.SweepPresets
{
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class SweepPreset
    {
        [Serialize] internal string name;
        [Serialize] internal HashSet<Tag> items = new HashSet<Tag>();
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class SweepData : KMonoBehaviour, ISaveLoadable
    {
        [Serialize] internal List<SweepPreset> presets = new List<SweepPreset>();
        [Serialize] internal bool icons = true;
        [Serialize] private bool migratedDefaults;

        // The pinned first row has no mutable preset. Every colony opens unfiltered.
        internal SweepPreset Active { get; set; }

        protected override void OnSpawn()
        {
            base.OnSpawn();
            if (migratedDefaults)
                return;

            // Only the first four slots in older saves were created automatically.
            // Keep named or configured slots and all explicitly added blank presets.
            for (int i = System.Math.Min(4, presets.Count) - 1; i >= 0; i--)
            {
                if (string.IsNullOrWhiteSpace(presets[i].name) && presets[i].items.Count == 0)
                    presets.RemoveAt(i);
            }
            migratedDefaults = true;
        }
    }
}
