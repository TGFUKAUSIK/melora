using System;

namespace Melora.Island;

public readonly record struct AlarmLayout(double Width, double Height)
{
	public double Top => Math.Max(0.0, (Height - 110.0) / 2.0);

	public double FamilyRow => Top + 22.0 + 9.0;

	public double NumberRow => FamilyRow + 24.0 + 6.0;

	public double VolumeRow => NumberRow + 24.0 + 9.0;

	public double FamilyWidth => (Width - 6.0) / 2.0;

	public double NumberWidth => (Width - 36.0) / 10.0;

	public Rect Done => new Rect(Width - 24.0, Top, 22.0, 22.0);

	public Rect DoneHit
	{
		get
		{
			Rect rect = Done.Inflate(4.0);
			return rect with
			{
				Width = Math.Min(rect.Right, Width) - rect.X
			};
		}
	}

	public Rect Line => new Rect(16.0, VolumeRow, Width - 32.0, 16.0);

	public Rect LineHit => new Rect(10.0, VolumeRow, Width - 32.0 + 12.0, 16.0);

	public const double RowHeight = 24.0;

	public const double Gap = 6.0;

	public const double Spacing = 9.0;

	public const double NumberGap = 4.0;

	public const double TitleHeight = 22.0;

	public const double LineHeight = 16.0;

	public const double LineInset = 16.0;

	public const double LineSlop = 6.0;

	public const double Total = 110.0;

	public Rect Family(int k)
	{
		return new Rect((double)k * (FamilyWidth + 6.0), FamilyRow, FamilyWidth, 24.0);
	}

	public Rect Number(int n)
	{
		return new Rect((double)(n - 1) * (NumberWidth + 4.0), NumberRow, NumberWidth, 24.0);
	}
}
