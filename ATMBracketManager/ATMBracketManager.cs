using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Xml.Serialization;
using NinjaTrader.Cbi;
using NinjaTrader.Core.FloatingPoint;
using NinjaTrader.Custom.AddOns.ATMBracketManager.Configs;
using NinjaTrader.Custom.AddOns.ATMBracketManager.Events;
using NinjaTrader.Custom.AddOns.ATMBracketManager.Services;
using NinjaTrader.Data;
using NinjaTrader.Gui;
using NinjaTrader.Gui.Chart;
using NinjaTrader.NinjaScript.Indicators;

namespace NinjaTrader.NinjaScript.Indicators
{
    public partial class ATMBracketManager : Indicator
    {
        public const string GROUP_NAME = "ATM Bracket Manager";

        private NinjaTrader.Custom.AddOns.ATMBracketManager.Events.EventManager _eventManager;
        private RiskCalculationEvents _riskCalculationEvents;
        private TradeExecutionEvents _tradeExecutionEvents;
        private MarketDataEvents _marketDataEvents;
        
        private RiskCalculationService _riskCalculationService;
        private TradeExecutionService _tradeExecutionService;
        private MarketDataService _marketDataService;

        private ChartTab _chartTab;
        private Chart _chartWindow;
        private Grid _chartTraderGrid, _chartTraderButtonsGrid, _mainGrid;
        private bool _panelActive;
        private TabItem _tabItem;

        private Account _selectedAccount;
        private Instrument _currentInstrument;

        #region Properties

        [NinjaScriptProperty]
        [Display(Name = "Version", Description = "ATM Bracket Manager version.", Order = 0, GroupName = GROUP_NAME)]
        [ReadOnly(true)]
        public string Version
        {
            get { return "1.0.0"; }
            set { }
        }

