using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Ovoni.Options;
using UnityEngine;
using Text = Ovoni.Mods.DimensionalVault.VaultStrings.BUILDINGS;

namespace Ovoni.Mods.DimensionalVault
{
    public sealed class VaultOptions : OvoniOptions<VaultOptions>
    {
        public VaultOptions() { }

        [JsonConstructor]
        private VaultOptions(int? dimmer, KeyCode? terminalKey)
        {
            // Configs saved before key binding was added always wrote the old zero default.
            if (dimmer.HasValue && (dimmer != 0 || terminalKey.HasValue))
                Dimmer = dimmer.Value;
            if (terminalKey.HasValue)
                TerminalKey = terminalKey.Value;
        }

        [JsonConverter(typeof(StringEnumConverter))]
        public KeyCode TerminalKey { get; set; } = KeyCode.CapsLock;

        private const int WindowWidthMin = 872, WindowWidthMax = 1480;
        private int windowWidth = 1020;
        [Option(WindowWidthMin, WindowWidthMax)]
        public int WindowWidth
        {
            get => windowWidth;
            set => windowWidth = Clamp(value, WindowWidthMin, WindowWidthMax);
        }

        private const int WindowHeightMin = 420, WindowHeightMax = 1000;
        private int windowHeight = 620;
        [Option(WindowHeightMin, WindowHeightMax)]
        public int WindowHeight
        {
            get => windowHeight;
            set => windowHeight = Clamp(value, WindowHeightMin, WindowHeightMax);
        }

        private const int TileWidthMin = 64, TileWidthMax = 144;
        private int tileWidth = 80;
        [Option(TileWidthMin, TileWidthMax)]
        public int TileWidth
        {
            get => tileWidth;
            set => tileWidth = Clamp(value, TileWidthMin, TileWidthMax);
        }

        private const int IconSizeMin = 24, IconSizeMax = 56;
        private int iconSize = 36;
        [Option(IconSizeMin, IconSizeMax)]
        public int IconSize
        {
            get => iconSize;
            set => iconSize = Clamp(value, IconSizeMin, IconSizeMax);
        }

        private const int GapMin = 2, GapMax = 10;
        private int gap = 4;
        [Option(GapMin, GapMax)]
        public int Gap
        {
            get => gap;
            set => gap = Clamp(value, GapMin, GapMax);
        }

        private const int AmountSizeMin = 12, AmountSizeMax = 20;
        private int amountSize = 15;
        [Option(AmountSizeMin, AmountSizeMax)]
        public int AmountSize
        {
            get => amountSize;
            set => amountSize = Clamp(value, AmountSizeMin, AmountSizeMax);
        }

        public bool ShowName { get; set; }
        public bool ShowTemp { get; set; }
        public bool ShowGerms { get; set; }
        private const int RowsMin = 0, RowsMax = 100;
        private int rows = 0;
        [Option(RowsMin, RowsMax)]
        public int Rows
        {
            get => rows;
            set => rows = Clamp(value, RowsMin, RowsMax);
        }

        private const int RowHeightMin = 22, RowHeightMax = 36;
        private int rowHeight = 24;
        [Option(RowHeightMin, RowHeightMax)]
        public int RowHeight
        {
            get => rowHeight;
            set => rowHeight = Clamp(value, RowHeightMin, RowHeightMax);
        }

        private const int HeaderGapMin = 0, HeaderGapMax = 18;
        private int headerGap = 6;
        [Option(HeaderGapMin, HeaderGapMax)]
        public int HeaderGap
        {
            get => headerGap;
            set => headerGap = Clamp(value, HeaderGapMin, HeaderGapMax);
        }

        private const int FontSizeMin = 12, FontSizeMax = 18;
        private int fontSize = 14;
        [Option(FontSizeMin, FontSizeMax)]
        public int FontSize
        {
            get => fontSize;
            set => fontSize = Clamp(value, FontSizeMin, FontSizeMax);
        }

        public bool MeasureRows { get; set; }
        public bool ResourceShade { get; set; }
        public bool VaultShade { get; set; }
        private const int RedMin = 0, RedMax = 100;
        private int red = 0;
        [Option(RedMin, RedMax)]
        public int Red
        {
            get => red;
            set => red = Clamp(value, RedMin, RedMax);
        }

