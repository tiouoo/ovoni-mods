using System.Collections.Generic;
using KSerialization;
using UnityEngine;

namespace Ovoni.Mods.RecipeStockControl
{
    public sealed class StockTank : KMonoBehaviour
    {
        private StockMonitor monitor;
        private Storage storage;

        protected override void OnSpawn()
        {
            base.OnSpawn();
            monitor = StockMonitor.Instance;
            storage = GetComponent<Storage>();
            if (storage != null) monitor.Tanks.Add(storage);
        }

        protected override void OnCleanUp()
        {
            if (monitor != null) monitor.Tanks.Remove(storage);
            base.OnCleanUp();
        }
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class StockMonitor : KMonoBehaviour, ISim1000ms
    {
        internal static StockMonitor Instance => SaveGame.Instance.GetComponent<StockMonitor>();
        [Serialize] private int interval = 2;
        internal readonly HashSet<StockControl> Active = new HashSet<StockControl>();
        internal readonly HashSet<Storage> Tanks = new HashSet<Storage>();
        private readonly Dictionary<(int, Tag), float> tankMass = new Dictionary<(int, Tag), float>();
        private int elapsed;
        private int frame = -1;

        internal int Interval
        {
            get => Mathf.Clamp(interval, 1, 60);
            set => interval = Mathf.Clamp(value, 1, 60);
        }

        public void Sim1000ms(float dt)
        {
            if (++elapsed < Interval) return;
            elapsed = 0;
            frame = -1;
            foreach (StockControl machine in Active)
                machine.Scan();
        }

        // WorldInventory excludes private storage. Only supplement liquids and gases
        // missing from its pickupable set. Share one reservoir pass across machines.
        internal float Amount(WorldContainer world, Tag tag)
        {
            WorldInventory inventory = world.worldInventory;
            float amount = inventory.GetTotalAmount(tag, false);
            Element element = ElementLoader.GetElement(tag);
            if (element == null || (!element.IsGas && !element.IsLiquid)) return amount;
            if (frame != Time.frameCount)
            {
                frame = Time.frameCount;
                tankMass.Clear();
                foreach (Storage storage in Tanks)
                {
                    WorldContainer owner = storage.GetMyWorld();
                    if (owner == null || owner.worldInventory == null) continue;
                    foreach (GameObject item in storage.items)
                    {
                        if (item == null) continue;
                        PrimaryElement content = item.GetComponent<PrimaryElement>();
                        if (content == null) continue;
                        Tag material = content.Element.tag;
                        if (!item.HasTag(GameTags.StoredPrivate) &&
                            owner.worldInventory.GetPickupables(material)?.Contains(item.GetComponent<Pickupable>()) == true)
                            continue;
                        var key = (owner.id, material);
                        tankMass.TryGetValue(key, out float mass);
                        tankMass[key] = mass + content.Mass;
                    }
                }
            }
            tankMass.TryGetValue((world.id, tag), out float extra);
            return amount + extra;
        }
    }
}
