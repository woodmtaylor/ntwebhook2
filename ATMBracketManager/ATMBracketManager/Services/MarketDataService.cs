using System;
using System.Linq;
using NinjaTrader.Cbi;
using NinjaTrader.Core.FloatingPoint;
using NinjaTrader.Custom.AddOns.ATMBracketManager.Configs;
using NinjaTrader.Custom.AddOns.ATMBracketManager.Events;
using NinjaTrader.Custom.AddOns.ATMBracketManager.Models;
using NinjaTrader.Data;

namespace NinjaTrader.Custom.AddOns.ATMBracketManager.Services
{
    public class MarketDataService
    {
        private readonly EventManager _eventManager;
        private readonly MarketDataEvents _marketDataEvents;
        
        private Instrument _instrument;
        private MarketData _marketData;
        private bool _isSubscribed;

        public MarketDataService(EventManager eventManager, MarketDataEvents marketDataEvents)
        {
            _eventManager = eventManager;
            _marketDataEvents = marketDataEvents;
            _isSubscribed = false;
        }

        public void Initialize(Instrument instrument)
        {
            _instrument = instrument;
            if (_instrument != null)
            {
                _marketData = _instrument.MarketData;
            }
        }

        public void StartDataFeed()
        {
            if (_instrument == null || _isSubscribed)
                return;

            try
            {
                if (!_instrument.Dispatcher.HasShutdownStarted)
                {
                    _instrument.Dispatcher.InvokeAsync(() =>
                    {
                        _instrument.MarketData.Update += OnMarketDataUpdate;
                        _isSubscribed = true;
                        _marketDataEvents.MarketDataSubscribed();
                        
                        // Send initial snapshot
                        if (_marketData != null)
                        {
                            double lastPrice = _marketData.Last?.Price ?? 0;
                            double bidPrice = _marketData.Bid?.Price ?? 0;
                            double askPrice = _marketData.Ask?.Price ?? 0;
                            
                            _marketDataEvents.UpdatePrice(lastPrice);
                            _marketDataEvents.UpdateBidAsk(bidPrice, askPrice);
                        }
                    });
                }
            }
            catch (Exception ex)
            {
                _eventManager.PrintMessage($"Error starting market data feed: {ex.Message}");
            }
        }

        public void StopDataFeed()
        {
            if (_instrument == null || !_isSubscribed)
                return;

            try
            {
                _instrument.MarketData.Update -= OnMarketDataUpdate;
                _isSubscribed = false;
                _marketDataEvents.MarketDataUnsubscribed();
            }
            catch (Exception ex)
            {
                _eventManager.PrintMessage($"Error stopping market data feed: {ex.Message}");
            }
        }

        private void OnMarketDataUpdate(object sender, MarketDataEventArgs e)
        {
            try
            {
                if (e.MarketDataType == MarketDataType.Last)
                {
                    _marketDataEvents.UpdatePrice(e.Price);
                }
                else if (e.MarketDataType == MarketDataType.Bid || e.MarketDataType == MarketDataType.Ask)
                {
                    double bidPrice = _marketData.Bid?.Price ?? 0;
                    double askPrice = _marketData.Ask?.Price ?? 0;
                    _marketDataEvents.UpdateBidAsk(bidPrice, askPrice);
                }
            }
            catch (Exception ex)
            {
                _eventManager.PrintMessage($"Error processing market data update: {ex.Message}");
            }
        }

        public void Cleanup()
        {
            StopDataFeed();
            _instrument = null;
            _marketData = null;
        }
    }
}