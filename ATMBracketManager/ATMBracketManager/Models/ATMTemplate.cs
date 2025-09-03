using System;

namespace NinjaTrader.Custom.AddOns.ATMBracketManager.Models
{
    public class ATMTemplate
    {
        public string Name { get; set; }
        public double StopLossPrice { get; set; }
        public double TakeProfitPrice { get; set; }
        public int Quantity { get; set; }
        public string Id { get; set; }

        public ATMTemplate()
        {
            Name = "ATM_Bracket_" + DateTime.Now.Ticks;
            Id = Guid.NewGuid().ToString("N");
        }
    }
}