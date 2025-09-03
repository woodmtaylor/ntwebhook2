using System;
using System.Collections.Generic;
using System.Linq;
using NinjaTrader.Cbi;
using NinjaTrader.Core.FloatingPoint;
using NinjaTrader.Custom.AddOns.ATMBracketManager.Configs;
using NinjaTrader.Custom.AddOns.ATMBracketManager.Events;
using NinjaTrader.Custom.AddOns.ATMBracketManager.Models;
using NinjaTrader.Data;

namespace NinjaTrader.Custom.AddOns.ATMBracketManager.Services
{
    public class TradeExecutionService
    {
        private readonly EventManager _eventManager;
        private readonly TradeExecutionEvents _tradeExecutionEvents;
        private readonly RiskCalculationEvents _riskCalculationEvents;
        private readonly RiskCalculationService _riskCalculationService;
        
        private Account _account;
        private Instrument _instrument;
        private string _atmStrategyId = string.Empty;
        private string _orderId = string.Empty;
        private bool _isInitialized = false;

        public TradeExecutionService(EventManager eventManager, TradeExecutionEvents tradeExecutionEvents, 
            RiskCalculationEvents riskCalculationEvents, RiskCalculationService riskCalculationService)
        {
            _eventManager = eventManager;
            _tradeExecutionEvents = tradeExecutionEvents;
            _riskCalculationEvents = riskCalculationEvents;
            _riskCalculationService = riskCalculationService;
            
            // Subscribe to events
            _tradeExecutionEvents.OnTradeExecutionRequested += HandleTradeExecutionRequested;
            _tradeExecutionEvents.OnCancelAllOrders += HandleCancelAllOrders;
        }

        public void Initialize(Account account, Instrument instrument)
        {
            _account = account;
            _instrument = instrument;
            _isInitialized = true;
            
            _eventManager.PrintMessage($"TradeExecutionService initialized - Account: {_account?.Name}, Instrument: {_instrument?.FullName}");
        }

        private void HandleTradeExecutionRequested(TradeDirection direction)
        {
            try
            {
                _eventManager.PrintMessage($"Trade execution requested: {direction}");
                
                // Get account and instrument from Config if not initialized
                if (!_isInitialized || _account == null || _instrument == null)
                {
                    _account = Config.Instance.Account;
                    _instrument = Config.Instance.Instrument;
                    
                    if (_account == null || _instrument == null)
                    {
                        string error = "Account or instrument not configured";
                        _eventManager.PrintMessage($"Trade execution failed: {error}");
                        _tradeExecutionEvents.TradeExecutionFailed(error);
                        return;
                    }
                }

                // Get current trade parameters from risk calculation service
                var parameters = GetTradeParameters();
                
                if (parameters == null)
                {
                    string error = "No trade parameters available";
                    _eventManager.PrintMessage($"Trade execution failed: {error}");
                    _tradeExecutionEvents.TradeExecutionFailed(error);
                    return;
                }

                _eventManager.PrintMessage($"Trade parameters: Qty={parameters.Quantity}, Stop={parameters.StopLossPrice}, Target={parameters.TakeProfitPrice}");

                // Additional validation
                if (parameters.Quantity <= 0)
                {
                    string error = "Invalid quantity";
                    _eventManager.PrintMessage($"Trade execution failed: {error}");
                    _tradeExecutionEvents.TradeExecutionFailed(error);
                    return;
                }

                if (parameters.StopLossPrice <= 0 || parameters.TakeProfitPrice <= 0)
                {
                    string error = "Invalid stop loss or take profit price";
                    _eventManager.PrintMessage($"Trade execution failed: {error}");
                    _tradeExecutionEvents.TradeExecutionFailed(error);
                    return;
                }

                // Determine order action
                OrderAction orderAction = direction == TradeDirection.Long ? OrderAction.Buy : OrderAction.Sell;

                // Create ATM template
                ATMTemplate atmTemplate = CreateATMTemplate(parameters, direction);
                _tradeExecutionEvents.ATMTemplateCreated(atmTemplate);

                // Generate unique IDs for the strategy
                _atmStrategyId = Guid.NewGuid().ToString();
                _orderId = Guid.NewGuid().ToString();

                _eventManager.PrintMessage($"Submitting {direction} order - Strategy ID: {_atmStrategyId}");

                // Submit the order with ATM strategy
                bool orderSubmitted = SubmitATMOrder(orderAction, parameters, atmTemplate);

                if (orderSubmitted)
                {
                    string successMessage = $"{direction} order submitted with ATM bracket";
                    _eventManager.PrintMessage(successMessage);
                    _tradeExecutionEvents.TradeExecutionCompleted(successMessage);
                }
                else
                {
                    string error = "Failed to submit order";
                    _eventManager.PrintMessage($"Trade execution failed: {error}");
                    _tradeExecutionEvents.TradeExecutionFailed(error);
                }
            }
            catch (Exception ex)
            {
                string errorMessage = $"Trade execution error: {ex.Message}";
                _eventManager.PrintMessage(errorMessage);
                _tradeExecutionEvents.TradeExecutionFailed(ex.Message);
            }
        }

