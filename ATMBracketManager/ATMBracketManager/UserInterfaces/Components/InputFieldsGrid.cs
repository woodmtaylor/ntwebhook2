using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input; // Add this line
using System.Windows.Media;
using NinjaTrader.Custom.AddOns.ATMBracketManager.Configs;
using NinjaTrader.Custom.AddOns.ATMBracketManager.Events;
using NinjaTrader.Custom.AddOns.ATMBracketManager.Models;
using NinjaTrader.Gui.Tools;

namespace NinjaTrader.Custom.AddOns.ATMBracketManager.UserInterfaces.Components
{
    public class InputFieldsGrid : Grid
    {
        private readonly RiskCalculationEvents _riskCalculationEvents;
		private TextBox _quantityInput;
		private TextBox _stopLossInput;
		private TextBox _takeProfitInput;
        private TradeParameters _parameters;

        public InputFieldsGrid(RiskCalculationEvents riskCalculationEvents)
        {
            _riskCalculationEvents = riskCalculationEvents;
            _parameters = new TradeParameters();
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            Margin = new Thickness(5);
            
            RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            
            ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(120) });
            ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Quantity input
            CreateLabel("Contracts:", 0, 0);
            _quantityInput = CreateNumericInput(1, 100, 1, 0, 1);

            // Stop Loss input
            CreateLabel("Stop Loss Price:", 1, 0);
            _stopLossInput = CreateNumericInput(0, double.MaxValue, 0, 1, 1);

