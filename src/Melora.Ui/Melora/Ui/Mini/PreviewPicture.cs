using System;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Melora.Diagnostics;
using Melora.Ipc;
using Windows.Foundation;
using Windows.Storage.Streams;

namespace Melora.Ui.Mini;

internal sealed class PreviewPicture : Grid
{
	public static string? Fixtures;

	public static bool Posed;

	private readonly PreviewAsker asker;

	private readonly Func<string> signature;

	private readonly Func<bool> windowShown;

	private readonly Image image = new Image
	{
		Stretch = Stretch.UniformToFill,
		Opacity = 0.0
	};

	private readonly Border frame;

	private readonly FrameworkElement sign;

	private readonly DispatcherQueueTimer quiet;

	private readonly DispatcherQueueTimer minute;

	private bool loaded;

	private bool inView = true;

	private bool shown;

	private double boxW;

	private double boxH;

	private long reads;

	public Func<string>? Fixture { get; set; }

	public bool Minutely { get; init; }

	public PreviewPicture(Look look, string kind, string? part, double width, double height, Func<string> signature, Func<bool> windowShown)
	{
		asker = new PreviewAsker(kind, part);
		this.signature = signature;
		this.windowShown = windowShown;
		boxW = width;
		boxH = height;
		base.Width = width;
		base.Height = height;
		Border item = new Border
		{
			Background = new LinearGradientBrush
			{
				StartPoint = new Point(0f, 0f),
				EndPoint = new Point(1f, 1f),
				GradientStops = 
				{
					new GradientStop
					{
						Color = (look.Dark ? Look.White(0.07) : Look.Black(0.05)),
						Offset = 0.0
					},
					new GradientStop
					{
						Color = (look.Dark ? Look.White(0.02) : Look.Black(0.02)),
						Offset = 1.0
					}
				}
			}
		};
		sign = Kit.Icon("photo.fill", 18.0, look.PrimaryBrush(look.Dark ? 0.16 : 0.14));
		sign.HorizontalAlignment = HorizontalAlignment.Center;
		sign.VerticalAlignment = VerticalAlignment.Center;
		Grid child = new Grid
		{
			Children = 
			{
				(UIElement)item,
				(UIElement)sign,
				(UIElement)image
			}
		};
		frame = new Border
		{
			CornerRadius = new CornerRadius(10.0),
			BorderBrush = look.PrimaryBrush(look.Dark ? 0.12 : 0.1),
			BorderThickness = new Thickness(0.5),
			Child = child
		};
		base.Children.Add(frame);
		quiet = DispatcherQueue.GetForCurrentThread().CreateTimer();
		quiet.IsRepeating = false;
		quiet.Tick += delegate
		{
			Pump();
		};
		minute = DispatcherQueue.GetForCurrentThread().CreateTimer();
		minute.IsRepeating = false;
		minute.Tick += delegate
		{
			Refresh();
		};
		base.Loaded += delegate
		{
			loaded = true;
			App.PreviewArrived += Arrived;
			if (Posed)
			{
				ShowFixture();
			}
			else
			{
				Refresh();
			}
		};
		base.Unloaded += delegate
		{
			loaded = false;
			App.PreviewArrived -= Arrived;
			quiet.Stop();
			minute.Stop();
			asker.Forget();
		};
		base.EffectiveViewportChanged += delegate(FrameworkElement _, EffectiveViewportChangedEventArgs e)
		{
			Rect effectiveViewport = e.EffectiveViewport;
			bool flag = effectiveViewport.Width > 0.0 && effectiveViewport.Height > 0.0 && effectiveViewport.Bottom + 160.0 >= 0.0 && effectiveViewport.Top - 160.0 <= base.ActualHeight && effectiveViewport.Right >= 0.0 && effectiveViewport.Left <= base.ActualWidth;
			if (flag != inView)
			{
				inView = flag;
				Refresh();
			}
		};
	}

	public void SetBox(double width, double height)
	{
		if (!(Math.Abs(width - boxW) < 0.5) || !(Math.Abs(height - boxH) < 0.5))
		{
			boxW = width;
			boxH = height;
			base.Width = width;
			base.Height = height;
			Refresh();
		}
	}

	public void Refresh()
	{
		if (!Posed && loaded)
		{
			(int Width, int Height) tuple = Pixels();
			int item = tuple.Width;
			int item2 = tuple.Height;
			string value = (Minutely ? DateTime.Now.ToString("yyyyMMddHHmm", CultureInfo.InvariantCulture) : "");
			asker.Want($"{signature()}|{item}x{item2}|{value}", Environment.TickCount64);
			Pump();
		}
	}

	private (int Width, int Height) Pixels()
	{
		double num = base.XamlRoot?.RasterizationScale ?? 1.0;
		return Previews.Size((int)Math.Round(boxW * num), (int)Math.Round(boxH * num));
	}

	private void Pump()
	{
		if (Posed)
		{
			return;
		}
		asker.Seen(loaded && inView && windowShown());
		minute.Stop();
		if (Minutely && asker.IsSeen)
		{
			DateTime now = DateTime.Now;
			minute.Interval = TimeSpan.FromMilliseconds(60000 - (now.Second * 1000 + now.Millisecond) + 50);
			minute.Start();
		}
		quiet.Stop();
		long tickCount = Environment.TickCount64;
		long? num = asker.DueIn(tickCount);
		if (!num.HasValue)
		{
			return;
		}
		long valueOrDefault = num.GetValueOrDefault();
		if (valueOrDefault > 0)
		{
			quiet.Interval = TimeSpan.FromMilliseconds(valueOrDefault);
			quiet.Start();
			return;
		}
		(int Width, int Height) tuple = Pixels();
		int item = tuple.Width;
		int item2 = tuple.Height;
		UiMessage uiMessage = asker.Ask(tickCount, item, item2);
		if (uiMessage != null)
		{
			((App)Application.Current).Send(uiMessage);
		}
	}

	private void Arrived(PreviewMessage answer)
	{
		if (asker.Take(answer))
		{
			string path = answer.Path;
			if (path != null)
			{
				Show(path);
			}
		}
	}

	private async Task ShowFixture()
	{
		if (Fixtures != null)
		{
			string text = Fixture?.Invoke() ?? Previews.Slot(asker.Kind, asker.Part);
			string path = Path.Combine(Fixtures, text + ".png");
			if (File.Exists(path))
			{
				await Show(path, fade: false);
			}
		}
	}

	private async Task Show(string path, bool fade = true)
	{
		long read = ++reads;
		try
		{
			byte[] source = await File.ReadAllBytesAsync(path);
			BitmapImage picture = new BitmapImage();
			using InMemoryRandomAccessStream stream = new InMemoryRandomAccessStream();
			await stream.WriteAsync(source.AsBuffer());
			stream.Seek(0uL);
			await picture.SetSourceAsync(stream);
			if ((!loaded && !Posed) || read != reads)
			{
				return;
			}
			image.Source = picture;
			if (!shown && fade)
			{
				image.Opacity = 0.0;
				Kit.Fade(image, 1.0, 0.25);
			}
			else
			{
				image.Opacity = 1.0;
			}
			shown = true;
			sign.Visibility = Visibility.Collapsed;
		}
		catch (Exception ex)
		{
			Log.Warn("mini: an example's picture not readable (" + ex.GetType().Name + ")");
		}
	}
}
