using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KSerialization;
using Ovoni.Options;
using Ovoni.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Ovoni.Mods.PiTweak.PiOptions;
using Text = Ovoni.Mods.PiTweak.PiStrings.UI.OVONIPITWEAK;

namespace Ovoni.Mods.PiTweak
{
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class PackageHistory : KMonoBehaviour
    {
        [Serialize] internal string id;
        [Serialize] internal string facade;
        [Serialize] internal float quantity;
    }

    [HarmonyPatch]
    internal static class Pod
    {
        internal static bool External, ExternalRefresh;
        private static bool Shuffle => Active.Shuffle && !External && !ExternalRefresh;
        private static bool Reroll => Active.Reroll && !External && !ExternalRefresh;
        private static CarePackageInfo requested;
        private static bool first;
        private static float nextRoll;

        [HarmonyPostfix, HarmonyPatch(typeof(SaveGame), "OnPrefabInit")]
        private static void History(SaveGame __instance)
        {
            if (!External && Active.KeepPackage) __instance.gameObject.AddOrGet<PackageHistory>();
            first = true;
            nextRoll = 0;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(ImmigrantScreen), "OnProceed")]
        private static void Remember(List<ITelepadDeliverable> ___selectedDeliverables)
        {
            if (External || !Active.KeepPackage) return;
            first = true;
            if (___selectedDeliverables.FirstOrDefault() is CarePackageContainer.CarePackageInstanceData choice)
            {
                var history = SaveGame.Instance.GetComponent<PackageHistory>();
                history.id = choice.info.id;
                history.quantity = choice.info.quantity;
                history.facade = choice.info.facadeID;
            }
        }

        [HarmonyPrefix, HarmonyPatch(typeof(Immigration), nameof(Immigration.RandomCarePackage))]
        private static bool Offer(List<CarePackageInfo> ___carePackages, ref CarePackageInfo __result)
        {
            if (External) return true;
            if (requested != null)
            {
                __result = requested;
                return false;
            }
            if (!Active.KeepPackage || !first || SaveGame.Instance == null) return true;
            first = false;
            var history = SaveGame.Instance.GetComponent<PackageHistory>();
            if (history == null || string.IsNullOrEmpty(history.id)) return true;
            __result = ___carePackages.FirstOrDefault(p => p.id == history.id && p.facadeID == history.facade &&
                p.quantity == history.quantity && (p.requirement == null || p.requirement()));
            return __result == null;
        }

        [HarmonyPostfix, HarmonyPatch(typeof(ImmigrantScreen), "Initialize")]
        private static void Initialize(ImmigrantScreen __instance, KButton ___rejectButton)
        {
            if (Reroll) ___rejectButton.GetComponentInChildren<LocText>().SetText(Text.AGAIN);
            Enable(__instance);
        }

        private static void Enable(ImmigrantScreen screen)
        {
            if (!Shuffle) return;
            foreach (var card in screen.GetComponentsInChildren<CharacterContainer>(true))
            {
                card.SetReshufflingState(true);
                var models = Traverse.Create(card).Field("modelDropDown").GetValue<DropDown>();
                var canvas = models?.transform.Find("ScrollRect")?.GetComponent<Canvas>();
                if (canvas != null && screen.TryGetComponent<Canvas>(out var parent))
                    canvas.sortingOrder = parent.sortingOrder + 1;
            }
        }

