using NinjaTrader.Cbi;
using NinjaTrader.Data;

namespace NinjaTrader.Custom.AddOns.ATMBracketManager.Utils
{
    public class OrderParameters
    {
        public Instrument Instrument { get; set; }
        public OrderAction Action { get; set; }
        public OrderType OrderType { get; set; }
        public int Quantity { get; set; }
        public double LimitPrice { get; set; }
        public double StopPrice { get; set; }
        public string Name { get; set; }
    }
}