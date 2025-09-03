using NinjaTrader.Cbi;
using NinjaTrader.Data;
using System.Windows.Media;

namespace NinjaTrader.Custom.AddOns.ATMBracketManager.Configs
{
    public class Config
    {
        private static readonly Config _instance = new Config();

        private Config() { }

        public static Config Instance
        {
            get { return _instance; }
        }

        public Account Account { get; set; }
        public string AccountName { get; set; }
        public Instrument Instrument { get; set; }
        public int DefaultContracts { get; set; }
        public double MaxRiskAmount { get; set; }
        public bool ShowRiskWarnings { get; set; }
        public Brush WarningColor { get; set; }
    }

    public static class UIColors
    {
        public const string MAIN_GRID_BG = "#2C2C34";
        public const string INPUT_BG = "#3C3C44";
        public const string INPUT_BORDER = "#5C5C64";
        public const string TEXT_PRIMARY = "#E7E7E7";
        public const string TEXT_SECONDARY = "#B0B0B0";
        public const string BUTTON_BUY_BG = "#097969";
        public const string BUTTON_BUY_HOVER = "#0A8A79";
        public const string BUTTON_SELL_BG = "#D2042D";
        public const string BUTTON_SELL_HOVER = "#E21540";
        public const string BUTTON_DISABLED_BG = "#505050";
        public const string STATUS_SUCCESS = "#097969";
        public const string STATUS_WARNING = "#FFBF00";
        public const string STATUS_ERROR = "#D2042D";
        public const string RISK_NORMAL = "#E7E7E7";
        public const string RISK_WARNING = "#FFBF00";
        public const string RISK_DANGER = "#D2042D";
        public const string PROFIT_COLOR = "#00FF00";
    }
}