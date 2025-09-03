using System;
using NinjaTrader.Data;
using NinjaTrader.Cbi;

namespace NinjaTrader.Custom.AddOns.ATMBracketManager.Utils
{
    public static class FormatHelper
    {
        public static string FormatPrice(Instrument instrument, double price)
        {
            if (instrument == null)
                return price.ToString("F2");

            return instrument.MasterInstrument.FormatPrice(price);
        }

        public static string FormatCurrency(double amount)
        {
            return $"${Math.Abs(amount):F2}";
        }

        public static string FormatRatio(double ratio)
        {
            if (double.IsNaN(ratio) || double.IsInfinity(ratio))
                return "N/A";
            
            return $"1:{ratio:F2}";
        }

        public static string FormatPercentage(double percentage)
        {
            return $"{percentage:F1}%";
        }

        public static string FormatTicks(int ticks)
        {
            return $"{ticks} tick{(ticks != 1 ? "s" : "")}";
        }
    }
}