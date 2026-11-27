using System;
using System.Collections.Generic;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using WinRT;
using Windows.System;
using Windows.UI;

namespace Melora.Ui.Mini;

[WinRTRuntimeClassName("Microsoft.UI.Xaml.IUIElementOverrides")]
public sealed class ChoiceTiles : Grid
{
	[WinRTRuntimeClassName("Microsoft.UI.Xaml.IUIElementOverrides")]
	private sealed class Tile : ContentControl
	{
		[WinRTRuntimeClassName("Microsoft.UI.Xaml.Automation.Peers.IAutomationPeerOverrides")]
		private sealed class Peer(Tile tile) : FrameworkElementAutomationPeer(tile), ISelectionItemProvider
		{
			private readonly Tile _003Ctile_003EP;

	public bool IsSelected => tile.Lit;

			public IRawElementProviderSimple SelectionContainer => null;

			protected override AutomationControlType GetAutomationControlTypeCore()
			{
				return AutomationControlType.RadioButton;
			}

			protected override string GetClassNameCore()
			{
				return "RadioButton";
			}

			protected override object GetPatternCore(PatternInterface pattern)
			{
				if (pattern != PatternInterface.SelectionItem)
				{
					return base.GetPatternCore(pattern);
				}
				return this;
			}

			public void AddToSelection()
			{
				tile.owner.Pick(tile.Index, focus: false);
			}

			public void RemoveFromSelection()
			{
			}

			public void Select()
			{
				tile.owner.Pick(tile.Index, focus: false);
			}
		}

		private readonly ChoiceTiles owner;

		public readonly int Index;

		private readonly SolidColorBrush fill = new SolidColorBrush(Colors.Transparent);

		private readonly SolidColorBrush edge = new SolidColorBrush(Colors.Transparent);

		private readonly SolidColorBrush ink = new SolidColorBrush(Colors.Transparent);

		private readonly Border face;

		private readonly TextBlock word;

		public bool Lit { get; private set; }

		public Tile(ChoiceTiles owner, int index, string label, string? hint, int count)
		{
			Tile tile = this;
			this.owner = owner;
			Index = index;
			base.Height = 44.0;
			base.HorizontalAlignment = HorizontalAlignment.Stretch;
			base.HorizontalContentAlignment = HorizontalAlignment.Stretch;
			base.VerticalContentAlignment = VerticalAlignment.Stretch;
			base.CornerRadius = new CornerRadius(12.0);
			base.UseSystemFocusVisuals = true;
			base.AllowFocusOnInteraction = false;
			base.IsTabStop = false;
			word = Kit.Text(label, 13.0, Kit.Medium, ink);
			word.HorizontalAlignment = HorizontalAlignment.Center;
			word.VerticalAlignment = VerticalAlignment.Center;
			word.Margin = new Thickness(6.0, 0.0, 6.0, 0.0);
			TextBlock textBlock = Kit.Text(label, 13.0, Kit.Semibold, ink);
			textBlock.Opacity = 0.0;
			textBlock.HorizontalAlignment = HorizontalAlignment.Center;
			textBlock.VerticalAlignment = VerticalAlignment.Center;
			textBlock.Margin = word.Margin;
			face = new Border
			{
				CornerRadius = new CornerRadius(12.0),
				Background = fill,
				BorderBrush = edge,
				Child = new Grid
				{
					Children = 
					{
						(UIElement)textBlock,
						(UIElement)word
					}
				}
			};
			base.Content = face;
			AutomationProperties.SetName(this, label);
			AutomationProperties.SetPositionInSet(this, index + 1);
			AutomationProperties.SetSizeOfSet(this, count);
			if (!string.IsNullOrEmpty(hint))
			{
				ToolTipService.SetToolTip(this, hint);
				AutomationProperties.SetHelpText(this, hint);
			}
			Kit.Tap(face, delegate
			{
				owner.Pick(tile.Index, focus: false);
			});
			base.KeyDown += Keys;
		}

		private void Keys(object sender, KeyRoutedEventArgs e)
		{
			int num;
			switch (e.Key)
			{
			case VirtualKey.Left:
			case VirtualKey.Up:
				num = Index - 1;
				break;
			case VirtualKey.Right:
			case VirtualKey.Down:
				num = Index + 1;
				break;
			case VirtualKey.Enter:
			case VirtualKey.Space:
				num = Index;
				break;
			default:
				num = int.MinValue;
				break;
			}
			int num2 = num;
			if (num2 != int.MinValue)
			{
				e.Handled = true;
				owner.Pick(Math.Clamp(num2, 0, owner.tiles.Count - 1), focus: true);
			}
		}

		public void Show(bool lit, double seconds)
		{
			Lit = lit;
			base.IsTabStop = lit;
			Look look = owner.look;
			bool dark = look.Dark;
			Color to = ((!lit) ? (dark ? Look.White(0.04) : Look.Black(0.03)) : (dark ? Look.White(0.16) : Look.White(0.95)));
			Color to2 = ((!lit) ? (dark ? Look.White(0.1) : Look.Black(0.08)) : (dark ? Look.White(0.42) : Look.Black(0.28)));
			Color to3 = look.Primary(lit ? 1.0 : 0.55);
			Kit.EaseColor(fill, to, seconds);
			Kit.EaseColor(edge, to2, seconds);
			Kit.EaseColor(ink, to3, seconds);
			face.BorderThickness = new Thickness(lit ? 1.0 : 0.5);
			word.FontWeight = (lit ? Kit.Semibold : Kit.Medium);
			if (FrameworkElementAutomationPeer.FromElement(this) is Peer peer)
			{
				peer.RaisePropertyChangedEvent(SelectionItemPatternIdentifiers.IsSelectedProperty, !lit, lit);
			}
		}

		protected override AutomationPeer OnCreateAutomationPeer()
		{
			return new Peer(this);
		}
	}

	private readonly Look look;

	private readonly List<Tile> tiles = new List<Tile>();

	private const double Gap = 10.0;

	private const double TileHeight = 44.0;

	private const double Corner = 12.0;

	private const double Ease = 0.18;

	public int Picked { get; private set; }

	public event Action<int>? Changed;

	public ChoiceTiles(Look look, int picked, params (string Label, string? Hint)[] choices)
	{
		this.look = look;
		base.ColumnSpacing = 10.0;
		for (int i = 0; i < choices.Length; i++)
		{
			base.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = new GridLength(1.0, GridUnitType.Star)
			});
			Tile tile = new Tile(this, i, choices[i].Label, choices[i].Hint, choices.Length);
			Grid.SetColumn(tile, i);
			base.Children.Add(tile);
			tiles.Add(tile);
		}
		Picked = -1;
		Set(picked, animate: false);
	}

	public void Set(int picked, bool animate = true)
	{
		if (picked == Picked)
		{
			return;
		}
		Picked = picked;
		foreach (Tile tile in tiles)
		{
			tile.Show(tile.Index == picked, animate ? 0.18 : 0.0);
		}
	}

	private void Pick(int index, bool focus)
	{
		if (index >= 0 && index < tiles.Count)
		{
			if (index != Picked)
			{
				Set(index);
				this.Changed?.Invoke(index);
			}
			if (focus)
			{
				tiles[index].Focus(FocusState.Keyboard);
			}
		}
	}
}