        [HarmonyPrefix, HarmonyPatch(typeof(ImmigrantScreen), "OnRejectAll")]
        private static bool Again(ImmigrantScreen __instance)
        {
            if (!Reroll) return true;
            if (Time.unscaledTime >= nextRoll)
            {
                nextRoll = Time.unscaledTime + 0.35f;
                __instance.DebugShuffleOptionsInstant();
                Enable(__instance);
            }
            return false;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(CharacterContainer), nameof(CharacterContainer.Reshuffle))]
        private static void Candidate(CharacterSelectionController ___controller, ref bool is_starter)
        {
            if (Shuffle && ___controller is ImmigrantScreen) is_starter = false;
        }

        [HarmonyPostfix, HarmonyPatch(typeof(CarePackageContainer), "OnSpawn")]
        private static void Package(CarePackageContainer __instance, CharacterSelectionController ___controller)
        {
            if (External || (!Active.PickPackage && !Shuffle) || !(___controller is ImmigrantScreen)) return;
            var ui = new Widgets(__instance.GetComponentInChildren<LocText>(true).font);
            void Button(string name, string title, int left, UnityEngine.Events.UnityAction click)
            {
                var button = ui.Button(__instance.transform, name, title, left, 6, 100, 30, click);
                button.anchorMin = button.anchorMax = button.pivot = new Vector2(0.5f, 1);
                button.anchoredPosition = new Vector2(left, 36);
                button.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            }
            if (Shuffle) Button("PiRoll", Text.ROLL, Active.PickPackage ? -54 : 0, () => Replace(__instance, null));
            if (Active.PickPackage) Button("PiPick", Text.PICK, Shuffle ? 54 : 0, () => Picker.Show(__instance, ui));
        }

        internal static void Replace(CarePackageContainer card, CarePackageInfo info)
        {
            var screen = ImmigrantScreen.instance;
            if (screen == null || card == null) return;
            if (screen.IsSelected(card.carePackageInstanceData)) card.DeselectDeliverable();
            else screen.RemoveLast();
            requested = info;
            try { Traverse.Create(card).Method("Reshuffle", false).GetValue(); }
            finally { requested = null; }
        }
    }

    internal static class Picker
    {
        private const int Size = 10;

        private static string Caption(CarePackageInfo item)
        {
            GameObject prefab = Assets.GetPrefab(item.id);
            string name = prefab != null ? prefab.GetProperName() : item.id.ToTag().ProperName();
            if (!string.IsNullOrEmpty(item.facadeID) && item.facadeID != "SELECTRANDOM")
                name = EquippableFacade.GetNameOverride(item.id, item.facadeID);
            string amount = item.quantity.ToString("0.##");
            if (ElementLoader.FindElementByName(item.id) != null) amount = GameUtil.GetFormattedMass(item.quantity);
            else if (EdiblesManager.GetFoodInfo(item.id)?.CaloriesPerUnit > 0)
                amount = GameUtil.GetFormattedCaloriesForItem(item.id, item.quantity);
            return name + "  ×  " + amount;
        }

        internal static void Show(CarePackageContainer card, Widgets ui)
        {
            var packages = Traverse.Create(Immigration.Instance).Field("carePackages").GetValue<List<CarePackageInfo>>();
            if (packages == null) return;
            var items = packages.Where(p => p != null).Select(p => (Info: p, Title: Caption(p)))
                .OrderBy(p => p.Title).ToList();
            var screen = Widgets.Dialog<OptionsScreen>(ImmigrantScreen.instance.transform, "PiPackages");
            if (screen == null) return;
            screen.ConsumeMouseScroll = true;
            var panel = ui.Window(screen.transform, "Panel", Text.PICK, 650, 548, screen.Deactivate, 260);
            var search = ui.Search(panel, Text.FIND, 298, Widgets.FieldTop, 300);
            var rows = new RectTransform[Size];
            var visible = items;
            int page = 0;
            for (int i = 0; i < Size; i++)
            {
                int index = i;
                var row = ui.Button(panel, "Package" + i, null, Widgets.Margin, Widgets.TabTop + i * 44, 624, 40, () =>
                {
                    Pod.Replace(card, visible[page * Size + index].Info);
                    screen.Deactivate();
                });
                rows[i] = row;
                ui.Label(row, "", 52, 0, 560, 40, 16, true);
                Widgets.Box(row, "Icon", 8, 3, 34, 34).gameObject.AddComponent<Image>().preserveAspect = true;
            }
            RectTransform prev = null, next = null;
            var counter = ui.Label(panel, "", 140, 499, 370, 36);
            prev = ui.Button(panel, "Previous", Text.PREVIOUS, 13, 499, 120, 36, () => { page--; Refresh(); });
            next = ui.Button(panel, "Next", Text.NEXT, 517, 499, 120, 36, () => { page++; Refresh(); });
            void Refresh()
            {
                int pages = (visible.Count + Size - 1) / Size;
                prev.GetComponent<Button>().interactable = page > 0;
                next.GetComponent<Button>().interactable = page + 1 < pages;
                counter.text = pages == 0 ? Text.EMPTY.ToString() : $"{page + 1} / {pages}";
                for (int i = 0; i < Size; i++)
                {
                    int index = page * Size + i;
                    var row = rows[i];
                    row.gameObject.SetActive(index < visible.Count);
                    if (index >= visible.Count) continue;
                    var item = visible[index];
                    row.GetComponentInChildren<TextMeshProUGUI>(true).text = item.Title;
                    var image = row.Find("Icon").GetComponent<Image>();
                    var prefab = Assets.GetPrefab(item.Info.id);
                    image.sprite = prefab == null ? null : Def.GetUISprite(prefab).first;
                    image.enabled = image.sprite != null;
                }
            }
            search.onValueChanged.AddListener(query =>
            {
                visible = items.Where(p => p.Title.IndexOf(query.Trim(), System.StringComparison.CurrentCultureIgnoreCase) >= 0 ||
                    p.Info.id.IndexOf(query.Trim(), System.StringComparison.OrdinalIgnoreCase) >= 0).ToList();
                page = 0;
                Refresh();
            });
            Refresh();
            screen.Activate();
        }
    }
}
