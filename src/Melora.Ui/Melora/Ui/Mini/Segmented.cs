using System;
using System.Collections.Generic;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using WinRT;
using Windows.Foundation;

namespace Melora.Ui.Mini;

[WinRTRuntimeClassName("Microsoft.UI.Xaml.IUIElementOverrides")]
public sealed class Segmented : Grid
{
	[WinRTRuntimeClassName("Microsoft.UI.Xaml.IUIElementOverrides")]
	private sealed class EqualSegments : Panel
	{
		private const double Air = 20.0;

		public double Cap { get; init; } = double.PositiveInfinity;

		private double Share(double total)
		{
			if (base.Children.Count != 0)
			{
				return total / (double)base.Children.Count;
			}
			return 0.0;
		}

		protected override Size MeasureOverride(Size available)
		{
			double num = 0.0;
			double num2 = 0.0;
			foreach (UIElement child in base.Children)
			{
				child.Measure(new Size(double.PositiveInfinity, available.Height));
				num = Math.Max(num, child.DesiredSize.Width);
				num2 = Math.Max(num2, child.DesiredSize.Height);
			}
			double num3 = Math.Min(Math.Min(Cap, available.Width), (double)base.Children.Count * (num + 20.0));
			foreach (UIElement child2 in base.Children)
			{
				child2.Measure(new Size(Share(num3), available.Height));
			}
			return new Size(num3, double.IsInfinity(available.Height) ? num2 : available.Height);
		}

		protected override Size ArrangeOverride(Size final)
		{
			double num = Share(final.Width);
			for (int i = 0; i < base.Children.Count; i++)
			{
				base.Children[i].Arrange(new Rect((double)i * num, 0.0, num, final.Height));
			}
			return final;
		}
	}

	private readonly Look look;

	private readonly List<(Border seg, TextBlock text)> parts = new List<(Border, TextBlock)>();

	public int Picked { get; private set; }

	public event Action<int>? Changed;

	public Segmented(Look look, double width, int picked, params string[] names)
	{
		this.look = look;
		base.Width = width;
		base.Height = 20.0;
		EqualSegments equalSegments = new EqualSegments
		{
			Cap = width - 3.0
		};
		base.Children.Add(new Border
		{
			HorizontalAlignment = HorizontalAlignment.Center,
			CornerRadius = new CornerRadius(6.0),
			Background = look.PrimaryBrush(look.Dark ? 0.1 : 0.06),
			Padding = new Thickness(1.5),
			Child = equalSegments
		});
		for (int i = 0; i < names.Length; i++)
		{
			TextBlock textBlock = Kit.Text(names[i], 11.0, Kit.Regular, look.Label);
			textBlock.HorizontalAlignment = HorizontalAlignment.Center;
			textBlock.VerticalAlignment = VerticalAlignment.Center;
			TextBlock textBlock2 = Kit.Text(names[i], 11.0, Kit.Medium, look.Label);
			textBlock2.Opacity = 0.0;
			textBlock2.VerticalAlignment = VerticalAlignment.Center;
			Border border = new Border
			{
				CornerRadius = new CornerRadius(4.5),
				BorderThickness = new Thickness(0.5),
				Child = new Grid
				{
					Children = 
					{
						(UIElement)textBlock2,
						(UIElement)textBlock
					}
				}
			};
			int index = i;
			Kit.Tap(border, delegate
			{
				if (index != Picked)
				{
					Set(index);
					this.Changed?.Invoke(index);
				}
			});
			equalSegments.Children.Add(border);
			parts.Add((border, textBlock));
		}
		Set(picked);
	}

	public void Set(int picked)
	{
		Picked = picked;
		for (int i = 0; i < parts.Count; i++)
		{
			bool flag = i == picked;
			parts[i].seg.Background = (flag ? Look.Brush(look.Dark ? Look.White(0.24) : Colors.White) : new SolidColorBrush(Colors.Transparent));
			parts[i].seg.BorderBrush = Look.Brush((flag && !look.Dark) ? Look.Black(0.08) : Colors.Transparent);
			parts[i].text.FontWeight = (flag ? Kit.Medium : Kit.Regular);
		}
	}
}
