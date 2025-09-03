using System;
using NinjaTrader.Custom.AddOns.ATMBracketManager.Models;

namespace NinjaTrader.Custom.AddOns.ATMBracketManager.Events
{
    public class RiskCalculationEvents
    {
        private readonly EventManager _eventManager;
        
        public event Action<TradeParameters> OnTradeParametersChanged;
        public event Action<RiskMetrics> OnRiskMetricsUpdated;
        public event Action<bool> OnValidationStatusChanged;
        public event Action<string> OnValidationMessageChanged;
		public event Action<TradeDirection> OnTradeDirectionChanged;

        public RiskCalculationEvents(EventManager eventManager)
        {
            _eventManager = eventManager;
        }

        public void UpdateTradeParameters(TradeParameters parameters)
        {
            _eventManager.InvokeEvent(OnTradeParametersChanged, parameters);
        }

        public void UpdateRiskMetrics(RiskMetrics metrics)
        {
            _eventManager.InvokeEvent(OnRiskMetricsUpdated, metrics);
        }

        public void UpdateValidationStatus(bool isValid)
        {
            _eventManager.InvokeEvent(OnValidationStatusChanged, isValid);
        }

        public void UpdateValidationMessage(string message)
        {
            _eventManager.InvokeEvent(OnValidationMessageChanged, message);
        }
		
		public void UpdateTradeDirection(TradeDirection direction)
		{
			_eventManager.InvokeEvent(OnTradeDirectionChanged, direction);
		}
    }
}