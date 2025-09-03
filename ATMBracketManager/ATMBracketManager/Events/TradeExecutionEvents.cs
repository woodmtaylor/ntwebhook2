using System;
using NinjaTrader.Custom.AddOns.ATMBracketManager.Models;

namespace NinjaTrader.Custom.AddOns.ATMBracketManager.Events
{
    public class TradeExecutionEvents
    {
        private readonly EventManager _eventManager;
        
        public event Action<TradeDirection> OnTradeExecutionRequested;
        public event Action<string> OnTradeExecutionCompleted;
        public event Action<string> OnTradeExecutionFailed;
        public event Action<ATMTemplate> OnATMTemplateCreated;
        public event Action OnCancelAllOrders;

        public TradeExecutionEvents(EventManager eventManager)
        {
            _eventManager = eventManager;
        }

        public void RequestTradeExecution(TradeDirection direction)
        {
            _eventManager.InvokeEvent(OnTradeExecutionRequested, direction);
        }

        public void TradeExecutionCompleted(string message)
        {
            _eventManager.InvokeEvent(OnTradeExecutionCompleted, message);
        }

        public void TradeExecutionFailed(string error)
        {
            _eventManager.InvokeEvent(OnTradeExecutionFailed, error);
        }

        public void ATMTemplateCreated(ATMTemplate template)
        {
            _eventManager.InvokeEvent(OnATMTemplateCreated, template);
        }

        public void CancelAllOrders()
        {
            _eventManager.InvokeEvent(OnCancelAllOrders);
        }
    }
}