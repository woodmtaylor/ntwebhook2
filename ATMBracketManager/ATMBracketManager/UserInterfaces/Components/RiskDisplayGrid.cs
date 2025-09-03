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
    public class RiskDisplayGrid : Grid
    {
        private readonly RiskCalculationEvents _riskCalculationEvents;
        private readonly MarketDataEvents _marketDataEvents;
        
        private TextBlock _dollarRiskText;
        private TextBlock _potentialProfitText;
        private TextBlock _riskRewardText;
        private TextBlock _riskStatusText;
        private Border _riskStatusBorder;

        public RiskDisplayGrid(RiskCalculationEvents riskCalculationEvents, MarketDataEvents marketDataEvents)
        {
            _riskCalculationEvents = riskCalculationEvents;
            _marketDataEvents = marketDataEvents;
            InitializeComponent();
            SubscribeToEvents();
        }

        private void InitializeComponent()
        {
            Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(UIColors.INPUT_BG));
            Margin = new Thickness(5);
            
            RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // Risk Status Border
            _riskStatusBorder = new Border
            {
                Background = new SolidColorBrush(Colors.Transparent),
                BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(UIColors.INPUT_BORDER)),
                BorderThickness = new Thickness(2),
                CornerRadius = new CornerRadius(5),
                Margin = new Thickness(5),
                Padding = new Thickness(10)
            };
            Grid.SetRow(_riskStatusBorder, 0);
            Grid.SetRowSpan(_riskStatusBorder, 5);
            Children.Add(_riskStatusBorder);

            var contentGrid = new Grid();
            contentGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            contentGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            contentGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            contentGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            contentGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            _riskStatusBorder.Child = contentGrid;

            // Title
            var titleText = new TextBlock
            {
                Text = "RISK ANALYSIS",
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(UIColors.TEXT_PRIMARY)),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 10)
            };
            Grid.SetRow(titleText, 0);
            contentGrid.Children.Add(titleText);

            // Dollar Risk
            _dollarRiskText = CreateDisplayText("Dollar Risk: $0.00", 1);
            contentGrid.Children.Add(_dollarRiskText);

            // Potential Profit
            _potentialProfitText = CreateDisplayText("Potential Profit: $0.00", 2);
            contentGrid.Children.Add(_potentialProfitText);

            // Risk/Reward Ratio
            _riskRewardText = CreateDisplayText("Risk/Reward: 0.0", 3);
            contentGrid.Children.Add(_riskRewardText);

            // Risk Status
            _riskStatusText = CreateDisplayText("Status: Not Calculated", 4);
            contentGrid.Children.Add(_riskStatusText);
        }

        private TextBlock CreateDisplayText(string text, int row)
        {
            var textBlock = new TextBlock
            {
                Text = text,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(UIColors.TEXT_PRIMARY)),
                Margin = new Thickness(5)
            };
            Grid.SetRow(textBlock, row);
            return textBlock;
        }

        private void SubscribeToEvents()
        {
            if (_riskCalculationEvents != null)
            {
                _riskCalculationEvents.OnRiskMetricsUpdated += UpdateRiskDisplay;
            }
        }

        private void UpdateRiskDisplay(RiskMetrics metrics)
        {
            Dispatcher.InvokeAsync(() =>
            {
                _dollarRiskText.Text = $"Dollar Risk: ${metrics.DollarRisk:F2}";
                _dollarRiskText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(UIColors.STATUS_ERROR));
                
                _potentialProfitText.Text = $"Potential Profit: ${metrics.PotentialProfit:F2}";
                _potentialProfitText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(UIColors.PROFIT_COLOR));
                
                _riskRewardText.Text = $"Risk/Reward: {metrics.RiskRewardRatio:F2}";
                _riskRewardText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(UIColors.TEXT_PRIMARY));
                
                _riskStatusText.Text = $"Status: {metrics.RiskStatus}";

                // Only change colors if risk exceeds maximum, otherwise keep them consistent
                if (metrics.ExceedsMaxRisk)
                {
                    _riskStatusBorder.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(UIColors.RISK_DANGER));
                    _riskStatusText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(UIColors.RISK_DANGER));
                }
                else
                {
                    // Always show green/success colors when acceptable
                    _riskStatusBorder.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(UIColors.STATUS_SUCCESS));
                    _riskStatusText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(UIColors.STATUS_SUCCESS));
                }
            });
        }
    }
}