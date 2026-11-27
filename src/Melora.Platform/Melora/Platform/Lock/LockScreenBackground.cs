using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Melora.Diagnostics;
using Melora.Lock;
using Melora.Storage;
using Windows.Storage;
using Windows.System.UserProfile;

namespace Melora.Platform.Lock;

public sealed class LockScreenBackground
{
	private readonly string folder = MeloraData.LockScreenFolder;

	private int failures;

	private string shownKey = "";

	private bool ours;

	private int restoreFailures;

	private readonly SemaphoreSlim gate = new SemaphoreSlim(1, 1);

	private int restoresAsked;

	private readonly LockPictureRefusal refusal = new LockPictureRefusal();

	private static readonly string here = LockPictureRefusal.Here;

	private static bool? supported;

	public Func<string?> GetOriginal { get; set; } = () => (string?)null;

	public Action<string?> SetOriginal { get; set; } = delegate
	{
	};

	public Func<bool> GetChanged { get; set; } = () => false;

	public Action<bool> SetChanged { get; set; } = delegate
	{
	};

	public bool Pending
	{
		get
		{
			if (ours || GetChanged())
			{
				return restoreFailures < 2;
			}
			return false;
		}
	}

	public Func<string?> GetRefused { get; set; } = () => (string?)null;

	public Action<string?> SetRefused { get; set; } = delegate
	{
	};

	public Action? Refused { get; set; }

	public Func<string?> GetTook { get; set; } = () => (string?)null;

	public Action<string?> SetTook { get; set; } = delegate
	{
	};

	public bool Supported
	{
		get
		{
			if (Answers)
			{
				return !LockPictureRefusal.Holds(GetRefused(), here);
			}
			return false;
		}
	}

	private static bool Answers
	{
		get
		{
			bool valueOrDefault = supported == true;
			if (!supported.HasValue)
			{
				valueOrDefault = Probe();
				supported = valueOrDefault;
				return valueOrDefault;
			}
			return valueOrDefault;
		}
	}

	public bool Blown => failures >= 2;

	private static bool Probe()
	{
		try
		{
			return UserProfilePersonalizationSettings.IsSupported() && UserProfilePersonalizationSettings.Current != null;
		}
		catch (Exception ex)
		{
			Log.Warn("lock screen picture: not supported (" + ex.Message + ")");
			return false;
		}
	}

	public async Task Show(byte[] png, string key)
	{
		if (!Supported || Blown || key == shownKey)
		{
			return;
		}
		int asked = Volatile.Read(in restoresAsked);
		await gate.WaitAsync();
		try
		{
			if (Blown || key == shownKey || Unwanted())
			{
				return;
			}
			Directory.CreateDirectory(folder);
			await RememberOriginal();
			if (Unwanted())
			{
				return;
			}
			foreach (string item in Directory.EnumerateFiles(folder, "cover-*.png"))
			{
				TryDelete(item);
			}
			string path = Path.Combine(folder, $"cover-{Math.Abs(key.GetHashCode()):x}.png");
			await File.WriteAllBytesAsync(path, png);
			StorageFile imageFile = await StorageFile.GetFileFromPathAsync(path);
			if (Unwanted())
			{
				return;
			}
			bool flag;
			try
			{
				flag = await UserProfilePersonalizationSettings.Current.TrySetLockScreenImageAsync(imageFile);
			}
			catch (Exception ex) when (LockPictureRefusal.IsRefusal(ex.HResult))
			{
				Failed("Windows said no: " + ex.Message, saidNo: true);
				return;
			}
			if (!flag)
			{
				Failed("Windows said no", saidNo: true);
				return;
			}
			failures = 0;
			refusal.Took();
			if (GetRefused() != null)
			{
				SetRefused(null);
			}
			if (GetTook() != here)
			{
				SetTook(here);
			}
			shownKey = key;
			ours = true;
			SetChanged(obj: true);
			Log.Info("lock screen picture: the cover");
		}
		catch (Exception ex2)
		{
			Failed(ex2.Message);
		}
		finally
		{
			gate.Release();
		}
		bool Unwanted()
		{
			return Volatile.Read(in restoresAsked) != asked;
		}
	}

	public async Task Restore()
	{
		Interlocked.Increment(ref restoresAsked);
		await gate.WaitAsync();
		try
		{
			await RestoreNow();
		}
		finally
		{
			gate.Release();
		}
	}

