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
using Microsoft.UI.Xaml.Shapes;
using Melora.Desktop;
using Melora.Localization;
using Melora.Lock;
using WinRT;
using Windows.Foundation;
using Windows.System;
using Windows.UI;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace Melora.Ui.Mini;

[WinRTRuntimeClassName("Microsoft.UI.Xaml.IUIElementOverrides")]
public sealed class ClockFaceTiles : Grid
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

		private readonly ClockFaceTiles owner;

		public readonly int Index;

		private readonly SolidColorBrush fill = new SolidColorBrush(Colors.Transparent);

		private readonly SolidColorBrush edge = new SolidColorBrush(Colors.Transparent);

		private readonly SolidColorBrush ink = new SolidColorBrush(Colors.Transparent);

		private readonly SolidColorBrush nameInk = new SolidColorBrush(Colors.Transparent);

		private readonly Border face;

		private readonly TextBlock name;

		public bool Lit { get; private set; }

		public Tile(ClockFaceTiles owner, int index, LockClockFont font, string time, string day, int count)
		{
			Tile tile = this;
			this.owner = owner;
			Index = index;
			base.Height = 64.0;
			base.HorizontalAlignment = HorizontalAlignment.Stretch;
			base.HorizontalContentAlignment = HorizontalAlignment.Stretch;
			base.VerticalContentAlignment = VerticalAlignment.Stretch;
			base.CornerRadius = new CornerRadius(12.0);
			base.UseSystemFocusVisuals = true;
			base.AllowFocusOnInteraction = false;
			base.IsTabStop = false;
			FrameworkElement item;
			if (LockClockFonts.Weekday(font))
			{
				item = DayWord(day, 15.0, ink);
			}
			else
			{
				LockTypeface lockTypeface = LockClockFonts.Face(font);
				item = new TextBlock
				{
					Text = time,
					FontFamily = Family(lockTypeface.Design),
					FontWeight = Kit.W(lockTypeface.Weight),
					FontSize = 24.0 * lockTypeface.SizeFactor,
					Foreground = ink,
					TextLineBounds = TextLineBounds.Tight,
					HorizontalAlignment = HorizontalAlignment.Center,
					VerticalAlignment = VerticalAlignment.Center
				};
			}
			string text = Strings.Get("Lock.Font." + LockClockFonts.Title(font));
			name = Kit.Text(text, 10.5, Kit.Medium, nameInk);
			name.HorizontalAlignment = HorizontalAlignment.Center;
			Grid grid = new Grid
			{
				RowSpacing = 4.0,
				VerticalAlignment = VerticalAlignment.Center
			};
			grid.RowDefinitions.Add(new RowDefinition
			{
				Height = new GridLength(30.0)
			});
			grid.RowDefinitions.Add(new RowDefinition
			{
				Height = GridLength.Auto
			});
			grid.Children.Add(item);
			Grid.SetRow(name, 1);
			grid.Children.Add(name);
			face = new Border
			{
				CornerRadius = new CornerRadius(12.0),
				Background = fill,
				BorderBrush = edge,
				Child = grid
			};
			base.Content = face;
			AutomationProperties.SetName(this, text);
			AutomationProperties.SetPositionInSet(this, index + 1);
			AutomationProperties.SetSizeOfSet(this, count);
			Kit.Tap(face, delegate
			{
				owner.Pick(tile.Index, focus: false);
			});
			base.KeyDown += Keys;
		}

		private void Keys(object sender, KeyRoutedEventArgs e)
		{
			VirtualKey key = e.Key;
			if ((key == VirtualKey.Enter || key == VirtualKey.Space) ? true : false)
			{
				e.Handled = true;
				owner.Pick(Index, focus: true);
				return;
			}
			key = e.Key;
			if ((uint)(key - 37) <= 3u)
			{
				e.Handled = true;
				owner.Pick(owner.Step(Index, e.Key), focus: true);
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
			Kit.EaseColor(fill, to, seconds);
			Kit.EaseColor(edge, to2, seconds);
			Kit.EaseColor(ink, look.Primary(lit ? 1.0 : 0.7), seconds);
			Kit.EaseColor(nameInk, look.Primary(lit ? 0.95 : 0.6), seconds);
			face.BorderThickness = new Thickness(lit ? 1.0 : 0.5);
			name.FontWeight = (lit ? Kit.Semibold : Kit.Medium);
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

	private const double Gap = 8.0;

	private const double TileHeight = 64.0;

	private const double Corner = 12.0;

	private const double Ease = 0.18;

	private const double TimeSize = 24.0;

	private const double DayCap = 15.0;

	public int Picked { get; private set; } = -1;

	public event Action<int>? Changed;

	public ClockFaceTiles(Look look, int picked, string time, string day)
	{
		this.look = look;
		base.RowSpacing = 8.0;
		base.ColumnSpacing = 8.0;
		for (int i = 0; i < 3; i++)
		{
			base.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = new GridLength(1.0, GridUnitType.Star)
			});
		}
		LockClockFont[] all = LockClockFonts.All;
		for (int j = 0; j < (all.Length + 2) / 3; j++)
		{
			base.RowDefinitions.Add(new RowDefinition
			{
				Height = GridLength.Auto
			});
		}
		for (int k = 0; k < all.Length; k++)
		{
			Tile tile = new Tile(this, k, all[k], time, day, all.Length);
			Grid.SetRow(tile, k / 3);
			Grid.SetColumn(tile, (k < 6) ? (k % 3) : 0);
			if (k >= 6)
			{
				Grid.SetColumnSpan(tile, 3);
			}
			base.Children.Add(tile);
			tiles.Add(tile);
		}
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

	private int Step(int i, VirtualKey key)
	{
		return key switch
		{
			VirtualKey.Left => Math.Max(0, i - 1), 
			VirtualKey.Right => Math.Min(tiles.Count - 1, i + 1), 
			VirtualKey.Up => (i >= 6) ? 4 : Math.Max(i % 3, i - 3), 
			VirtualKey.Down => (i < 3) ? (i + 3) : Math.Min(tiles.Count - 1, 6), 
			_ => i, 
		};
	}

	private static FontFamily Family(string design)
	{
		return design switch
		{
			"Rounded" => new FontFamily("ms-appx:///Assets/Fonts/Nunito.ttf#Nunito"), 
			"Serif" => new FontFamily("ms-appx:///Assets/Fonts/SourceSerif4.ttf#Source Serif 4"), 
			"Monospaced" => new FontFamily("ms-appx:///Assets/Fonts/JetBrainsMono.ttf#JetBrains Mono"), 
			"Compressed" => new FontFamily("ms-appx:///Assets/Fonts/InterTight.ttf#Inter Tight"), 
			_ => Kit.Inter, 
		};
	}

	private static Path DayWord(string day, double cap, Brush ink)
	{
		PathGeometry pathGeometry = new PathGeometry
		{
			FillRule = FillRule.Nonzero
		};
		double num = 0.0;
		foreach (var item4 in ClockFace.Mond.Lay(day, (char _) => 0.86))
		{
			FaceGlyph item = item4.Glyph;
			double item2 = item4.X;
			double item3 = item4.Width;
			num = Math.Max(num, (item2 + item3) * cap);
			if (item == null)
			{
				continue;
			}
			foreach (FacePoint[] item5 in item.Outline)
			{
				PathFigure pathFigure = new PathFigure
				{
					StartPoint = new Point((item2 + item5[0].X) * cap, item5[0].Y * cap),
					IsClosed = true,
					IsFilled = true
				};
				PolyLineSegment polyLineSegment = new PolyLineSegment();
				for (int num2 = 1; num2 < item5.Length; num2++)
				{
					polyLineSegment.Points.Add(new Point((item2 + item5[num2].X) * cap, item5[num2].Y * cap));
				}
				pathFigure.Segments.Add(polyLineSegment);
				pathGeometry.Figures.Add(pathFigure);
			}
		}
		return new Path
		{
			Data = pathGeometry,
			Fill = ink,
			Width = Math.Ceiling(num),
			Height = cap,
			Stretch = Stretch.None,
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center
		};
	}
}
