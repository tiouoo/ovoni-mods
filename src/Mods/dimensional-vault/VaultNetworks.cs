using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using KSerialization;
using UnityEngine;
using Text = Ovoni.Mods.DimensionalVault.VaultStrings.BUILDINGS;

namespace Ovoni.Mods.DimensionalVault
{
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed partial class VaultInventory : KMonoBehaviour, ISim1000ms, ISim200ms
    {
        // Keep the original save keys and types on the SaveGame component. Only
        // additional networks live in the new list. IDs never depend on names.
        internal readonly VaultNetwork Default = new VaultNetwork();
        [Serialize] private Dictionary<int, FluidStock> stocks;
        [Serialize] private string defaultName;
        [Serialize] private double Joules;
        [Serialize] private double Radbolts;
        [Serialize] private VaultSort Sort;
        [Serialize] private bool Descending = true;
        [Serialize] private List<string> Pins;
        [Serialize] private bool pinsByStrain;
        [Serialize] private List<Tag> seenSolids;

        [OnDeserialized]
        internal void RestoreDefault()
        {
            Default.stocks = stocks ?? Default.stocks;
            Default.Name = defaultName;
            Default.Joules = Joules;
            Default.Radbolts = Radbolts;
            Default.Sort = Sort;
            Default.Descending = Descending;
            Default.Pins = Pins ?? Default.Pins;
            Default.pinsByStrain = pinsByStrain;
            Default.seenSolids = seenSolids ?? Default.seenSolids;
        }

        [OnSerializing]
        internal void SaveDefault()
        {
            stocks = Default.stocks;
            defaultName = Default.Name;
            Joules = Default.Joules;
            Radbolts = Default.Radbolts;
            Sort = Default.Sort;
            Descending = Default.Descending;
            Pins = Default.Pins;
            pinsByStrain = Default.pinsByStrain;
            seenSolids = Default.seenSolids;
        }

        [Serialize] private List<VaultNetwork> networks = new List<VaultNetwork>();
        [Serialize] private int nextId = 1;
        [Serialize] private int selected;
        internal VaultNetwork Current => Resolve(selected);
        internal readonly HashSet<VaultLink> Links = new HashSet<VaultLink>();

        internal IEnumerable<VaultNetwork> Networks
        {
            get
            {
                yield return Default;
                foreach (var network in networks)
                    yield return network;
            }
        }

        internal IEnumerable<VaultSolidPort> AllStations
        {
            get
            {
                foreach (var network in Networks)
                    foreach (var port in network.Ports)
                        yield return port;
            }
        }

        internal VaultNetwork Resolve(int id)
        {
            if (id != 0)
                foreach (var network in networks)
                    if (network.Id == id)
                        return network;
            return Default;
        }

        internal void Select(VaultNetwork network) => selected = network.Id;

        internal VaultNetwork SaveName(VaultNetwork network, string name)
        {
            name = name?.Trim();
            if (string.IsNullOrEmpty(name) || name.Length > 24 ||
                (network != Default && string.Equals(name, Text.DEFAULT_NETWORK.ToString(), StringComparison.OrdinalIgnoreCase)) ||
                name.IndexOfAny(new[] { '<', '>', '\r', '\n' }) >= 0)
                return null;
            foreach (var other in Networks)
                if (other != network && string.Equals(other.Title, name, StringComparison.OrdinalIgnoreCase))
                    return null;
            if (network == null)
            {
                network = new VaultNetwork { Id = nextId++ };
                networks.Add(network);
            }
            network.Name = name;
            return network;
        }

        internal bool Remove(VaultNetwork network)
        {
            if (network == Default || !network.Empty)
                return false;
            foreach (var link in Links)
                if (link != null && link.Network == network)
                    return false;
            if (selected == network.Id)
                selected = 0;
            return networks.Remove(network);
        }

        public void Sim1000ms(float dt)
        {
            Default.Sim1000ms(dt);
            foreach (var network in networks)
                network.Sim1000ms(dt);
        }

        public void Sim200ms(float dt)
        {
            Default.Sim200ms(dt);
            foreach (var network in networks)
                network.Sim200ms(dt);
        }
    }

