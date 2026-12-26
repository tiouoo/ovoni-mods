using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using KSerialization;
using UnityEngine;
using Text = Ovoni.Mods.DirectionalTransferArm.DirectionalTransferArmStrings.UI.UISIDESCREENS.DIRECTIONALTRANSFERARM;

namespace Ovoni.Mods.DirectionalTransferArm
{
    public sealed class DirectionalTransferArmControl : KMonoBehaviour, IMultiSliderControl, ICheckboxControl
    {
        private const int MaximumRange = 128;
        internal const int DefaultRange = 7;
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
        [MyCmpReq] private Rotatable rotatable;
        [MyCmpReq] private RangeVisualizer rangeVisualizer;
        [MyCmpAdd] private CopyBuildingSettings copyBuildingSettings;
#pragma warning restore CS0649, CS0169

        private ISliderControl[] sliderControls;
        private byte[] worldIds;
        private bool[] blockers;
        private int cachedCell = -1;

        // AsyncUpdate runs on worker threads. Resolve the component once per scan without Unity calls.
        private static readonly ConditionalWeakTable<SolidTransferArm, DirectionalTransferArmControl> Controls =
            new ConditionalWeakTable<SolidTransferArm, DirectionalTransferArmControl>();

        internal static DirectionalTransferArmControl Find(SolidTransferArm arm)
        {
            Controls.TryGetValue(arm, out var control);
            return control;
        }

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
        public string CheckboxTooltip => Ovoni.UI.ToggleText.Hint(Text.WALL_TOOLTIP, Text.BLOCKED_TOOLTIP);

        protected override void OnPrefabInit()
        {
            base.OnPrefabInit();
            Subscribe((int)GameHashes.CopySettings, OnCopySettings);
        }

        protected override void OnSpawn()
        {
            base.OnSpawn();
            Controls.Add(solidTransferArm, this);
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
            cachedCell = -1;
            int scanRange = Mathf.Max(Mathf.Max(left, right), Mathf.Max(up, down));
            // The next scan cannot see stale cells outside a smaller scan square.
            if (scanRange < solidTransferArm.pickupRange)
            {
                var cells = Traverse.Create(solidTransferArm).Field("reachableCells").GetValue<HashSet<int>>();
                foreach (int cell in cells)
                {
                    MinionGroupProber.Get().Vacate(cell);
                }
                cells.Clear();
            }
            solidTransferArm.pickupRange = scanRange;
            Traverse.Create(solidTransferArm)
                .Field("choreConsumer")
                .GetValue<ChoreConsumer>()
                .SetReach(Mathf.Max(1, scanRange));

            // RangeVisualizerEffect rotates local offsets back into world space.
            Orientation orientation = rotatable.Orientation;
            Orientation inverse = orientation == Orientation.R90 ? Orientation.R270 :
                orientation == Orientation.R270 ? Orientation.R90 : orientation;
            CellOffset a = Rotatable.GetRotatedCellOffset(-left, -down, inverse);
            CellOffset b = Rotatable.GetRotatedCellOffset(right, up, inverse);
            rangeVisualizer.RangeMin = new Vector2I(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y));
            rangeVisualizer.RangeMax = new Vector2I(Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
            rangeVisualizer.TexSize = new Vector2I(Mathf.Max(64, left + right + 1), Mathf.Max(64, up + down + 1));
            rangeVisualizer.BlockingCb = crossWalls ? NeverBlocks : Grid.IsSolidCell;
        }

        // Compare the exact inputs to CanReach. All lines of sight stay within
        // this rectangle. Through-wall scans only need to check world boundaries.
        // This runs on the arm's worker, without Unity calls or a shared mutable cache.
        internal bool CanReuseReach(int cell)
        {
            if (solidTransferArm.pickupRange < 16 || !Grid.IsValidCell(cell))
                return false;

            Grid.CellToXY(cell, out int x, out int y);
            int x0 = System.Math.Max(0, x - left);
            int y0 = System.Math.Max(0, y - down);
            int width = System.Math.Min(Grid.WidthInCells, x + right + 1) - x0;
            int height = System.Math.Min(Grid.HeightInCells, y + up + 1) - y0;
            int size = width * height;
            var ids = Grid.WorldIdx;
            bool unchanged = cachedCell == cell && worldIds?.Length == size;
            if (worldIds?.Length != size)
                worldIds = new byte[size];
            if (!crossWalls && blockers?.Length != size)
                blockers = new bool[size];

            int offset = 0;
            for (int row = 0; row < height; row++)
            {
                int start = Grid.XYToCell(x0, y0 + row);
                for (int i = 0; i < width; i++, offset++)
                {
                    byte world = ids[start + i];
                    if (worldIds[offset] != world)
                    {
                        unchanged = false;
                        worldIds[offset] = world;
                    }
                    if (crossWalls)
                        continue;
                    bool solid = Grid.IsSolidCell(start + i);
                    if (blockers[offset] != solid)
                    {
                        unchanged = false;
                        blockers[offset] = solid;
                    }
                }
            }
            cachedCell = cell;
            return unchanged;
        }

        internal bool CanReach(int x, int y, int targetX, int targetY)
        {
            if (targetX < x - left || targetX > x + right || targetY < y - down || targetY > y + up ||
                targetX < 0 || targetX >= Grid.WidthInCells ||
                !Grid.IsValidCellInWorld(Grid.XYToCell(targetX, targetY), Grid.WorldIdx[Grid.XYToCell(x, y)]))
            {
                return false;
            }

            return crossWalls || Grid.TestLineOfSight(x, y, targetX, targetY, Grid.IsSolidCell, true);
        }

        private static bool NeverBlocks(int cell)
        {
            return false;
        }
    }
}
