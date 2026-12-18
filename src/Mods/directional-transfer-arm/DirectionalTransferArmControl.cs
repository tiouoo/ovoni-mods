using HarmonyLib;
using KSerialization;
using UnityEngine;
using Text = Ovoni.Mods.DirectionalTransferArm.DirectionalTransferArmStrings.UI.UISIDESCREENS.DIRECTIONALTRANSFERARM;

namespace Ovoni.Mods.DirectionalTransferArm
{
    public sealed class DirectionalTransferArmControl : KMonoBehaviour, IMultiSliderControl, ICheckboxControl
    {
        private const int MaximumRange = 128;
        private const int DefaultRange = 7;
        private const string TitleKey = "STRINGS.UI.UISIDESCREENS.DIRECTIONALTRANSFERARM.TITLE";
        private const string LeftKey = "STRINGS.UI.UISIDESCREENS.DIRECTIONALTRANSFERARM.LEFT";
        private const string UpKey = "STRINGS.UI.UISIDESCREENS.DIRECTIONALTRANSFERARM.UP";
        private const string RightKey = "STRINGS.UI.UISIDESCREENS.DIRECTIONALTRANSFERARM.RIGHT";
        private const string DownKey = "STRINGS.UI.UISIDESCREENS.DIRECTIONALTRANSFERARM.DOWN";

        [Serialize] private int left = DefaultRange;
        [Serialize] private int up = DefaultRange;
        [Serialize] private int right = DefaultRange;
        [Serialize] private int down = DefaultRange;
        [Serialize] private bool crossWalls;

#pragma warning disable CS0649, CS0169 // Klei injects these fields through component attributes.
        [MyCmpReq] private SolidTransferArm solidTransferArm;
        [MyCmpReq] private RangeVisualizer rangeVisualizer;
        [MyCmpAdd] private CopyBuildingSettings copyBuildingSettings;
#pragma warning restore CS0649, CS0169

        private ISliderControl[] sliderControls;

        public int Left => left;
        public int Up => up;
        public int Right => right;
        public int Down => down;
        public bool CrossWalls => crossWalls;

        string IMultiSliderControl.SidescreenTitleKey => TitleKey;
        bool IMultiSliderControl.SidescreenEnabled() => true;
        ISliderControl[] IMultiSliderControl.sliderControls => sliderControls ?? (sliderControls = new ISliderControl[]
        {
            new DirectionSlider(this, 0, LeftKey),
            new DirectionSlider(this, 1, UpKey),
            new DirectionSlider(this, 2, RightKey),
            new DirectionSlider(this, 3, DownKey)
        });

        public string CheckboxTitleKey => TitleKey;
        public string CheckboxLabel => Text.CROSS_WALLS;
        public string CheckboxTooltip => Text.WALL_TOOLTIP;

        protected override void OnPrefabInit()
        {
            base.OnPrefabInit();
            Subscribe((int)GameHashes.CopySettings, OnCopySettings);
        }

        protected override void OnSpawn()
        {
            base.OnSpawn();
            UpdateRange();
        }

        private float GetSliderValue(int sliderIndex)
        {
            switch (sliderIndex)
            {
                case 0: return left;
                case 1: return up;
                case 2: return right;
                case 3: return down;
                default: return 0f;
            }
        }

        private void SetSliderValue(float value, int sliderIndex)
        {
            int range = Mathf.Clamp(Mathf.RoundToInt(value), 0, MaximumRange);
            switch (sliderIndex)
            {
                case 0: left = range; break;
                case 1: up = range; break;
                case 2: right = range; break;
                case 3: down = range; break;
                default: return;
            }

            UpdateRange();
        }

        private sealed class DirectionSlider : ISliderControl
        {
            private readonly DirectionalTransferArmControl owner;
            private readonly int direction;

            public string SliderTitleKey { get; }
            public string SliderUnits => Text.UNITS;

            public DirectionSlider(DirectionalTransferArmControl owner, int direction, string titleKey)
            {
                this.owner = owner;
                this.direction = direction;
                SliderTitleKey = titleKey;
            }

            public int SliderDecimalPlaces(int sliderIndex) => 0;
            public float GetSliderMin(int sliderIndex) => 0f;
            public float GetSliderMax(int sliderIndex) => MaximumRange;
            public float GetSliderValue(int sliderIndex) => owner.GetSliderValue(direction);
            public void SetSliderValue(float value, int sliderIndex) => owner.SetSliderValue(value, direction);
            public string GetSliderTooltipKey(int sliderIndex) => SliderTitleKey;
            public string GetSliderTooltip(int sliderIndex) => string.Format(Text.RANGE_TOOLTIP, MaximumRange);
        }

        public bool GetCheckboxValue() => crossWalls;

        public void SetCheckboxValue(bool value)
        {
            crossWalls = value;
            UpdateRange();
        }

        private void OnCopySettings(object data)
        {
            GameObject sourceObject = data as GameObject;
            if (sourceObject == null)
            {
                return;
            }

            DirectionalTransferArmControl source = sourceObject.GetComponent<DirectionalTransferArmControl>();
            if (source == null)
            {
                return;
            }

            left = source.left;
            up = source.up;
            right = source.right;
            down = source.down;
            crossWalls = source.crossWalls;
            UpdateRange();
        }

        private void UpdateRange()
        {
            int scanRange = Mathf.Max(Mathf.Max(left, right), Mathf.Max(up, down));
            solidTransferArm.pickupRange = scanRange;
            Traverse.Create(solidTransferArm)
                .Field("choreConsumer")
                .GetValue<ChoreConsumer>()
                .SetReach(scanRange);

            rangeVisualizer.RangeMin = new Vector2I(-left, -down);
            rangeVisualizer.RangeMax = new Vector2I(right, up);
            rangeVisualizer.BlockingCb = crossWalls ? NeverBlocks : Grid.IsSolidCell;
        }

        private static bool NeverBlocks(int cell)
        {
            return false;
        }
    }
}
