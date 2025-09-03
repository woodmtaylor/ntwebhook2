using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using NinjaTrader.Custom.AddOns.ATMBracketManager.Configs;
using NinjaTrader.Custom.AddOns.ATMBracketManager.Events;
using NinjaTrader.Custom.AddOns.ATMBracketManager.Models;
using NinjaTrader.Gui.Tools;

namespace NinjaTrader.Custom.AddOns.ATMBracketManager.UserInterfaces.Components
{
    public class TradeButtonsGrid : Grid
    {
        private readonly TradeExecutionEvents _tradeExecutionEvents;
        private readonly RiskCalculationEvents _riskCalculationEvents;
        
        private Button _buyButton;
        private Button _sellButton;
        private Button _cancelButton;
        private TextBlock _validationText;
        private bool _isValidSetup;
		private TradeDirection _currentTradeDirection = TradeDirection.None;

        public TradeButtonsGrid(TradeExecutionEvents tradeExecutionEvents, RiskCalculationEvents riskCalculationEvents)
        {
            _tradeExecutionEvents = tradeExecutionEvents;
            _riskCalculationEvents = riskCalculationEvents;
            InitializeComponent();
            SubscribeToEvents();
        }

        private void InitializeComponent()
        {
            Margin = new Thickness(5);
            
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            
            ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Buy Button
            _buyButton = CreateTradeButton("BUY", UIColors.BUTTON_BUY_BG, UIColors.BUTTON_BUY_HOVER, 0, 0);
            _buyButton.Click += (s, e) => _tradeExecutionEvents?.RequestTradeExecution(TradeDirection.Long);

            // Sell Button
            _sellButton = CreateTradeButton("SELL", UIColors.BUTTON_SELL_BG, UIColors.BUTTON_SELL_HOVER, 0, 1);
            _sellButton.Click += (s, e) => _tradeExecutionEvents?.RequestTradeExecution(TradeDirection.Short);

            // Cancel All Button
            _cancelButton = CreateTradeButton("CANCEL", UIColors.STATUS_WARNING, UIColors.STATUS_ERROR, 0, 2);
            _cancelButton.Click += (s, e) => _tradeExecutionEvents?.CancelAllOrders();

            // Validation message
            _validationText = new TextBlock
            {
                Text = "Enter stop loss and take profit prices",
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(UIColors.TEXT_SECONDARY)),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(5)
            };
            Grid.SetRow(_validationText, 1);
            Grid.SetColumnSpan(_validationText, 3);
            Children.Add(_validationText);

            // Initially disable trade buttons
            UpdateButtonStates(false);
        }

        private Button CreateTradeButton(string text, string bgColor, string hoverColor, int row, int column)
        {
            var button = new Button
            {
                Content = text,
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Colors.White),
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(bgColor)),
                BorderThickness = new Thickness(0),
                Margin = new Thickness(5),
                Height = 50,
                Cursor = System.Windows.Input.Cursors.Hand
            };

            // Create custom style for hover effect
            var style = new Style(typeof(Button));
            var template = new ControlTemplate(typeof(Button));
            
            var border = new FrameworkElementFactory(typeof(Border));
            border.SetValue(Border.BackgroundProperty, new System.Windows.Data.Binding("Background") 
            { 
                RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) 
            });
            border.SetValue(Border.BorderBrushProperty, new System.Windows.Data.Binding("BorderBrush") 
            { 
                RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) 
            });
            border.SetValue(Border.BorderThicknessProperty, new System.Windows.Data.Binding("BorderThickness") 
            { 
                RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) 
            });
            
            var contentPresenter = new FrameworkElementFactory(typeof(ContentPresenter));
            contentPresenter.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            contentPresenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            
            border.AppendChild(contentPresenter);
            template.VisualTree = border;
            style.Setters.Add(new Setter(Control.TemplateProperty, template));
            
            // Add hover trigger
            var hoverTrigger = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            hoverTrigger.Setters.Add(new Setter(Control.BackgroundProperty, 
                new SolidColorBrush((Color)ColorConverter.ConvertFromString(hoverColor))));
            style.Triggers.Add(hoverTrigger);
            
            // Add disabled trigger
            var disabledTrigger = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
            disabledTrigger.Setters.Add(new Setter(Control.BackgroundProperty, 
                new SolidColorBrush((Color)ColorConverter.ConvertFromString(UIColors.BUTTON_DISABLED_BG))));
            disabledTrigger.Setters.Add(new Setter(UIElement.OpacityProperty, 0.5));
            style.Triggers.Add(disabledTrigger);
            
            button.Style = style;
            
            Grid.SetRow(button, row);
            Grid.SetColumn(button, column);
            Children.Add(button);
            
            return button;
        }

        private void SubscribeToEvents()
        {
            if (_riskCalculationEvents != null)
            {
                _riskCalculationEvents.OnValidationStatusChanged += UpdateButtonStates;
                _riskCalculationEvents.OnValidationMessageChanged += UpdateValidationMessage;
				_riskCalculationEvents.OnTradeDirectionChanged += UpdateTradeDirection; // Add this line
            }
            
            if (_tradeExecutionEvents != null)
            {
                _tradeExecutionEvents.OnTradeExecutionCompleted += OnTradeCompleted;
                _tradeExecutionEvents.OnTradeExecutionFailed += OnTradeFailed;
            }
        }

		private void UpdateButtonStates(bool isValid)
		{
			Dispatcher.InvokeAsync(() =>
			{
				_isValidSetup = isValid;
				UpdateTradeButtonAvailability(); // Change this line
			});
		}

        private void UpdateValidationMessage(string message)
        {
            Dispatcher.InvokeAsync(() =>
            {
                _validationText.Text = message;
                
                // Update text color based on validation status
                if (_isValidSetup)
                {
                    _validationText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(UIColors.STATUS_SUCCESS));
                }
                else if (message.Contains("exceeds"))
                {
                    _validationText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(UIColors.RISK_DANGER));
                }
                else
                {
                    _validationText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(UIColors.TEXT_SECONDARY));
                }
            });
        }

		private void UpdateTradeDirection(TradeDirection direction)
		{
			Dispatcher.InvokeAsync(() =>
			{
				_currentTradeDirection = direction;
				UpdateTradeButtonAvailability();
			});
		}

		private void UpdateTradeButtonAvailability()
		{
			bool longValid = _currentTradeDirection == TradeDirection.Long && _isValidSetup;
			bool shortValid = _currentTradeDirection == TradeDirection.Short && _isValidSetup;
			
			_buyButton.IsEnabled = longValid;
			_sellButton.IsEnabled = shortValid;
		}

        private void OnTradeCompleted(string message)
        {
            Dispatcher.InvokeAsync(() =>
            {
                _validationText.Text = message;
                _validationText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(UIColors.STATUS_SUCCESS));
            });
        }

        private void OnTradeFailed(string error)
        {
            Dispatcher.InvokeAsync(() =>
            {
                _validationText.Text = $"Trade failed: {error}";
                _validationText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(UIColors.STATUS_ERROR));
            });
        }
    }
}
