using System.Collections.Generic;
using KSerialization;
using UnityEngine;
using Text = Ovoni.Mods.SweepBox.SweepBoxStrings.BUILDINGS;

namespace Ovoni.Mods.SweepBox
{
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class SweepBox : KMonoBehaviour, ISingleSliderControl, ICheckboxControl
    {
        internal const int DefaultTonnes = 1000;
        private const int MaxTonnes = 10000;
        [Serialize] private int tonnes = DefaultTonnes;
        [Serialize] private bool initialized;
        [Serialize] private bool showReminder = true;

        private Storage storage;
        private FilteredStorage deliveries;
        private Notification reminder;

        protected override void OnPrefabInit()
        {
            base.OnPrefabInit();
            storage = GetComponent<Storage>();
            deliveries = new FilteredStorage(this, new[] { GameTags.LiquidSource, GameTags.GasSource },
                null, false, Db.Get().ChoreTypes.StorageFetch);
            Subscribe((int)GameHashes.CopySettings, OnCopySettings);
            Subscribe((int)GameHashes.MarkForDeconstruct, Remove);
            Subscribe((int)GameHashes.RefreshUserMenu, RefreshMenu);
        }

        protected override void OnSpawn()
        {
            base.OnSpawn();
            storage.capacityKg = tonnes * 1000f;
            if (!initialized)
            {
                // An empty selection is meaningful after the player has edited a box.
                initialized = true;
                storage.SetOnlyFetchMarkedItems(true);
                var accepted = new HashSet<Tag>();
                foreach (Tag category in storage.storageFilters)
                    accepted.UnionWith(DiscoveredResources.Instance.GetDiscoveredResourcesFromTag(category));
                GetComponent<TreeFilterable>().UpdateFilters(accepted);
            }
            deliveries.FilterChanged();
            UpdateReminder();
        }

        public string CheckboxTitleKey => "STRINGS.BUILDINGS.OVONISWEEPBOX_ALERTS";
        public string CheckboxLabel => Text.OVONISWEEPBOX_SHOW;
        public string CheckboxTooltip => Ovoni.UI.ToggleText.Hint(Text.OVONISWEEPBOX_TOGGLE, Text.OVONISWEEPBOX_MUTED);
        public bool GetCheckboxValue() => showReminder;

        public void SetCheckboxValue(bool value)
        {
            showReminder = value;
            UpdateReminder();
        }

        private void UpdateReminder()
        {
            if (showReminder == (reminder != null)) return;
            if (!showReminder)
            {
                GetComponent<Notifier>().Remove(reminder);
                reminder = null;
                return;
            }
            // The notification screen groups identical titles and cycles through their focus targets.
            reminder = new Notification(Text.OVONISWEEPBOX_REMINDER, NotificationType.Neutral,
                (group, data) => Text.OVONISWEEPBOX_HINT, expires: false,
                custom_click_callback: FocusBox, click_focus: transform)
                { playSound = false };
            GetComponent<Notifier>().Add(reminder);
        }

        private void FocusBox(object data)
        {
            Vector3 position = transform.position;
            position.z = -40f;
            // SelectTool rejects objects outside the active world until the camera transition completes.
            GameUtil.FocusCameraOnWorld(gameObject.GetMyWorldId(), position, callback: () =>
            {
                if (this != null) SelectTool.Instance.Select(GetComponent<KSelectable>());
            });
        }

        protected override void OnCleanUp()
        {
            GetComponent<Notifier>().Remove(reminder);
            deliveries.CleanUp();
            base.OnCleanUp();
        }

        private void RefreshMenu(object data)
        {
            Game.Instance.userMenu.AddButton(gameObject, new KIconButtonMenu.ButtonInfo("action_deconstruct",
                Text.OVONISWEEPBOX_REMOVE, () => Remove(null), Action.NumActions, tooltipText: Text.OVONISWEEPBOX_DROP));
        }

        private void Remove(object data)
        {
            // Drop before DeleteObject so Storage's destruction handler cannot vent the canisters.
            storage.DropAll(vent_gas: false, dump_liquid: false);
            gameObject.DeleteObject();
        }

        private void OnCopySettings(object data)
        {
            var source = (data as GameObject)?.GetComponent<SweepBox>();
            if (source != null) SetSliderValue(source.tonnes, 0);
        }

        public string SliderTitleKey => "STRINGS.BUILDINGS.OVONISWEEPBOX_CAPACITY";
        public string SliderUnits => Text.OVONISWEEPBOX_UNIT;
        public int SliderDecimalPlaces(int index) => 0;
        public float GetSliderMin(int index) => 1;
        public float GetSliderMax(int index) => MaxTonnes;
        public float GetSliderValue(int index) => tonnes;
        public string GetSliderTooltipKey(int index) => "STRINGS.BUILDINGS.OVONISWEEPBOX_LIMIT";
        public string GetSliderTooltip(int index) => Text.OVONISWEEPBOX_LIMIT;

        public void SetSliderValue(float value, int index)
        {
            int limit = Mathf.RoundToInt(Mathf.Clamp(value, 1f, MaxTonnes));
            if (limit == tonnes) return;
            tonnes = limit;
            storage.capacityKg = tonnes * 1000f;
            deliveries.FilterChanged();
        }
    }
}
