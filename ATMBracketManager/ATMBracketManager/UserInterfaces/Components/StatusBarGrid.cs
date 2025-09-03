using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using NinjaTrader.Custom.AddOns.ATMBracketManager.Configs;
using NinjaTrader.Custom.AddOns.ATMBracketManager.Events;
using NinjaTrader.Custom.AddOns.ATMBracketManager.Models;
using NinjaTrader.Gui.Tools;

namespace NinjaTrader.Custom.AddOns.ATMBracketManager.UserInterfaces.Components
{
    public class StatusBarGrid : Grid
    {
        private readonly MarketDataEvents _marketDataEvents;
        private TextBlock _statusText;
        private TextBlock _priceText;
        private Ellipse _connectionIndicator;

        public StatusBarGrid(MarketDataEvents marketDataEvents)
        {
            _marketDataEvents = marketDataEvents;
            InitializeComponent();
            SubscribeToEvents();
        }

        private void InitializeComponent()
        {
            Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(UIColors.INPUT_BG));
            
            ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(20) });
            ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            // Connection indicator
            _connectionIndicator = new Ellipse
            {
                Width = 10,
                Height = 10,
                Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString(UIColors.STATUS_ERROR)),
                Margin = new Thickness(5)
            };
            Grid.SetColumn(_connectionIndicator, 0);
            Children.Add(_connectionIndicator);

            // Status text
            _statusText = new TextBlock
            {
                Text = "ATM Bracket Manager - Ready",
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(UIColors.TEXT_PRIMARY)),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(5, 0, 0, 0)
            };
            Grid.SetColumn(_statusText, 1);
            Children.Add(_statusText);

            // Current price display
            _priceText = new TextBlock
            {
                Text = "Price: --",
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(UIColors.TEXT_SECONDARY)),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 10, 0)
            };
            Grid.SetColumn(_priceText, 2);
            Children.Add(_priceText);
        }

        private void SubscribeToEvents()
        {
            if (_marketDataEvents != null)
            {
                _marketDataEvents.OnPriceUpdated += UpdatePrice;
                _marketDataEvents.OnMarketDataSubscribed += OnConnected;
                _marketDataEvents.OnMarketDataUnsubscribed += OnDisconnected;
            }
        }

        private void UpdatePrice(double price)
        {
            Dispatcher.InvokeAsync(() =>
            {
                _priceText.Text = $"Price: {price:F2}";
            });
        }

        private void OnConnected()
        {
            Dispatcher.InvokeAsync(() =>
            {
                _connectionIndicator.Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString(UIColors.STATUS_SUCCESS));
                _statusText.Text = "ATM Bracket Manager - Connected";
            });
        }

        private void OnDisconnected()
        {
            Dispatcher.InvokeAsync(() =>
            {
                _connectionIndicator.Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString(UIColors.STATUS_ERROR));
                _statusText.Text = "ATM Bracket Manager - Disconnected";
            });
        }
    }
}
