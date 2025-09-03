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
    public class RiskCalculationService
    {
        private readonly EventManager _eventManager;
        private readonly RiskCalculationEvents _riskCalculationEvents;
        private readonly MarketDataEvents _marketDataEvents;
        
        private TradeParameters _currentParameters;
        private RiskMetrics _currentMetrics;
        private double _currentPrice;
        private Instrument _instrument;
        private bool _isInitialized = false;

        public RiskCalculationService(EventManager eventManager, RiskCalculationEvents riskCalculationEvents, MarketDataEvents marketDataEvents)
        {
            _eventManager = eventManager;
            _riskCalculationEvents = riskCalculationEvents;
            _marketDataEvents = marketDataEvents;
            
            _currentParameters = new TradeParameters();
            _currentMetrics = new RiskMetrics();
            
            // Subscribe to events
            _riskCalculationEvents.OnTradeParametersChanged += HandleTradeParametersChanged;
            _marketDataEvents.OnPriceUpdated += HandlePriceUpdated;
            _marketDataEvents.OnMarketDataSubscribed += HandleMarketDataSubscribed;
        }

        public void Initialize(Instrument instrument, double initialPrice = 0)
        {
            _instrument = instrument;
            if (initialPrice > 0)
            {
                _currentPrice = initialPrice;
                _currentMetrics.CurrentPrice = initialPrice;
            }
            _isInitialized = true;
            
            // Log initialization
            _eventManager.PrintMessage($"RiskCalculationService initialized - Instrument: {_instrument?.FullName}, Price: {_currentPrice}");
        }

        private void HandleMarketDataSubscribed()
        {
            // Trigger recalculation when market data is available
            if (_currentParameters != null)
            {
                CalculateRiskMetrics();
            }
        }

        private void HandleTradeParametersChanged(TradeParameters parameters)
        {
            _eventManager.PrintMessage($"Trade parameters changed: Q={parameters.Quantity}, Stop={parameters.StopLossPrice}, Target={parameters.TakeProfitPrice}");
            _currentParameters = parameters;
            
            // Always try to calculate, even if price is 0 (will show invalid setup)
            CalculateRiskMetrics();
        }

        private void HandlePriceUpdated(double price)
        {
            _currentPrice = price;
            _currentMetrics.CurrentPrice = price;
            
            // Only recalculate if we have valid parameters
            if (_currentParameters != null && 
                (_currentParameters.StopLossPrice > 0 || _currentParameters.TakeProfitPrice > 0))
            {
                CalculateRiskMetrics();
            }
        }

        private void CalculateRiskMetrics()
        {
            // Ensure we have an instrument from Config if not initialized
            if (_instrument == null)
            {
                _instrument = Config.Instance.Instrument;
            }

            _eventManager.PrintMessage($"CalculateRiskMetrics - Instrument: {_instrument?.FullName}, Price: {_currentPrice}, Stop: {_currentParameters?.StopLossPrice}, Target: {_currentParameters?.TakeProfitPrice}");
            
            if (_instrument == null || _currentParameters == null)
            {
                _eventManager.PrintMessage("CalculateRiskMetrics: Missing instrument or parameters");
                UpdateMetricsWithError("Missing configuration");
                return;
            }

            // If we don't have a current price yet, show a waiting status
            if (_currentPrice <= 0)
            {
                UpdateMetricsWithError("Waiting for market data...");
                return;
            }

            // Check if stop and target are set
            if (_currentParameters.StopLossPrice <= 0 || _currentParameters.TakeProfitPrice <= 0)
            {
                UpdateMetricsWithError("Enter stop loss and take profit prices");
                return;
            }

            try
            {
                double tickSize = _instrument.MasterInstrument.TickSize;
                double pointValue = _instrument.MasterInstrument.PointValue;
                
                // Validate tick increments first
                if (!IsValidTickIncrement(_currentParameters.StopLossPrice))
                {
                    UpdateMetricsWithError("Stop Loss must end in .00, .25, .50, or .75");
                    _riskCalculationEvents.UpdateValidationMessage("Stop Loss must end in .00, .25, .50, or .75");
                    _riskCalculationEvents.UpdateValidationStatus(false);
                    _riskCalculationEvents.UpdateTradeDirection(TradeDirection.None);
                    return;
                }

                if (!IsValidTickIncrement(_currentParameters.TakeProfitPrice))
                {
                    UpdateMetricsWithError("Take Profit must end in .00, .25, .50, or .75");
                    _riskCalculationEvents.UpdateValidationMessage("Take Profit must end in .00, .25, .50, or .75");
                    _riskCalculationEvents.UpdateValidationStatus(false);
                    _riskCalculationEvents.UpdateTradeDirection(TradeDirection.None);
                    return;
                }

                // Determine trade direction
                TradeDirection direction = DetermineTradeDirection();

                if (direction == TradeDirection.None)
                {
                    UpdateMetricsWithError("Invalid price configuration");
                    _riskCalculationEvents.UpdateValidationMessage("Invalid price configuration - check stop/target relative to current price");
                    _riskCalculationEvents.UpdateValidationStatus(false);
                    _riskCalculationEvents.UpdateTradeDirection(TradeDirection.None);
                    return;
                }

                // Update the parameters with the determined direction
                _currentParameters.OrderAction = direction == TradeDirection.Long ? 
                    OrderAction.Buy : OrderAction.Sell;

                // Calculate stop and target distances in ticks
                double stopDistance = Math.Abs(_currentPrice - _currentParameters.StopLossPrice) / tickSize;
                double targetDistance = Math.Abs(_currentParameters.TakeProfitPrice - _currentPrice) / tickSize;
                
                // Calculate dollar amounts
                double dollarRisk = stopDistance * tickSize * pointValue * _currentParameters.Quantity;
                double potentialProfit = targetDistance * tickSize * pointValue * _currentParameters.Quantity;
                
                // Calculate risk/reward ratio
                double riskRewardRatio = stopDistance > 0 ? targetDistance / stopDistance : 0;
                
                // Check if risk exceeds maximum
                bool exceedsMaxRisk = dollarRisk > Config.Instance.MaxRiskAmount;
                
                // Determine risk status
                string riskStatus = GetRiskStatus(dollarRisk, exceedsMaxRisk);
                
                // Update metrics
                _currentMetrics = new RiskMetrics
                {
                    CurrentPrice = _currentPrice,
                    DollarRisk = dollarRisk,
                    PotentialProfit = potentialProfit,
                    RiskRewardRatio = riskRewardRatio,
                    ExceedsMaxRisk = exceedsMaxRisk,
                    StopDistance = stopDistance,
                    TargetDistance = targetDistance,
                    RiskStatus = riskStatus
                };
                
                // Validate trade setup
                bool isValid = ValidateTradeSetup(direction);
                
                // Fire all update events
                _riskCalculationEvents.UpdateRiskMetrics(_currentMetrics);
                _riskCalculationEvents.UpdateValidationStatus(isValid && !exceedsMaxRisk);
                _riskCalculationEvents.UpdateTradeDirection(direction);
                
                _eventManager.PrintMessage($"Risk calculated - Risk: ${dollarRisk:F2}, Profit: ${potentialProfit:F2}, R:R: {riskRewardRatio:F2}, Valid: {isValid}");
            }
            catch (Exception ex)
            {
                _eventManager.PrintMessage($"Error calculating risk metrics: {ex.Message}");
                UpdateMetricsWithError("Calculation error");
            }
        }

        private void UpdateMetricsWithError(string errorMessage)
        {
            _currentMetrics = new RiskMetrics
            {
                CurrentPrice = _currentPrice,
                RiskStatus = errorMessage,
                DollarRisk = 0,
                PotentialProfit = 0,
                RiskRewardRatio = 0
            };
            _riskCalculationEvents.UpdateRiskMetrics(_currentMetrics);
        }

        private TradeDirection DetermineTradeDirection()
        {
            if (_currentParameters.StopLossPrice.ApproxCompare(0) == 0 ||
                _currentParameters.TakeProfitPrice.ApproxCompare(0) == 0 ||
                _currentPrice.ApproxCompare(0) == 0)
                return TradeDirection.None;

            // Long setup: stop below current price, target above
            if (_currentParameters.StopLossPrice < _currentPrice && 
                _currentParameters.TakeProfitPrice > _currentPrice)
                return TradeDirection.Long;

            // Short setup: stop above current price, target below
            if (_currentParameters.StopLossPrice > _currentPrice && 
                _currentParameters.TakeProfitPrice < _currentPrice)
                return TradeDirection.Short;

            return TradeDirection.None;
        }

        private bool ValidateTradeSetup(TradeDirection direction)
        {
            if (direction == TradeDirection.None)
            {
                _riskCalculationEvents.UpdateValidationMessage("Invalid price configuration");
                return false;
            }

            if (_currentParameters.Quantity <= 0)
            {
                _riskCalculationEvents.UpdateValidationMessage("Quantity must be greater than 0");
                return false;
            }

            if (_currentMetrics.ExceedsMaxRisk)
            {
                _riskCalculationEvents.UpdateValidationMessage($"Risk ${_currentMetrics.DollarRisk:F2} exceeds maximum ${Config.Instance.MaxRiskAmount:F2}");
                return false;
            }

            if (_currentMetrics.RiskRewardRatio < 0.1)
            {
                _riskCalculationEvents.UpdateValidationMessage("Risk/Reward ratio too low (< 0.1)");
                return false;
            }
            
            if (_currentMetrics.RiskRewardRatio > 20)
            {
                _riskCalculationEvents.UpdateValidationMessage("Risk/Reward ratio too high (> 20)");
                return false;
            }

            _riskCalculationEvents.UpdateValidationMessage("Trade setup valid");
            return true;
        }

        private string GetRiskStatus(double dollarRisk, bool exceedsMax)
        {
            if (exceedsMax)
                return "EXCEEDS MAXIMUM";
            
            // Check R:R ratio status
            if (_currentMetrics != null)
            {
                if (_currentMetrics.RiskRewardRatio < 0.1)
                    return "R:R TOO LOW";
                    
                if (_currentMetrics.RiskRewardRatio > 20)
                    return "R:R TOO HIGH";
            }
            
            return "ACCEPTABLE";
        }

        private bool IsValidTickIncrement(double price)
        {
            if (price <= 0)
                return true; // Allow 0 values (they'll be caught by other validation)
                
            // Get the decimal part
            double decimalPart = price - Math.Floor(price);
            
            // Round to avoid floating point precision issues
            decimalPart = Math.Round(decimalPart, 2);
            
            // Check if it's a valid tick increment (.00, .25, .50, .75)
            return decimalPart == 0.00 || 
                   Math.Abs(decimalPart - 0.25) < 0.01 || 
                   Math.Abs(decimalPart - 0.50) < 0.01 || 
                   Math.Abs(decimalPart - 0.75) < 0.01;
        }

        public TradeDirection GetCurrentTradeDirection()
        {
            return DetermineTradeDirection();
        }

        public TradeParameters GetCurrentParameters()
        {
            return _currentParameters;
        }

        public RiskMetrics GetCurrentMetrics()
        {
            return _currentMetrics;
        }
    }
}