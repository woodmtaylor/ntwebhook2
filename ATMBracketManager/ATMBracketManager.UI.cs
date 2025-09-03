using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using NinjaTrader.Custom.AddOns.ATMBracketManager.Models;
using NinjaTrader.Custom.AddOns.ATMBracketManager.UserInterfaces.Components;
using NinjaTrader.Gui.Tools;
using NinjaTrader.Custom.AddOns.ATMBracketManager.Configs;

namespace NinjaTrader.NinjaScript.Indicators
{
    public partial class ATMBracketManager : Indicator
    {
        private InputFieldsGrid _inputFieldsGrid;
        private RiskDisplayGrid _riskDisplayGrid;
        private TradeButtonsGrid _tradeButtonsGrid;
        private StatusBarGrid _statusBarGrid;

        private void CreateUIComponents()
        {
            // Clear any existing row definitions
            _mainGrid.RowDefinitions.Clear();
            
            // Define the layout structure
            _mainGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(30) });  // Status bar
            _mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });    // Input fields
            _mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });    // Risk display
            _mainGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(80) }); // Trade buttons
            
            // Create status bar
            _statusBarGrid = new StatusBarGrid(_marketDataEvents);
            Grid.SetRow(_statusBarGrid, 0);
            _mainGrid.Children.Add(_statusBarGrid);
            
            // Create input fields section
            _inputFieldsGrid = new InputFieldsGrid(_riskCalculationEvents);
            Grid.SetRow(_inputFieldsGrid, 1);
            _mainGrid.Children.Add(_inputFieldsGrid);
            
            // Create risk display section
            _riskDisplayGrid = new RiskDisplayGrid(_riskCalculationEvents, _marketDataEvents);
            Grid.SetRow(_riskDisplayGrid, 2);
            _mainGrid.Children.Add(_riskDisplayGrid);
            
            // Create trade buttons section
            _tradeButtonsGrid = new TradeButtonsGrid(_tradeExecutionEvents, _riskCalculationEvents);
            Grid.SetRow(_tradeButtonsGrid, 3);
            _mainGrid.Children.Add(_tradeButtonsGrid);
            
            // Set initial values from config
            _inputFieldsGrid.SetInitialValues(Config.Instance.DefaultContracts);
        }
    }
}