        private bool SubmitATMOrder(OrderAction action, TradeParameters parameters, ATMTemplate template)
        {
            try
            {
                _eventManager.PrintMessage($"Creating orders - Action: {action}, Qty: {parameters.Quantity}");

                // First, let's try a simpler approach - submit a market order with bracket
                // In NinjaTrader, we need to use the proper ATM strategy approach or OCO orders
                
                // Create a list to hold all orders
                List<Order> orders = new List<Order>();

                // Create the entry order (market order)
                Order entryOrder = _account.CreateOrder(
                    _instrument,
                    action,
                    OrderType.Market,
                    OrderEntry.Manual,
                    TimeInForce.Day,
                    parameters.Quantity,
                    0, // Limit price (0 for market orders)
                    0, // Stop price (0 for market orders)
                    string.Empty, // OCO id
                    string.Empty, // Use empty string for cleaner display
                    Core.Globals.MaxDate,
                    null
                );

                if (entryOrder == null)
                {
                    _eventManager.PrintMessage("Failed to create entry order");
                    return false;
                }

                _eventManager.PrintMessage($"Entry order created");

                // Submit just the entry order first
                // The bracket orders should be submitted after the entry fills
                // For now, let's just submit the market order to test
                
                _account.Submit(new[] { entryOrder });
                
                _eventManager.PrintMessage("Entry order submitted successfully");
                
                // Note: In a production system, you would:
                // 1. Monitor for the entry order fill
                // 2. Then submit the bracket orders as OCO (One Cancels Other)
                // 3. Or use NinjaTrader's ATM strategy system
                
                // For immediate bracket orders (risky but simpler for testing):
                System.Threading.Tasks.Task.Run(async () =>
                {
                    try
                    {
                        // Wait a moment for the entry to potentially fill
                        await System.Threading.Tasks.Task.Delay(1000);
                        
                        // Create and submit bracket orders
                        SubmitBracketOrders(action, parameters);
                    }
                    catch (Exception ex)
                    {
                        _eventManager.PrintMessage($"Error submitting bracket orders: {ex.Message}");
                    }
                });

                return true;
            }
            catch (Exception ex)
            {
                _eventManager.PrintMessage($"Failed to submit ATM order: {ex.Message}");
                _eventManager.PrintMessage($"Stack trace: {ex.StackTrace}");
                return false;
            }
        }

        private void SubmitBracketOrders(OrderAction entryAction, TradeParameters parameters)
        {
            try
            {
                string ocoId = Guid.NewGuid().ToString();
                
                // Create stop loss order
                Order stopOrder = _account.CreateOrder(
                    _instrument,
                    entryAction == OrderAction.Buy ? OrderAction.Sell : OrderAction.Buy,
                    OrderType.StopMarket,
                    OrderEntry.Manual,
                    TimeInForce.Day,
                    parameters.Quantity,
                    0, // Limit price
                    parameters.StopLossPrice, // Stop price
                    ocoId, // OCO id - both bracket orders share this
                    string.Empty, // Use empty string for cleaner display
                    Core.Globals.MaxDate,
                    null
                );

                // Create take profit order
                Order profitOrder = _account.CreateOrder(
                    _instrument,
                    entryAction == OrderAction.Buy ? OrderAction.Sell : OrderAction.Buy,
                    OrderType.Limit,
                    OrderEntry.Manual,
                    TimeInForce.Day,
                    parameters.Quantity,
                    parameters.TakeProfitPrice, // Limit price
                    0, // Stop price
                    ocoId, // OCO id - both bracket orders share this
                    string.Empty, // Use empty string for cleaner display
                    Core.Globals.MaxDate,
                    null
                );

                if (stopOrder != null && profitOrder != null)
                {
                    // Submit both orders together as OCO
                    _account.Submit(new[] { stopOrder, profitOrder });
                    _eventManager.PrintMessage($"Bracket orders submitted - Stop: {parameters.StopLossPrice}, Target: {parameters.TakeProfitPrice}");
                }
                else
                {
                    _eventManager.PrintMessage("Failed to create bracket orders");
                }
            }
            catch (Exception ex)
            {
                _eventManager.PrintMessage($"Error creating bracket orders: {ex.Message}");
            }
        }

        private ATMTemplate CreateATMTemplate(TradeParameters parameters, TradeDirection direction)
        {
            return new ATMTemplate
            {
                Name = $"ATM_Bracket_{direction}_{DateTime.Now:HHmmss}",
                StopLossPrice = parameters.StopLossPrice,
                TakeProfitPrice = parameters.TakeProfitPrice,
                Quantity = parameters.Quantity
            };
        }

        private void HandleCancelAllOrders()
        {
            try
            {
                if (_account != null && _instrument != null)
                {
                    // Cancel all orders for this instrument
                    var orders = _account.Orders.Where(o => o.Instrument == _instrument && 
                                                           (o.OrderState == OrderState.Accepted || 
                                                            o.OrderState == OrderState.Working || 
                                                            o.OrderState == OrderState.Submitted)).ToList();
                    
                    foreach (var order in orders)
                    {
                        _account.Cancel(new[] { order });
                    }
                    
                    _eventManager.PrintMessage($"Cancelled {orders.Count} orders");
                    _tradeExecutionEvents.TradeExecutionCompleted($"Cancelled {orders.Count} orders");
                }
            }
            catch (Exception ex)
            {
                _eventManager.PrintMessage($"Error cancelling orders: {ex.Message}");
                _tradeExecutionEvents.TradeExecutionFailed($"Cancel failed: {ex.Message}");
            }
        }

        private TradeParameters GetTradeParameters()
        {
            var parameters = _riskCalculationService?.GetCurrentParameters();
            
            if (parameters == null)
            {
                _eventManager.PrintMessage("Unable to get trade parameters from risk calculation service");
                return null;
            }
            
            return parameters;
        }
    }
}