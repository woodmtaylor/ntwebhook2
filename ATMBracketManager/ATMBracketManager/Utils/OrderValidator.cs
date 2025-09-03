using NinjaTrader.Cbi;

namespace NinjaTrader.Custom.AddOns.ATMBracketManager.Utils
{
    public static class OrderValidator
    {
        public static bool ValidateLongSetup(double currentPrice, double stopPrice, double targetPrice)
        {
            return stopPrice < currentPrice && targetPrice > currentPrice && stopPrice > 0 && targetPrice > 0;
        }

        public static bool ValidateShortSetup(double currentPrice, double stopPrice, double targetPrice)
        {
            return stopPrice > currentPrice && targetPrice < currentPrice && stopPrice > 0 && targetPrice > 0;
        }

        public static OrderAction? DetermineOrderAction(double currentPrice, double stopPrice, double targetPrice)
        {
            if (ValidateLongSetup(currentPrice, stopPrice, targetPrice))
                return OrderAction.Buy;
            
            if (ValidateShortSetup(currentPrice, stopPrice, targetPrice))
                return OrderAction.Sell;
            
            return null;
        }

        public static bool ValidateRiskAmount(double riskAmount, double maxRisk)
        {
            return riskAmount > 0 && riskAmount <= maxRisk;
        }

        public static double CalculateRiskRewardRatio(double riskAmount, double rewardAmount)
        {
            if (riskAmount <= 0)
                return 0;
            
            return rewardAmount / riskAmount;
        }
    }
}