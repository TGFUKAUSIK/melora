namespace Melora.Lock;

public static class LockSounds
{
	public static readonly SoundRecipe Lock;

	public static readonly SoundRecipe Unlock;

	private static byte[]? lockWav;

	private static byte[]? unlockWav;

	public static byte[] LockWav => lockWav ?? (lockWav = SoundRecipe.Wav(Lock.Render()));

	public static byte[] UnlockWav => unlockWav ?? (unlockWav = SoundRecipe.Wav(Unlock.Render(1.0, 11u)));

	private static Tone T(double at, double freq, double decay, double amp)
	{
		return new Tone(at, freq, decay, amp);
	}

	private static Burst B(double at, double amp, double tau, double? low = null, double? high = null)
	{
		return new Burst(at, amp, tau, low, high);
	}

	static LockSounds()
	{
		Tone[] tones = new Tone[18]
		{
			T(0.003, 3800.0, 0.0018, 1.1),
			T(0.003, 6100.0, 0.001, 0.5),
			T(0.003, 1800.0, 0.003, 0.4),
			T(0.014, 3600.0, 0.0008, 0.12),
			T(0.027, 3600.0, 0.002, 0.5),
			T(0.027, 6100.0, 0.0012, 0.3),
			T(0.027, 1520.0, 0.005, 0.45),
			T(0.027, 640.0, 0.008, 0.18),
			T(0.066, 540.0, 0.006, 0.55),
			T(0.066, 3600.0, 0.0012, 0.3),
			T(0.066, 1600.0, 0.002, 0.25),
			T(0.069, 270.0, 0.02, 0.55),
			T(0.069, 430.0, 0.013, 0.42),
			T(0.069, 340.0, 0.015, 0.32),
			T(0.076, 430.0, 0.006, 0.3),
			T(0.083, 270.0, 0.008, 0.28),
			T(0.089, 380.0, 0.006, 0.2),
			T(0.09, 160.0, 0.03, 0.15)
		};
		Burst[] array = new Burst[7];
		double? high = 2500.0;
		array[0] = B(0.003, 0.9, 0.0008, null, high);
		array[1] = B(0.027, 0.5, 0.0012, 7000.0, 1200.0);
		array[2] = B(0.029, 0.12, 0.004, 5000.0, 1000.0);
		array[3] = B(0.066, 0.5, 0.0012, 4000.0, 300.0);
		array[4] = B(0.076, 0.32, 0.001, 2500.0, 200.0);
		array[5] = B(0.083, 0.28, 0.001, 2500.0, 200.0);
		array[6] = B(0.089, 0.18, 0.001, 2500.0, 200.0);
		Lock = new SoundRecipe(tones, array, 0.22, 0.5);
		Tone[] tones2 = new Tone[3]
		{
			T(0.0, 3300.0, 0.0016, 0.35),
			T(0.048, 3900.0, 0.0014, 0.3),
			T(0.094, 4600.0, 0.0011, 0.12)
		};
		Burst[] array2 = new Burst[3];
		high = 2500.0;
		array2[0] = B(0.0, 0.3, 0.0005, null, high);
		high = 2800.0;
		array2[1] = B(0.048, 0.26, 0.00045, null, high);
		high = 3200.0;
		array2[2] = B(0.094, 0.1, 0.0004, null, high);
		Unlock = new SoundRecipe(tones2, array2, 0.14, 0.3);
	}
}
