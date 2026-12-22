using System.Collections.Generic;
using HarmonyLib;
using KSerialization;
using Ovoni.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ovoni.Mods.PiTweak
{
    // A seed's prefab selects the species. Its subspecies is a separate delivery filter.
    [HarmonyPatch]
    [SerializationConfig(MemberSerialization.OptIn)]
    internal sealed class SeedOrder : KMonoBehaviour, ISaveLoadable
    {
        [Serialize] private string requested;
        [Serialize] private bool initialized;

        internal static List<(Tag Id, string Label)> Choices(Tag seed)
        {
            var result = new List<(Tag, string)> { (Tag.Invalid, PiStrings.AnySeed) };
            var catalog = PlantSubSpeciesCatalog.Instance;
            if (!seed.IsValid || catalog == null) return result;
            var prefab = Assets.TryGetPrefab(seed);
            var mutant = prefab != null ? prefab.GetComponent<MutantPlant>() : null;
            if (mutant == null) return result;
            var species = mutant.SpeciesID;
            result.Add((PlantSubSpeciesCatalog.SubSpeciesInfo.SubSpeciesIDFromMutations(species, null), PiStrings.OriginalSeed));
            var variants = catalog.GetAllSubSpeciesForSpecies(species);
            if (variants != null)
                foreach (var variant in variants)
                    if (!variant.IsOriginal && catalog.IsSubSpeciesIdentified(variant.ID))
                        result.Add((variant.ID, variant.GetMutationsNames()));
            return result;
        }

        [HarmonyPostfix, HarmonyPatch(typeof(ProductInfoScreen), nameof(ProductInfoScreen.ConfigureScreen),
            typeof(BuildingDef), typeof(string))]
        private static void Configure(ProductInfoScreen __instance, BuildingDef def)
        {
            var picker = __instance.GetComponent<SeedPicker>();
            bool show = def?.PrefabID == NaturalSite.Plant && DlcManager.FeatureClusterSpaceEnabled();
            if (show && picker == null) picker = __instance.gameObject.AddComponent<SeedPicker>();
            if (picker != null) picker.Configure(__instance, show);
        }

        [HarmonyPrefix, HarmonyPatch(typeof(FetchList2), nameof(FetchList2.Submit))]
        private static void Select(FetchList2 __instance)
        {
            if (__instance.Destination == null || __instance.FetchOrders.Count != 1 ||
                !__instance.Destination.TryGetComponent<SeedOrder>(out var site)) return;
            var seed = site.GetComponent<Constructable>().SelectedElementsTags[0];
            if (!site.initialized)
            {
                site.initialized = true;
                var picker = PlanScreen.Instance?.ProductInfoScreen?.GetComponent<SeedPicker>();
                site.requested = picker != null ? picker.Preference(seed) : "";
            }
            if (string.IsNullOrEmpty(site.requested)) return;
            __instance.FetchOrders.Clear();
            __instance.Add(new HashSet<Tag> { seed }, new Tag(site.requested));
        }

        [HarmonyPostfix, HarmonyPatch(typeof(Constructable), "OnRefreshUserMenu")]
        private static void Menu(Constructable __instance, FetchList2 ___fetchList)
        {
            if (!__instance.TryGetComponent<SeedOrder>(out var site) || ___fetchList == null ||
                ___fetchList.IsComplete || ___fetchList.Destination.items.Count > 0) return;
            var seed = __instance.SelectedElementsTags[0];
            var choices = Choices(seed);
            if (choices.Count < 2) return;
            int index = Mathf.Max(0, choices.FindIndex(c => c.Id.Name == site.requested));
            var fetch = ___fetchList;
            Game.Instance.userMenu.AddButton(site.gameObject, new KIconButtonMenu.ButtonInfo("action_switch_toggle",
                PiStrings.SeedFilter + choices[index].Label, () =>
                {
                    if (fetch.IsComplete || fetch.Destination.items.Count > 0) return;
                    var next = choices[(index + 1) % choices.Count];
                    site.requested = next.Id.IsValid ? next.Id.Name : "";
                    var prior = fetch.FetchOrders[0];
                    prior.Cancel("Changed seed filter");
                    fetch.FetchOrders.Clear();
                    fetch.Add(new HashSet<Tag> { seed }, next.Id);
                    fetch.FetchOrders[0].Submit(prior.OnComplete, true);
                    Game.Instance.userMenu.Refresh(site.gameObject);
                }, Action.NumActions, null, null, null, PiStrings.SeedTip));
        }
    }

    internal sealed class SeedPicker : MonoBehaviour
    {
        private RectTransform button;
        private ProductInfoScreen panel;
        private Tag selected;
        private List<(Tag Id, string Label)> choices;
        private int index;

        internal string Preference(Tag seed) => enabled && selected == seed && index > 0 ? choices[index].Id.Name : "";

        internal void Configure(ProductInfoScreen owner, bool show)
        {
            panel = owner;
            enabled = show;
            if (button == null && show)
            {
                var ui = new Widgets(panel.productDescriptionText.font);
                button = ui.Button(panel.materialSelectionPanel.transform, "PiSeedFilter", "", 0, 0, 256, 32, Cycle);
                button.gameObject.AddComponent<LayoutElement>().preferredHeight = 32;
            }
            if (button != null) button.gameObject.SetActive(false);
            selected = Tag.Invalid;
            index = 0;
        }

        private void LateUpdate()
        {
            var tag = panel.materialSelectionPanel.CurrentSelectedElement;
            if (tag == selected) return;
            selected = tag;
            choices = SeedOrder.Choices(tag);
            button.gameObject.SetActive(choices.Count > 1);
            index = -1;
            Cycle();
        }

        private void Cycle()
        {
            index = (index + 1) % choices.Count;
            button.GetComponentInChildren<TextMeshProUGUI>(true).text = PiStrings.SeedFilter + choices[index].Label;
        }
    }
}
