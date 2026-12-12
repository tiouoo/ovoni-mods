using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace Ovoni.Mods.FluidVault
{
    [HarmonyPatch(typeof(PinnedResourcesPanel), nameof(PinnedResourcesPanel.Render1000ms))]
    internal static class VaultPanelPatch
    {
        private static void Postfix(PinnedResourcesPanel __instance)
        {
            if (SaveGame.Instance == null || !__instance.rowContainer.activeInHierarchy)
                return;
            VaultInventory inventory = SaveGame.Instance.GetComponent<VaultInventory>();
            if (inventory != null && inventory.Stocks.Count > 0)
                __instance.gameObject.AddOrGet<VaultPanel>().Refresh(__instance, inventory);
        }
    }

    // Keep our rows out of WorldInventory and the vanilla pin/notification dictionaries.
    public sealed class VaultPanel : KMonoBehaviour
    {
        private const int PageSize = 6;
        private readonly List<Element> visible = new List<Element>();
        private readonly Row[] rows = new Row[PageSize];
        private Row header;
        private Row next;
        private int page;
        private bool expanded = true;
        private int previousCount = -1;

        internal void Refresh(PinnedResourcesPanel panel, VaultInventory inventory)
        {
            visible.Clear();
            foreach (KeyValuePair<int, FluidStock> pair in inventory.Stocks)
            {
                if (pair.Value.Mass <= 0)
                    continue;
                Element element = ElementLoader.FindElementByHash((SimHashes)pair.Key);
                if (element != null)
                    visible.Add(element);
            }
            if (visible.Count == 0 && header == null)
                return;

            if (header == null)
            {
                header = new Row(panel, () =>
                {
                    expanded = !expanded;
                    previousCount = -1;
                    Refresh(panel, inventory);
                });
                for (int i = 0; i < PageSize; i++)
                    rows[i] = new Row(panel, null);
                next = new Row(panel, () =>
                {
                    page++;
                    Refresh(panel, inventory);
                });
                next.Name.SetText(VaultStrings.BUILDINGS.VAULT_NEXT);
                next.Value.SetText(">>");
                next.GameObject.transform.SetAsFirstSibling();
                for (int i = PageSize - 1; i >= 0; i--)
                    rows[i].GameObject.transform.SetAsFirstSibling();
                header.GameObject.transform.SetAsFirstSibling();
                panel.rowContainer.GetComponent<QuickLayout>().ForceUpdate();
            }

            int pages = Math.Max(1, (visible.Count + PageSize - 1) / PageSize);
            page %= pages;
            if (previousCount != visible.Count)
            {
                header.GameObject.SetActive(visible.Count > 0);
                header.Name.SetText((expanded ? "▼ " : "▶ ") + VaultStrings.BUILDINGS.VAULT_TITLE);
                header.Value.SetText(visible.Count.ToString());
                next.GameObject.SetActive(expanded && pages > 1);
                previousCount = visible.Count;
            }
            for (int i = 0; i < PageSize; i++)
            {
                int index = page * PageSize + i;
                bool show = expanded && index < visible.Count;
                if (rows[i].GameObject.activeSelf != show)
                    rows[i].GameObject.SetActive(show);
                if (show)
                {
                    Element element = visible[index];
                    rows[i].Show(element, (float)inventory.Stocks[(int)element.id].Mass);
                }
            }
        }

        private sealed class Row
        {
            internal readonly GameObject GameObject;
            internal readonly LocText Name;
            internal readonly LocText Value;
            private readonly Image icon;
            private Element lastElement;
            private float lastMass = -1f;

            internal Row(PinnedResourcesPanel panel, System.Action click)
            {
                GameObject = Util.KInstantiateUI(panel.linePrefab, panel.rowContainer);
                HierarchyReferences refs = GameObject.GetComponent<HierarchyReferences>();
                Name = refs.GetReference<LocText>("NameLabel");
                Value = refs.GetReference<LocText>("ValueLabel");
                icon = refs.GetReference<Image>("Icon");
                icon.enabled = click == null;
                refs.GetReference<MultiToggle>("PinToggle").gameObject.SetActive(false);
                refs.GetReference<MultiToggle>("NotifyToggle").gameObject.SetActive(false);
                refs.GetReference<MultiToggle>("NewLabel").gameObject.SetActive(false);
                GameObject.GetComponent<MultiToggle>().onClick += click;
            }

            internal void Show(Element element, float mass)
            {
                if (lastElement != element)
                {
                    var sprite = Def.GetUISprite(element.tag);
                    icon.sprite = sprite.first;
                    icon.color = sprite.second;
                    Name.SetText(element.tag.ProperNameStripLink());
                    lastElement = element;
                }
                if (lastMass != mass)
                {
                    Value.SetText(GameUtil.GetFormattedMass(mass));
                    lastMass = mass;
                }
            }
        }
    }
}