        private const int GreenMin = 0, GreenMax = 100;
        private int green = 0;
        [Option(GreenMin, GreenMax)]
        public int Green
        {
            get => green;
            set => green = Clamp(value, GreenMin, GreenMax);
        }

        private const int BlueMin = 0, BlueMax = 100;
        private int blue = 0;
        [Option(BlueMin, BlueMax)]
        public int Blue
        {
            get => blue;
            set => blue = Clamp(value, BlueMin, BlueMax);
        }

        private const int OpacityMin = 0, OpacityMax = 100;
        private int opacity = 70;
        [Option(OpacityMin, OpacityMax)]
        public int Opacity
        {
            get => opacity;
            set => opacity = Clamp(value, OpacityMin, OpacityMax);
        }

        private const int DimmerMin = 0, DimmerMax = 100;
        internal const int DefaultDimmer = 63;
        private int dimmer = DefaultDimmer;
        [Option(DimmerMin, DimmerMax)]
        public int Dimmer
        {
            get => dimmer;
            set => dimmer = Clamp(value, DimmerMin, DimmerMax);
        }

        internal static readonly OvoniOptionsBuilder<VaultOptions> Menu = new OvoniOptionsBuilder<VaultOptions>()
            .Add(nameof(WindowWidth), Text.OPT_WINDOWWIDTH, Text.FIT_WINDOW, Text.WINDOW)
            .Add(nameof(WindowHeight), Text.OPT_WINDOWHEIGHT, Text.FIT_WINDOW, Text.WINDOW)
            .Add(nameof(TileWidth), Text.OPT_TILEWIDTH, Text.OPT_TILEWIDTH, Text.WINDOW)
            .Add(nameof(IconSize), Text.OPT_ICONSIZE, Text.OPT_ICONSIZE, Text.WINDOW)
            .Add(nameof(Gap), Text.OPT_GAP, Text.OPT_GAP, Text.WINDOW)
            .Add(nameof(AmountSize), Text.OPT_AMOUNTSIZE, Text.OPT_AMOUNTSIZE, Text.WINDOW)
            .Add(nameof(TerminalKey), Text.OPT_KEY, Text.KEY_HINT, Text.WINDOW)
            .AddToggle(nameof(ShowName), Text.OPT_SHOWNAME, Text.FIELDS,
                (Text.ON_HOVER, Text.HOVER_HINT), (Text.ON_CARD, Text.CARD_HINT))
            .AddToggle(nameof(ShowTemp), Text.OPT_SHOWTEMP, Text.FIELDS,
                (Text.ON_HOVER, Text.HOVER_HINT), (Text.ON_CARD, Text.CARD_HINT))
            .AddToggle(nameof(ShowGerms), Text.OPT_SHOWGERMS, Text.FIELDS,
                (Text.ON_HOVER, Text.HOVER_HINT), (Text.ON_CARD, Text.CARD_HINT))
            .Add(nameof(Rows), Text.OPT_ROWS, Text.VAULT_FIT, Text.HUD)
            .Add(nameof(RowHeight), Text.OPT_ROWHEIGHT, Text.OPT_ROWHEIGHT, Text.HUD)
            .Add(nameof(HeaderGap), Text.OPT_HEADERGAP, Text.OPT_HEADERGAP, Text.HUD)
            .Add(nameof(FontSize), Text.OPT_FONTSIZE, Text.OPT_FONTSIZE, Text.HUD)
            .Add(nameof(MeasureRows), Text.OPT_MEASUREROWS, Text.VAULT_LAYOUT_HINT, Text.HUD)
            .Add(nameof(ResourceShade), Text.OPT_RESOURCESHADE, Text.OPT_RESOURCESHADE, Text.MASK)
            .Add(nameof(VaultShade), Text.OPT_VAULTSHADE, Text.OPT_VAULTSHADE, Text.MASK)
            .Add(nameof(Red), Text.OPT_RED, Text.OPT_RED, Text.MASK)
            .Add(nameof(Green), Text.OPT_GREEN, Text.OPT_GREEN, Text.MASK)
            .Add(nameof(Blue), Text.OPT_BLUE, Text.OPT_BLUE, Text.MASK)
            .Add(nameof(Opacity), Text.OPT_OPACITY, Text.OPT_OPACITY, Text.MASK)
            .Add(nameof(Dimmer), Text.OPT_DIMMER, Text.OPT_DIMMER, Text.MASK);
    }
}