	public async Task RestoreForExit()
	{
		Interlocked.Increment(ref restoresAsked);
		bool held = await gate.WaitAsync(TimeSpan.FromSeconds(1L)).ConfigureAwait(continueOnCapturedContext: false);
		if (!held)
		{
			Log.Warn("lock screen picture: a new one was still being set; restoring without waiting for it");
		}
		try
		{
			await RestoreNow().ConfigureAwait(continueOnCapturedContext: false);
		}
		finally
		{
			if (held)
			{
				gate.Release();
			}
		}
	}

	private async Task RestoreNow()
	{
		if (!Pending)
		{
			return;
		}
		ours = false;
		shownKey = "";
		string original = GetOriginal();
		if (original == null || !File.Exists(original))
		{
			Log.Warn("lock screen picture: nothing to go back to");
			SetChanged(obj: false);
			return;
		}
		try
		{
			StorageFile imageFile = await StorageFile.GetFileFromPathAsync(original);
			bool num = await UserProfilePersonalizationSettings.Current.TrySetLockScreenImageAsync(imageFile);
			Log.Info(num ? "lock screen picture: back as it was" : "lock screen picture: Windows didn't take the old one back");
			if (num)
			{
				SetChanged(obj: false);
				SetOriginal(null);
				TryDelete(original);
				restoreFailures = 0;
			}
			else
			{
				restoreFailures++;
			}
		}
		catch (Exception e)
		{
			restoreFailures++;
			Log.Error("lock screen picture: restore", e);
		}
	}

	public static (string Line, bool Kept) PutBackForUninstall(string? original, bool changed, string keep)
	{
		if (!changed)
		{
			return (Line: "not Melora's", Kept: true);
		}
		if (string.IsNullOrEmpty(original) || !File.Exists(original))
		{
			return (Line: "nothing to go back to", Kept: true);
		}
		string text;
		try
		{
			if (!Answers)
			{
				text = "Windows can't be asked";
			}
			else
			{
				Task<bool> task = Task.Run(async delegate
				{
					StorageFile imageFile = await StorageFile.GetFileFromPathAsync(original);
					return await UserProfilePersonalizationSettings.Current.TrySetLockScreenImageAsync(imageFile);
				});
				if (task.Wait(TimeSpan.FromSeconds(5L)) && task.Result)
				{
					return (Line: "back as it was", Kept: true);
				}
				text = (task.IsCompleted ? "Windows didn't take the old one back" : "Windows didn't answer");
			}
		}
		catch (AggregateException ex)
		{
			text = ex.InnerException?.Message ?? ex.Message;
		}
		catch (Exception ex2)
		{
			text = ex2.Message;
		}
		try
		{
			Directory.CreateDirectory(keep);
			string text2 = Path.Combine(keep, "Lock screen before Melora" + Path.GetExtension(original));
			File.Copy(original, text2, overwrite: true);
			return (Line: text + ": the old picture kept as " + text2, Kept: true);
		}
		catch (Exception ex3) when (((ex3 is IOException || ex3 is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
			return (Line: text + "; the old picture couldn't be kept (" + ex3.Message + ")", Kept: false);
		}
	}

	private async Task RememberOriginal()
	{
		string text = GetOriginal();
		if (text != null && File.Exists(text))
		{
			return;
		}
		Uri uri = LockScreen.OriginalImageFile;
		if (!(uri == null) && uri.IsFile)
		{
			string copy = Path.Combine(folder, "original" + Path.GetExtension(uri.LocalPath));
			await Task.Run(delegate
			{
				File.Copy(uri.LocalPath, copy, overwrite: true);
			});
			SetOriginal(copy);
			Log.Info("lock screen picture: the one before kept (" + Path.GetFileName(uri.LocalPath) + ")");
		}
	}

	private void Failed(string why, bool saidNo = false)
	{
		failures++;
		bool flag = saidNo && refusal.SaidNo(LockPictureRefusal.Holds(GetTook(), here));
		Log.Warn("lock screen picture: couldn't set it (" + why + ")" + (flag ? (" — off on this Windows and Melora (" + here + ") until either is updated") : (Blown ? " — turned off until Melora restarts" : "")));
		if (!flag)
		{
			return;
		}
		SetRefused(here);
		try
		{
			foreach (string item in Directory.EnumerateFiles(folder, "cover-*.png"))
			{
				TryDelete(item);
			}
		}
		catch (IOException)
		{
		}
		if (!ours && !GetChanged())
		{
			string text = GetOriginal();
			if (text != null)
			{
				TryDelete(text);
				SetOriginal(null);
			}
		}
		Refused?.Invoke();
	}

	private static void TryDelete(string path)
	{
		try
		{
			File.Delete(path);
		}
		catch (IOException)
		{
		}
		catch (UnauthorizedAccessException)
		{
		}
	}
}
