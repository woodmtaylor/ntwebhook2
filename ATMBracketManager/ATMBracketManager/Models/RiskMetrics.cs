namespace NinjaTrader.Custom.AddOns.ATMBracketManager.Models
{
    public class RiskMetrics
    {
        public double CurrentPrice { get; set; }
        public double DollarRisk { get; set; }
        public double PotentialProfit { get; set; }
        public double RiskRewardRatio { get; set; }
        public bool ExceedsMaxRisk { get; set; }
        public double StopDistance { get; set; }
        public double TargetDistance { get; set; }
        public string RiskStatus { get; set; }

        public RiskMetrics()
        {
            CurrentPrice = 0;
            DollarRisk = 0;
            PotentialProfit = 0;
            RiskRewardRatio = 0;
            ExceedsMaxRisk = false;
            StopDistance = 0;
            TargetDistance = 0;
            RiskStatus = "Not Calculated";
        }
    }
}