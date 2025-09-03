using System;

namespace NinjaTrader.Custom.AddOns.ATMBracketManager.Events
{
    public class MarketDataEvents
    {
        private readonly EventManager _eventManager;
        
        public event Action<double> OnPriceUpdated;
        public event Action<double, double> OnBidAskUpdated;
        public event Action<string> OnConnectionStatusChanged;
        public event Action OnMarketDataSubscribed;
        public event Action OnMarketDataUnsubscribed;

        public MarketDataEvents(EventManager eventManager)
        {
            _eventManager = eventManager;
        }

        public void UpdatePrice(double price)
        {
            _eventManager.InvokeEvent(OnPriceUpdated, price);
        }

        public void UpdateBidAsk(double bid, double ask)
        {
            _eventManager.InvokeEvent(OnBidAskUpdated, bid, ask);
        }

        public void UpdateConnectionStatus(string status)
        {
            _eventManager.InvokeEvent(OnConnectionStatusChanged, status);
        }

        public void MarketDataSubscribed()
        {
            _eventManager.InvokeEvent(OnMarketDataSubscribed);
        }

        public void MarketDataUnsubscribed()
        {
            _eventManager.InvokeEvent(OnMarketDataUnsubscribed);
        }
    }
}