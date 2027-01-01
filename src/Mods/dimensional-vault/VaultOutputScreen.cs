using System.Collections.Generic;
using HarmonyLib;
using Ovoni.UI;
using TMPro;
using Text = Ovoni.Mods.DimensionalVault.VaultStrings.BUILDINGS;
using UnityEngine;
using UnityEngine.UI;

namespace Ovoni.Mods.DimensionalVault
{
    [HarmonyPatch(typeof(DetailsScreen), "OnPrefabInit")]
    internal static class VaultScreenPatch
    {
        private static void Postfix(DetailsScreen __instance, List<DetailsScreen.SideScreenRef> ___sideScreens)
        {
            const DetailsScreen.SidescreenTabTypes tab = DetailsScreen.SidescreenTabTypes.Config;
            var root = new GameObject("OvoniDimensionalVaultOutput", typeof(RectTransform));
            root.SetActive(false);
            root.transform.SetParent(__instance.GetTabOfType(tab).bodyInstance.transform, false);
            var screen = root.AddComponent<VaultOutputScreen>();
            screen.ContentContainer = root;
            ___sideScreens.Add(new DetailsScreen.SideScreenRef
            {
                name = root.name,
                tab = tab,
                screenPrefab = screen,
                screenInstance = screen
            });
        }
    }

    public sealed partial class VaultOutputScreen : SideScreenContent, IRender1000ms
    {
        private Widgets ui;
        private GameObject target;
        private RectTransform body;
        private TextMeshProUGUI summary;
        private TextMeshProUGUI action;
        private VaultLink link;
        private TextMeshProUGUI networkLabel, averageLabel;
        private RectTransform networkRow;
        private VaultNetwork displayedNetwork;
        private VaultPort pipe;
        private VaultSolidPort solid;
        private VaultGenerator generator;
        private VaultSensor sensor;
        private VaultRadboltDevice radbolt;
        private bool HasSettings => radbolt == null && target.GetComponent<VaultCharger>() == null;

        public override bool IsValidForTarget(GameObject go) => go != null &&
            (go.GetComponent<VaultPort>() != null || go.GetComponent<VaultSolidPort>() != null ||
             go.GetComponent<VaultGenerator>() != null || go.GetComponent<VaultCharger>() != null ||
             go.GetComponent<VaultSensor>() != null || go.GetComponent<VaultRadboltDevice>() != null);

        public override string GetTitle() => target == null ? Text.VAULT_TITLE.ToString() :
            target.GetComponent<KSelectable>().GetName();

        public override void SetTarget(GameObject go)
        {
            target = go;
            link = go.GetComponent<VaultLink>();
            pipe = go.GetComponent<VaultPort>();
            solid = go.GetComponent<VaultSolidPort>();
            generator = go.GetComponent<VaultGenerator>();
            sensor = go.GetComponent<VaultSensor>();
            radbolt = go.GetComponent<VaultRadboltDevice>();
            if (body == null)
            {
                var layout = gameObject.AddOrGet<LayoutElement>();
                layout.minHeight = layout.preferredHeight = 56;
                layout.preferredWidth = 280;
                ui = new Widgets(PinnedResourcesPanel.Instance.headerButton.GetComponentInChildren<LocText>(true).font);
                body = Widgets.Box(transform, "Controls", 0, 0, 256, 56);
                body.anchorMin = body.anchorMax = body.pivot = new Vector2(0.5f, 1);
                summary = ui.Label(body, "", 4, 8, 155, 38, 15);
                summary.color = Widgets.Ink;
                var open = ui.Button(body, "Open", "", 165, 10, 86, 36, () =>
                    VaultTerminal.ShowTerminal(target, !HasSettings));
                action = open.GetComponentInChildren<TextMeshProUGUI>();
                BuildFilter();
                BuildConnection();
            }
            displayedNetwork = null;
            action.text = HasSettings ? Text.EDIT : Text.DETAILS;
            ShowMode();
            Render1000ms(0);
        }

        public override void ClearTarget()
        {
            target = null;
            solid = null;
        }

        public void Render1000ms(float dt)
        {
            if (target == null)
                return;
            RefreshConnection();
            if (pipe != null)
            {
                Tag selected = pipe.Selected;
                if (!selected.IsValid || selected == GameTags.Void)
                    summary.text = pipe.Output ? Text.VAULT_IDLE : Text.VAULT_ALL;
                else if (pipe.StrainCount > 1)
                    summary.text = selected.ProperNameStripLink() + " (" + pipe.StrainCount + ")";
                else summary.text = VaultGerms.Name(selected, pipe.Disease);
            }
            else if (solid != null)
            {
                if (solid.FilterMode)
                {
                    if (knownCount != DiscoveredResources.Instance.GetDiscovered().Count ||
                        knownStock != link.Network.GetEntries().Count)
                        LoadMaterials();
                    else
                        RefreshChecks();
                }
                else
                    summary.text = solid.Summary();
            }
            else if (sensor != null)
                summary.text = sensor.Summary;
            else if (radbolt != null)
            {
                summary.text = VaultInventory.FormatRadbolts(link.Network.Radbolts);
                if (radbolt is VaultRadboltCollector collector)
                    summary.text += "\n" + string.Format(Text.YIELD, collector.PerCycle.ToString("#,0.###"));
            }
            else if (generator != null)
                summary.text = string.Format(Text.WATTS, GameUtil.GetFormattedWattage(generator.Delivered / VaultPower.Step),
                    generator.Limit == VaultGenerator.MaxWatts ? Text.AUTO_POWER.ToString() : GameUtil.GetFormattedWattage(generator.Limit));
            else
                summary.text = GameUtil.GetFormattedJoules((float)link.Network.Joules);
        }
    }
}