            // Take Profit input
            CreateLabel("Take Profit Price:", 2, 0);
            _takeProfitInput = CreateNumericInput(0, double.MaxValue, 0, 2, 1);
        }

		private void CreateLabel(string text, int row, int column)
		{
			string color = UIColors.TEXT_PRIMARY;
			
			// Set specific colors for stop loss and take profit
			if (text.Contains("Stop Loss"))
				color = UIColors.STATUS_ERROR;
			else if (text.Contains("Take Profit"))
				color = UIColors.PROFIT_COLOR;
			
			var label = new TextBlock
			{
				Text = text,
				Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color)),
				VerticalAlignment = VerticalAlignment.Center,
				Margin = new Thickness(5)
			};
			Grid.SetRow(label, row);
			Grid.SetColumn(label, column);
			Children.Add(label);
		}

		private TextBox CreateNumericInput(double min, double max, double defaultValue, int row, int column)
		{
			var input = new TextBox
			{
				Text = defaultValue.ToString(CultureInfo.InvariantCulture),
				Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(UIColors.INPUT_BG)),
				Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(UIColors.TEXT_PRIMARY)),
				BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(UIColors.INPUT_BORDER)),
				BorderThickness = new Thickness(1),
				Margin = new Thickness(5),
				Padding = new Thickness(5),
				VerticalContentAlignment = VerticalAlignment.Center
			};
			
			// Add event handlers
			input.PreviewKeyDown += TextBox_PreviewKeyDown;
			input.TextChanged += OnInputTextChanged;
			input.KeyUp += TextBox_KeyUp;
			input.GotFocus += TextBox_GotFocus; // Add this line
            input.LostFocus += TextBox_LostFocus;
			
			Grid.SetRow(input, row);
			Grid.SetColumn(input, column);
			Children.Add(input);
			return input;
		}

		private void OnInputTextChanged(object sender, TextChangedEventArgs e)
		{
			var textBox = sender as TextBox;
			if (textBox == null) return;

			try
			{
				bool updated = false;
				
				if (textBox == _quantityInput)
				{
					if (int.TryParse(textBox.Text, out int quantity) && quantity > 0)
					{
						_parameters.Quantity = quantity;
						updated = true;
					}
				}
				else if (textBox == _stopLossInput)
				{
					if (double.TryParse(textBox.Text, out double stopLoss))
					{
						_parameters.StopLossPrice = stopLoss;
						updated = true;
					}
				}
				else if (textBox == _takeProfitInput)
				{
					if (double.TryParse(textBox.Text, out double takeProfit))
					{
						_parameters.TakeProfitPrice = takeProfit;
						updated = true;
					}
				}

				if (updated)
				{
					// Add debugging to see if this is firing
					System.Diagnostics.Debug.WriteLine($"Updated: Q={_parameters.Quantity}, Stop={_parameters.StopLossPrice}, Target={_parameters.TakeProfitPrice}");
					UpdateParameters();
				}
			}
			catch (Exception ex)
			{
				System.Diagnostics.Debug.WriteLine($"Error in OnInputTextChanged: {ex.Message}");
			}
		}

		private void UpdateParameters()
		{
			System.Diagnostics.Debug.WriteLine($"UpdateParameters called with: Q={_parameters.Quantity}, Stop={_parameters.StopLossPrice}, Target={_parameters.TakeProfitPrice}");
			
			if (_riskCalculationEvents != null)
			{
				_riskCalculationEvents.UpdateTradeParameters(_parameters);
				System.Diagnostics.Debug.WriteLine("UpdateTradeParameters event fired");
			}
			else
			{
				System.Diagnostics.Debug.WriteLine("_riskCalculationEvents is null!");
			}
		}
		
		private void TextBox_PreviewKeyDown(object sender, KeyEventArgs e)
		{
			var textBox = sender as TextBox;
			if (textBox == null) return;
			
			// Set focus aggressively
			textBox.Focus();
			System.Windows.Input.Keyboard.Focus(textBox);
			
			// Handle specific keys manually to prevent chart interference
			if (e.Key == Key.Back)
			{
				if (textBox.SelectionLength > 0)
				{
					// Store selection info before clearing
					int selectionStart = textBox.SelectionStart;
					int selectionLength = textBox.SelectionLength;
					
					// Clear selection by replacing with empty string
					textBox.Text = textBox.Text.Remove(selectionStart, selectionLength);
					textBox.CaretIndex = selectionStart;
					
					// Force selection to clear
					textBox.SelectionStart = selectionStart;
					textBox.SelectionLength = 0;
				}
				else if (textBox.CaretIndex > 0)
				{
					int currentCaretPos = textBox.CaretIndex;
					textBox.Text = textBox.Text.Remove(currentCaretPos - 1, 1);
					textBox.CaretIndex = currentCaretPos - 1;
				}
				e.Handled = true;
				return;
			}
			
			if (e.Key == Key.Delete)
			{
				if (textBox.SelectionLength > 0)
				{
					// Store selection info before clearing
					int selectionStart = textBox.SelectionStart;
					int selectionLength = textBox.SelectionLength;
					
					// Clear selection by replacing with empty string
					textBox.Text = textBox.Text.Remove(selectionStart, selectionLength);
					textBox.CaretIndex = selectionStart;
					
					// Force selection to clear
					textBox.SelectionStart = selectionStart;
					textBox.SelectionLength = 0;
				}
				else if (textBox.CaretIndex < textBox.Text.Length)
				{
					textBox.Text = textBox.Text.Remove(textBox.CaretIndex, 1);
				}
				e.Handled = true;
				return;
			}
			
			// Allow Ctrl+V (paste)
			if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.V)
			{
				e.Handled = false;
				return;
			}
			
			// Allow Ctrl+C, Ctrl+X, Ctrl+A
			if (Keyboard.Modifiers == ModifierKeys.Control && 
				(e.Key == Key.C || e.Key == Key.X || e.Key == Key.A))
			{
				e.Handled = false;
				return;
			}
			
			// Allow navigation keys
			if (e.Key == Key.Left || e.Key == Key.Right || e.Key == Key.Home || e.Key == Key.End)
			{
				e.Handled = false;
				return;
			}
			
			// Handle numeric input manually
			string keyText = GetKeyText(e.Key);
			if (!string.IsNullOrEmpty(keyText))
			{
				int caretPos = textBox.CaretIndex;
				if (textBox.SelectionLength > 0)
				{
					// Store selection info
					int selectionStart = textBox.SelectionStart;
					int selectionLength = textBox.SelectionLength;
					
					// Replace selected text
					textBox.Text = textBox.Text.Remove(selectionStart, selectionLength).Insert(selectionStart, keyText);
					textBox.CaretIndex = selectionStart + keyText.Length;
					
					// Ensure selection is cleared
					textBox.SelectionStart = selectionStart + keyText.Length;
					textBox.SelectionLength = 0;
				}
				else
				{
					textBox.Text = textBox.Text.Insert(caretPos, keyText);
					textBox.CaretIndex = caretPos + keyText.Length;
				}
				e.Handled = true;
				return;
			}
			
			// Block everything else
			e.Handled = true;
		}

		private string GetKeyText(Key key)
		{
			switch (key)
			{
				case Key.D0:
				case Key.NumPad0: return "0";
				case Key.D1:
				case Key.NumPad1: return "1";
				case Key.D2:
				case Key.NumPad2: return "2";
				case Key.D3:
				case Key.NumPad3: return "3";
				case Key.D4:
				case Key.NumPad4: return "4";
				case Key.D5:
				case Key.NumPad5: return "5";
				case Key.D6:
				case Key.NumPad6: return "6";
				case Key.D7:
				case Key.NumPad7: return "7";
				case Key.D8:
				case Key.NumPad8: return "8";
				case Key.D9:
				case Key.NumPad9: return "9";
				case Key.OemPeriod:
				case Key.Decimal: return ".";
				default: return null;
			}
		}

		private void TextBox_GotFocus(object sender, RoutedEventArgs e)
		{
			var textBox = sender as TextBox;
			if (textBox != null)
			{
				textBox.Focus();
				System.Windows.Input.Keyboard.Focus(textBox); // Use full namespace
			}
		}

        private void TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            // Force an update when focus is lost
            var textBox = sender as TextBox;
            if (textBox != null)
            {
                // Trigger the text changed event manually to ensure update
                OnInputTextChanged(textBox, null);
            }
        }
        
        private void TextBox_KeyUp(object sender, KeyEventArgs e)
        {
            // Force immediate update on key release
            var textBox = sender as TextBox;
            if (textBox != null)
            {
                OnInputTextChanged(textBox, null);
            }
        }

		public void SetInitialValues(int defaultQuantity)
		{
			_quantityInput.Text = defaultQuantity.ToString();
			
			// Also trigger initial parameter update
			_parameters.Quantity = defaultQuantity;
			UpdateParameters();
		}
    }
}
