using System.Windows.Media;

namespace NinjaTrader.Custom.AddOns.ATMBracketManager.Utils
{
    public static class ColorHelper
    {
        public static Brush GetRiskColor(double riskPercentage)
        {
            if (riskPercentage >= 100)
                return Brushes.Red;
            else if (riskPercentage >= 70)
                return Brushes.Orange;
            else if (riskPercentage >= 50)
                return Brushes.Yellow;
            else
                return Brushes.LightGreen;
        }

        public static SolidColorBrush HexToBrush(string hexColor)
        {
            try
            {
                return new SolidColorBrush((Color)ColorConverter.ConvertFromString(hexColor));
            }
            catch
            {
                return new SolidColorBrush(Colors.Gray);
            }
        }

        public static Brush GetProfitLossColor(double value)
        {
            if (value > 0)
                return Brushes.LightGreen;
            else if (value < 0)
                return Brushes.Red;
            else
                return Brushes.Gray;
        }
    }
}