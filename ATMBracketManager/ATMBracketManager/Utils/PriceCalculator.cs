using System;
using NinjaTrader.Core.FloatingPoint;
using NinjaTrader.Data;
using NinjaTrader.Cbi;

namespace NinjaTrader.Custom.AddOns.ATMBracketManager.Utils
{
    public static class PriceCalculator
    {
        public static double CalculateDollarRisk(Instrument instrument, double entryPrice, double stopPrice, int quantity)
        {
            if (instrument == null || quantity <= 0)
                return 0;

            double tickSize = instrument.MasterInstrument.TickSize;
            double pointValue = instrument.MasterInstrument.PointValue;
            
            double priceDifference = Math.Abs(entryPrice - stopPrice);
            double ticks = priceDifference / tickSize;
            
            return ticks * tickSize * pointValue * quantity;
        }

        public static double CalculateDollarProfit(Instrument instrument, double entryPrice, double targetPrice, int quantity)
        {
            if (instrument == null || quantity <= 0)
                return 0;

            double tickSize = instrument.MasterInstrument.TickSize;
            double pointValue = instrument.MasterInstrument.PointValue;
            
            double priceDifference = Math.Abs(targetPrice - entryPrice);
            double ticks = priceDifference / tickSize;
            
            return ticks * tickSize * pointValue * quantity;
        }

        public static int CalculateTicks(Instrument instrument, double price1, double price2)
        {
            if (instrument == null)
                return 0;

            double tickSize = instrument.MasterInstrument.TickSize;
            double priceDifference = Math.Abs(price1 - price2);
            
            return (int)Math.Round(priceDifference / tickSize);
        }

        public static double RoundToTickSize(Instrument instrument, double price)
        {
            if (instrument == null)
                return price;

            double tickSize = instrument.MasterInstrument.TickSize;
            return Math.Round(price / tickSize) * tickSize;
        }

        public static bool IsValidPrice(Instrument instrument, double price)
        {
            if (instrument == null || price <= 0)
                return false;

            double tickSize = instrument.MasterInstrument.TickSize;
            double remainder = price % tickSize;
            
            return remainder.ApproxCompare(0) == 0 || remainder.ApproxCompare(tickSize) == 0;
        }
    }
}