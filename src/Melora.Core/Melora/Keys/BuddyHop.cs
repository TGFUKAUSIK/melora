using Melora.Animation;

namespace Melora.Keys;

public static class BuddyHop
{
	public const double Height = 9.0;

	public const double Length = 1.3;

	private static readonly (double at, bool up)[] Steps = new(double, bool)[4]
	{
		(0.0, true),
		(0.2, false),
		(0.42, true),
		(0.62, false)
	};

	public static double At(double age)
	{
		if (age <= 0.0)
		{
			return 0.0;
		}
		SpringValue springValue = new SpringValue(0.0);
		(double, bool)[] steps = Steps;
		for (int i = 0; i < steps.Length; i++)
		{
			var (num, flag) = steps[i];
			if (age < num)
			{
				break;
			}
			springValue.Retarget(flag ? 9.0 : 0.0, new Spring(0.22, flag ? 0.7 : 0.5), num);
		}
		return springValue.Value(age);
	}
}