        [NinjaScriptProperty]
        [Display(Name = "Account Name", Description = "The trading account to use.", Order = 1, GroupName = GROUP_NAME)]
        public string AccountName { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Default Contracts", Description = "Default number of contracts to trade.", Order = 2, GroupName = GROUP_NAME)]
        public int DefaultContracts { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Max Risk Amount", Description = "Maximum dollar amount to risk per trade.", Order = 3, GroupName = GROUP_NAME)]
        public double MaxRiskAmount { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Show Risk Warnings", Description = "Show visual warnings when risk exceeds maximum.", Order = 4, GroupName = GROUP_NAME)]
        public bool ShowRiskWarnings { get; set; }

        [NinjaScriptProperty]
        [XmlIgnore]
        [Display(Name = "Warning Color", Description = "Color for risk warnings.", Order = 5, GroupName = GROUP_NAME)]
        public Brush WarningColor { get; set; }

        [Browsable(false)]
        public string WarningColorSerialize
        {
            get { return Serialize.BrushToString(WarningColor); }
            set { WarningColor = Serialize.StringToBrush(value); }
        }

        #endregion

        protected override void OnStateChange()
        {
            if (State == State.SetDefaults)
            {
                Description = @"Real-time risk management and automated ATM bracket application for futures trading";
                Name = "ATM Bracket Manager";
                Calculate = Calculate.OnEachTick;
                IsOverlay = true;
                DisplayInDataBox = false;
                DrawOnPricePanel = false;
                DrawHorizontalGridLines = false;
                DrawVerticalGridLines = false;
                PaintPriceMarkers = false;
                ScaleJustification = NinjaTrader.Gui.Chart.ScaleJustification.Right;
                IsSuspendedWhileInactive = false;

                // Default Properties
                AccountName = "Playback101";
                DefaultContracts = 1;
                MaxRiskAmount = 275.00;
                ShowRiskWarnings = true;
                WarningColor = Brushes.Red;
            }
            else if (State == State.Configure)
            {
                // Find the account
                _selectedAccount = Account.All.FirstOrDefault(a => a.Name == AccountName);

                if (_selectedAccount != null)
                {
                    // Set initial config
                    SetConfig();

                    // Initialize Events
                    _eventManager = new NinjaTrader.Custom.AddOns.ATMBracketManager.Events.EventManager();
                    _eventManager.OnPrintMessage += HandlePrintMessage;

                    _riskCalculationEvents = new RiskCalculationEvents(_eventManager);
                    _tradeExecutionEvents = new TradeExecutionEvents(_eventManager);
                    _marketDataEvents = new MarketDataEvents(_eventManager);

                    // Initialize Services
                    // Initialize Services
					_riskCalculationService = new RiskCalculationService(_eventManager, _riskCalculationEvents, _marketDataEvents);
					_tradeExecutionService = new TradeExecutionService(_eventManager, _tradeExecutionEvents, _riskCalculationEvents, _riskCalculationService);
                    _marketDataService = new MarketDataService(_eventManager, _marketDataEvents);
                }
                else
                {
                    Print($"Account '{AccountName}' not found");
                }
            }
			else if (State == State.DataLoaded)
			{
				if (_selectedAccount != null && ChartControl != null)
				{
					_currentInstrument = Instrument;
					Config.Instance.Instrument = _currentInstrument;
					
					// Add this block to handle keyboard events properly
					ChartControl.Dispatcher.InvokeAsync(() =>
					{
						ChartControl.PreviewKeyDown += ChartControl_PreviewKeyDown;
					});
					
					// Initialize market data service first
					_marketDataService?.Initialize(_currentInstrument);
					
					// Initialize risk calculation service with the instrument and initial price
					if (_riskCalculationService != null)
					{
						double initialPrice = 0;
						if (Bars != null && Bars.Count > 0)
						{
							initialPrice = Close[0];
						}
						_riskCalculationService.Initialize(_currentInstrument, initialPrice);
					}
					
					// Load the control panel UI
					LoadControlPanel();
				}
			}
            else if (State == State.Realtime)
            {
                if (_marketDataService != null)
                {
                    _marketDataService.StartDataFeed();
                }
            }
			else if (State == State.Terminated)
			{
				if (ChartControl != null)
				{
					ChartControl.Dispatcher.InvokeAsync(() =>
					{
						ChartControl.PreviewKeyDown -= ChartControl_PreviewKeyDown;
					});
				}
				
				if (_marketDataService != null)
				{
					_marketDataService.StopDataFeed();
					_marketDataService.Cleanup();
				}
				
				UnloadControlPanel();
			}
        }

        protected override void OnBarUpdate()
        {
            // The indicator doesn't need to process bar updates
            // All functionality is handled through the UI and services
        }

        public override string DisplayName
        {
            get { return "ATM Bracket Manager"; }
        }

        private void SetConfig()
        {
            Config.Instance.Account = _selectedAccount;
            Config.Instance.AccountName = AccountName;
            Config.Instance.DefaultContracts = DefaultContracts;
            Config.Instance.MaxRiskAmount = MaxRiskAmount;
            Config.Instance.ShowRiskWarnings = ShowRiskWarnings;
            Config.Instance.WarningColor = WarningColor;
        }

        private void LoadControlPanel()
        {
            if (ChartControl != null)
            {
                ChartControl.Dispatcher.InvokeAsync(() =>
                {
                    CreateWPFControls();
                });
            }
        }

        private void UnloadControlPanel()
        {
            if (ChartControl != null)
            {
                ChartControl.Dispatcher.InvokeAsync(() =>
                {
                    DisposeWPFControls();
                });
            }
        }

        private void CreateWPFControls()
        {
            _chartWindow = Window.GetWindow(ChartControl.Parent) as Gui.Chart.Chart;
            if (_chartWindow == null) return;

            _chartTraderGrid = (_chartWindow.FindFirst("ChartWindowChartTraderControl") as ChartTrader)?.Content as Grid;
            if (_chartTraderGrid == null) return;

            _chartTraderButtonsGrid = _chartTraderGrid.Children[0] as Grid;
            if (_chartTraderButtonsGrid == null) return;

            _mainGrid = new Grid
            {
                Margin = new Thickness(0, 60, 0, 0),
                Background = new SolidColorBrush(Color.FromRgb(44, 44, 52))
            };

            // Create UI components (defined in separate partial class)
            CreateUIComponents();

            if (TabSelected()) 
                InsertWPFControls();
                
            _chartWindow.MainTabControl.SelectionChanged += TabChangedHandler;
        }

        private void DisposeWPFControls()
        {
            if (_chartWindow != null)
                _chartWindow.MainTabControl.SelectionChanged -= TabChangedHandler;

            RemoveWPFControls();
        }

        private void InsertWPFControls()
        {
            if (_panelActive) return;

            Grid.SetRow(_mainGrid, _chartTraderGrid.RowDefinitions.Count - 1);
            _chartTraderGrid.Children.Add(_mainGrid);
            _panelActive = true;
        }

        private void RemoveWPFControls()
        {
            if (!_panelActive) return;

            if (_chartTraderGrid != null && _mainGrid != null)
            {
                _chartTraderGrid.Children.Remove(_mainGrid);
            }
            _panelActive = false;
        }

        private bool TabSelected()
        {
            foreach (TabItem tab in _chartWindow.MainTabControl.Items)
            {
                if ((tab.Content as ChartTab)?.ChartControl == ChartControl && 
                    tab == _chartWindow.MainTabControl.SelectedItem)
                    return true;
            }
            return false;
        }

        private void TabChangedHandler(object sender, SelectionChangedEventArgs e)
        {
            if (e.AddedItems.Count <= 0) return;

            _tabItem = e.AddedItems[0] as TabItem;
            if (_tabItem == null) return;

            _chartTab = _tabItem.Content as ChartTab;
            if (_chartTab == null) return;

            if (TabSelected())
                InsertWPFControls();
            else
                RemoveWPFControls();
        }

        private void HandlePrintMessage(string message)
        {
            Print($"[ATM Bracket Manager] {message}");
        }

		private void ChartControl_PreviewKeyDown(object sender, KeyEventArgs e)
		{
			// Only handle if a TextBox has focus (meaning user is typing in our inputs)
			var focusedElement = System.Windows.Input.Keyboard.FocusedElement as TextBox;
			if (focusedElement != null)
			{
				// Let the TextBox handle the input, don't interfere
				return;
			}
			
			// For all other cases, let chart handle normally
			// This prevents the search popup when typing in TextBoxes
		}
    }
}

#region NinjaScript generated code
namespace NinjaTrader.NinjaScript.Indicators
{
    public partial class Indicator : NinjaTrader.Gui.NinjaScript.IndicatorRenderBase
    {
        private ATMBracketManager[] cacheATMBracketManager;
        public ATMBracketManager ATMBracketManager()
        {
            return ATMBracketManager(Input);
        }

        public ATMBracketManager ATMBracketManager(ISeries<double> input)
        {
            if (cacheATMBracketManager != null)
                for (int idx = 0; idx < cacheATMBracketManager.Length; idx++)
                    if (cacheATMBracketManager[idx] != null && cacheATMBracketManager[idx].EqualsInput(input))
                        return cacheATMBracketManager[idx];
            return CacheIndicator<ATMBracketManager>(new ATMBracketManager(), input, ref cacheATMBracketManager);
        }
    }
}

namespace NinjaTrader.NinjaScript.MarketAnalyzerColumns
{
    public partial class MarketAnalyzerColumn : MarketAnalyzerColumnBase
    {
        public Indicators.ATMBracketManager ATMBracketManager()
        {
            return indicator.ATMBracketManager(Input);
        }

        public Indicators.ATMBracketManager ATMBracketManager(ISeries<double> input)
        {
            return indicator.ATMBracketManager(input);
        }
    }
}

namespace NinjaTrader.NinjaScript.Strategies
{
    public partial class Strategy : NinjaTrader.Gui.NinjaScript.StrategyRenderBase
    {
        public Indicators.ATMBracketManager ATMBracketManager()
        {
            return indicator.ATMBracketManager(Input);
        }

        public Indicators.ATMBracketManager ATMBracketManager(ISeries<double> input)
        {
            return indicator.ATMBracketManager(input);
        }
    }
}
#endregion