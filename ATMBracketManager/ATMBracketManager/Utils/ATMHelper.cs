using System;
using NinjaTrader.Cbi;
using NinjaTrader.Data;

namespace NinjaTrader.Custom.AddOns.ATMBracketManager.Utils
{
    public static class ATMHelper
    {
        public static string GenerateATMStrategyName(string prefix = "ATM_Bracket")
        {
            return $"{prefix}_{DateTime.Now:yyyyMMdd_HHmmss}_{Guid.NewGuid().ToString("N").Substring(0, 8)}";
        }

        public static OrderParameters CreateStopLossParameters(Instrument instrument, OrderAction entryAction, double stopPrice, int quantity)
        {
            return new OrderParameters
            {
                Instrument = instrument,
                Action = entryAction == OrderAction.Buy ? OrderAction.Sell : OrderAction.Buy,
                OrderType = OrderType.StopMarket,
                Quantity = quantity,
                StopPrice = stopPrice,
                Name = "Stop Loss"
            };
        }

        public static OrderParameters CreateTakeProfitParameters(Instrument instrument, OrderAction entryAction, double targetPrice, int quantity)
        {
            return new OrderParameters
            {
                Instrument = instrument,
                Action = entryAction == OrderAction.Buy ? OrderAction.Sell : OrderAction.Buy,
                OrderType = OrderType.Limit,
                Quantity = quantity,
                LimitPrice = targetPrice,
                Name = "Take Profit"
            };
        }
    }
}