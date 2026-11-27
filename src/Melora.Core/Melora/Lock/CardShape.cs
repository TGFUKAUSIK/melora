using System;
using System.Runtime.CompilerServices;
using Melora.Desktop;
using Melora.Media;

namespace Melora.Lock;

public sealed record CardShape(bool Roomy)
{
	public LockSize Base
	{
		get
		{
			if (!Roomy)
			{
				return LockLayout.CardBase;
			}
			return LockLayout.BareCardBase;
		}
	}

	public LockInsets Pad
	{
		get
		{
			if (!Roomy)
			{
				return LockLayout.CardPadding;
			}
			return LockLayout.BarePadding;
		}
	}

	public double Inner => LockLayout.CardBase.Width - Pad.Leading - Pad.Trailing;

	public double Zoom => 1.1 * (Roomy ? 1.13 : 1.0);

	public double Corner
	{
		get
		{
			if (!Roomy)
			{
				return 19.0;
			}
			return 15.0;
		}
	}

	public double CoverBase
	{
		get
		{
			if (!Roomy)
			{
				return 34.0;
			}
			return 36.0;
		}
	}

	public double Left => Pad.Leading;

	public double Mid => Left + Inner / 2.0;

	public double ListTop => Pad.Top;

	public double ListHeight
	{
		get
		{
			if (!Roomy)
			{
				return 50.0;
			}
			return 54.0;
		}
	}

	public double ScrubY
	{
		get
		{
			if (!Roomy)
			{
				return Pad.Top + 34.0 + 6.0 + 5.0;
			}
			return Pad.Top + 36.0 + 6.6 + 5.0;
		}
	}

	public double ControlsY
	{
		get
		{
			if (!Roomy)
			{
				return Pad.Top + 34.0 + 6.0 + 10.0 + 6.0 + 8.0;
			}
			return Pad.Top + 36.0 + 6.6 + 10.0 + 7.4 + 8.0;
		}
	}

	public double VolumeRowY => ListTop + ListHeight + 6.0 + 8.0;

	public double VolumeLeft => Left + 14.0;

	public double VolumeRight => Left + Inner - 38.0;

	public double Step => Roomy ? 41 : 36;

	public SceneRect Cover => new SceneRect(Pad.Leading, Pad.Top, CoverBase, CoverBase);

	public static readonly CardShape Normal = new CardShape(Roomy: false);

	public static readonly CardShape Bare = new CardShape(Roomy: true);

	public (double X0, double X1) ScrubEnds(double duration)
	{
		double duration2 = Math.Max(duration, 1.0);
		double baseWidth;
		double baseWidth2;
		if (!Roomy)
		{
			double num = 24.0;
			baseWidth = num;
			baseWidth2 = 22.0;
		}
		else
		{
			double num = 21.0;
			baseWidth = num;
			baseWidth2 = 17.0;
		}
		return (X0: Left + Formats.TimeWidth(duration2, baseWidth2) + 4.0, X1: Left + Inner - Formats.TimeWidth(duration2, baseWidth) - 4.0);
	}

	public double VolumeAt(double kx)
	{
		return Math.Clamp((kx - VolumeLeft) / (VolumeRight - VolumeLeft), 0.0, 1.0);
	}

	public (double X, double Y)? Centre(CardHit hit)
	{
		return hit switch
		{
			CardHit.Previous => (Mid - Step, ControlsY), 
			CardHit.PlayPause => (Mid, ControlsY), 
			CardHit.Next => (Mid + Step, ControlsY), 
			CardHit.Output => (Left + Inner - 10.0, ControlsY), 
			CardHit.Shuffle => (Left + 10.0, ControlsY), 
			_ => null, 
		};
	}

	public (CardHit Hit, int Index) HitTest(double kx, double ky, CardState state)
	{
		if (kx < 0.0 || ky < 0.0 || kx > Base.Width || ky > Base.Height)
		{
			return (Hit: CardHit.None, Index: 0);
		}
		if (state.ShowDevices)
		{
			if (ky >= ListTop && ky < ListTop + ListHeight)
			{
				int num = (int)((ky - ListTop) / 16.5);
				if (num >= Math.Min(state.Outputs - state.DeviceTop, 3))
				{
					return (Hit: CardHit.None, Index: 0);
				}
				return (Hit: CardHit.Device, Index: state.DeviceTop + num);
			}
			if (Math.Abs(ky - VolumeRowY) <= 8.0)
			{
				if (kx >= Left + Inner - 20.0)
				{
					return (Hit: CardHit.Output, Index: 0);
				}
				if (kx >= VolumeLeft - 4.0 && kx <= VolumeRight + 4.0)
				{
					return (Hit: CardHit.Volume, Index: (int)Math.Round(VolumeAt(kx) * 1000.0));
				}
			}
			return (Hit: CardHit.None, Index: 0);
		}
		if (Math.Abs(ky - ScrubY) <= 7.0)
		{
			var (num2, num3) = ScrubEnds(state.Duration);
			if (!(kx >= num2) || !(kx <= num3))
			{
				return (Hit: CardHit.None, Index: 0);
			}
			return (Hit: CardHit.Scrub, Index: (int)Math.Round((kx - num2) / (num3 - num2) * 1000.0));
		}
		if (Math.Abs(ky - ControlsY) <= 8.0)
		{
			CardHit[] array = new CardHit[5]
			{
				CardHit.Previous,
				CardHit.PlayPause,
				CardHit.Next,
				CardHit.Output,
				CardHit.Shuffle
			};
			foreach (CardHit cardHit in array)
			{
				if ((cardHit != CardHit.Output || state.Output) && (cardHit != CardHit.Shuffle || (Roomy && state.Shuffle)))
				{
					(double, double)? tuple2 = Centre(cardHit);
					if (tuple2.HasValue && Math.Abs(kx - tuple2.GetValueOrDefault().Item1) <= 10.0)
					{
						return (Hit: cardHit, Index: 0);
					}
				}
			}
		}
		return (Hit: CardHit.None, Index: 0);
	}

	public SceneRect? Area(CardHit hit)
	{
		(double, double)? tuple = Centre(hit);
		if (tuple.HasValue)
		{
			(double, double) valueOrDefault = tuple.GetValueOrDefault();
			return new SceneRect(valueOrDefault.Item1 - 10.0, valueOrDefault.Item2 - 8.0, 20.0, 16.0);
		}
		return null;
	}

	[CompilerGenerated]
	private CardShape(CardShape original)
	{
		Roomy = original.Roomy;
	}
}
