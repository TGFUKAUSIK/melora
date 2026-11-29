using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Melora.Localization;
using Melora.Ui.Mini;
using Melora.Updates;
using Windows.Foundation;
using Windows.System;
using Windows.UI;

namespace Melora.Ui.Sheets;

public sealed class WhatsNewSheet
{
	private static readonly Color Cream = Look.Rgba(0.96, 0.9, 0.82);

	private readonly NotchSheetWindow window;

	private readonly MeloraRelease release;

	private const double Top = 64.0;

	private const double Tallest = 560.0;

	public bool Shown => window.Shown;

	public static Size Size(MeloraRelease r)
	{
		return new Size(560f, (r.Highlights.Count > 2) ? 318 : 252);
	}

	public WhatsNewSheet(MeloraRelease release)
	{
		this.release = release;
		(Grid Content, Size Size) tuple = Built();
		Grid item = tuple.Content;
		Size item2 = tuple.Size;
		window = new NotchSheetWindow(item2);
		window.SetContent(item);
		window.Closed_ += delegate
		{
			((App)Application.Current).WindowClosed();
		};
	}

	public void Open(int[]? anchor)
	{
		window.Open(anchor);
	}

	internal static (UIElement Content, Size Size) Posed(MeloraRelease release)
	{
		(Grid, Size) tuple = new WhatsNewSheet(release, posed: true).Built();
		return (Content: tuple.Item1, Size: tuple.Item2);
	}

	private WhatsNewSheet(MeloraRelease release, bool posed)
	{
		this.release = release;
		window = null;
	}

	private (Grid Content, Size Size) Built()
	{
		Grid grid = Content();
		Size size = Size(release);
		grid.Measure(new Size(size.Width, double.PositiveInfinity));
		double num = Math.Clamp(Math.Ceiling(grid.DesiredSize.Height) + 64.0, size.Height, 560.0);
		grid.Height = num - 64.0;
		return (Content: grid, Size: new Size(size.Width, num));
	}

	private Grid Content()
	{
		Grid grid = new Grid
		{
			Padding = new Thickness(36.0, 0.0, 36.0, 30.0)
		};
		grid.RowDefinitions.Add(new RowDefinition
		{
			Height = GridLength.Auto
		});
		grid.RowDefinitions.Add(new RowDefinition
		{
			Height = GridLength.Auto
		});
		grid.RowDefinitions.Add(new RowDefinition
		{
			Height = new GridLength(1.0, GridUnitType.Star)
		});
		grid.RowDefinitions.Add(new RowDefinition
		{
			Height = GridLength.Auto
		});
		grid.Children.Add(Kit.Text(string.Format(Strings.Get("WhatsNew.Title"), release.Version), 22.0, Kit.Bold, Look.Brush(Colors.White)));
		Grid grid2 = new Grid
		{
			ColumnSpacing = 26.0,
			RowSpacing = 18.0,
			Margin = new Thickness(0.0, 20.0, 0.0, 0.0)
		};
		grid2.ColumnDefinitions.Add(new ColumnDefinition());
		grid2.ColumnDefinitions.Add(new ColumnDefinition());
		List<MeloraRelease.Highlight> list = release.Highlights.Take(4).ToList();
		for (int i = 0; i < (list.Count + 1) / 2; i++)
		{
			grid2.RowDefinitions.Add(new RowDefinition
			{
				Height = GridLength.Auto
			});
		}
		for (int j = 0; j < list.Count; j++)
		{
			MeloraRelease.Highlight highlight = list[j];
			Grid grid3 = new Grid
			{
				ColumnSpacing = 12.0
			};
			grid3.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = new GridLength(26.0)
			});
			grid3.ColumnDefinitions.Add(new ColumnDefinition());
			FrameworkElement frameworkElement = Kit.Icon(highlight.Symbol, 19.0, Look.Brush(Cream));
			frameworkElement.VerticalAlignment = VerticalAlignment.Top;
			grid3.Children.Add(frameworkElement);
			StackPanel stackPanel = new StackPanel
			{
				Spacing = 3.0
			};
			stackPanel.Children.Add(Kit.Text(highlight.Title, 14.0, Kit.Semibold, Look.Brush(Colors.White)));
			stackPanel.Children.Add(Kit.Text(highlight.Text, 12.0, Kit.Regular, Look.Brush(Look.White(0.6)), wrap: true));
			Grid.SetColumn(stackPanel, 1);
			grid3.Children.Add(stackPanel);
			Grid.SetRow(grid3, j / 2);
			Grid.SetColumn(grid3, j % 2);
			grid2.Children.Add(grid3);
		}
		Grid.SetRow(grid2, 1);
		grid.Children.Add(grid2);
		Grid grid4 = new Grid
		{
			Margin = new Thickness(0.0, 14.0, 0.0, 0.0)
		};
		TextBlock textBlock = Kit.Text(Strings.Get("WhatsNew.All"), 13.0, Kit.Semibold, Look.Brush(Look.White(0.75)));
		textBlock.VerticalAlignment = VerticalAlignment.Center;
		grid4.Children.Add(Kit.Tap(new Border
		{
			Child = textBlock,
			HorizontalAlignment = HorizontalAlignment.Left
		}, ShapedWindow.Guarded("what's new: all changes", delegate
		{
			Uri target;
			if (!Uri.TryCreate(release.Url, UriKind.Absolute, out target))
			{
				target = new Uri(MeloraRelease.Changelog + "/tag/v" + release.Version);
			}
			Launcher.LaunchUriAsync(target);
		})));
		TextBlock textBlock2 = Kit.Text(Strings.Get("WhatsNew.Continue"), 13.5, Kit.Semibold, Look.Brush(Colors.Black));
		textBlock2.VerticalAlignment = VerticalAlignment.Center;
		grid4.Children.Add(Kit.Tap(new Border
		{
			Height = 36.0,
			Padding = new Thickness(22.0, 0.0, 22.0, 0.0),
			CornerRadius = new CornerRadius(18.0),
			Background = Look.Brush(Colors.White),
			HorizontalAlignment = HorizontalAlignment.Right,
			Child = textBlock2
		}, ShapedWindow.Guarded("what's new: continue", delegate
		{
			window?.Close_();
		})));
		Grid.SetRow(grid4, 3);
		grid.Children.Add(grid4);
		return grid;
	}
}
