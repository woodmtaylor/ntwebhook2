using NinjaTrader.Cbi;

namespace NinjaTrader.Custom.AddOns.ATMBracketManager.Models
{
    public class TradeParameters
    {
        public int Quantity { get; set; }
        public double StopLossPrice { get; set; }
        public double TakeProfitPrice { get; set; }
        public double EntryPrice { get; set; }
        public OrderAction OrderAction { get; set; }
        public bool IsValid { get; set; }
        public string ValidationMessage { get; set; }

        public TradeParameters()
        {
            Quantity = 1;
            StopLossPrice = 0;
            TakeProfitPrice = 0;
            EntryPrice = 0;
            IsValid = false;
            ValidationMessage = string.Empty;
        }
    }
}