    internal sealed partial class VaultNetwork
    {
        [Serialize] internal int Id;
        [Serialize] internal string Name;
        [Serialize] internal double Joules;
        [Serialize] internal double Radbolts;
        internal string Title => string.IsNullOrEmpty(Name) ? Text.DEFAULT_NETWORK.ToString() : Name;

        internal bool Empty
        {
            get
            {
                if (Joules != 0 || Radbolts != 0)
                    return false;
                foreach (var stock in stocks.Values)
                    if (stock.Mass != 0)
                        return false;
                foreach (var go in Reserve.items)
                    if (go != null && Owns(go))
                        return false;
                return true;
            }
        }

        // Native Storage serializes whole items. Tag only private reserve stacks,
        // leaving old untagged stock and every item outside the vault untouched.
        private static readonly Tag Assigned = TagManager.Create("OvoniVaultAssigned");
        private Tag owner;
        private Tag Owner => owner.IsValid ? owner : owner = TagManager.Create("OvoniVaultNetwork" + Id);
        internal bool Owns(GameObject item) => Id == 0 ? !item.HasTag(Assigned) : item.HasTag(Owner);

        internal static bool SameOwner(Pickupable first, Pickupable second)
        {
            if (!first.HasTag(Assigned))
                return !second.HasTag(Assigned);
            if (second.HasTag(Assigned))
                foreach (var network in SaveGame.Instance.GetComponent<VaultInventory>().Networks)
                    if (network.Owns(first.gameObject))
                        return network.Owns(second.gameObject);
            return false;
        }

        internal void Mark(GameObject item)
        {
            if (Id == 0)
                return;
            var prefab = item.GetComponent<KPrefabID>();
            prefab.AddTag(Assigned, true);
            prefab.AddTag(Owner, true);
        }

        internal void Release(Pickupable item)
        {
            if (Id == 0)
                return;
            item.KPrefabID.RemoveTag(Owner);
            item.KPrefabID.RemoveTag(Assigned);
        }

        internal bool TransferFrom(Storage source, GameObject item)
        {
            Mark(item);
            if (source.Transfer(item, Reserve, hide_popups: true))
                return true;
            Release(item.GetComponent<Pickupable>());
            return false;
        }
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class VaultLink : KMonoBehaviour
    {
        [Serialize] private int networkId;
        [Serialize] internal float TargetKelvin;
        internal bool HeatBlocked;
        private VaultInventory root;
        private VaultNetwork network;
        internal VaultNetwork Network => network ??= SaveGame.Instance.GetComponent<VaultInventory>().Resolve(networkId);

        protected override void OnSpawn()
        {
            base.OnSpawn();
            root = SaveGame.Instance.GetComponent<VaultInventory>();
            root.Links.Add(this);
            Subscribe((int)GameHashes.CopySettings, data =>
            {
                var source = (GameObject)data;
                if (source == gameObject || source.PrefabID() != gameObject.PrefabID())
                    return;
                var other = source.GetComponent<VaultLink>();
                if (other == null)
                    return;
                Connect(other.Network);
                SetTemperature(other.TargetKelvin);
            });
        }

        protected override void OnCleanUp()
        {
            if (root != null)
                root.Links.Remove(this);
            base.OnCleanUp();
        }

        internal void Connect(VaultNetwork next)
        {
            if (Network == next)
                return;
            GetComponent<VaultSolidPort>()?.Reconnect(next);
            HeatBlocked = false;
            networkId = next.Id;
            network = next;
            GetComponent<VaultPort>()?.Reconnect(next);
            GetComponent<VaultSensor>()?.Reconnect(next);
            var generator = GetComponent<VaultGenerator>();
            if (generator != null)
                generator.Delivered = generator.Offer = 0;
        }

        internal void SetTemperature(float kelvin)
        {
            if (TargetKelvin == kelvin)
                return;
            HeatBlocked = false;
            TargetKelvin = kelvin;
            GetComponent<VaultSolidPort>()?.ChangeTemperature();
        }
    }
}
