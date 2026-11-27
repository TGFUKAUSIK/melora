using System;
using System.Linq;
using Melora.Diagnostics;

namespace Melora.ScreenSaver;

public sealed class ScreenSaverKeeper(IScreenSaverSystem system, IScreenSaverMemory memory)
{
	public const int FuseAfter = 2;

	private int failures;

	private ScreenSaverWish? applied;

	public bool Registered { get; private set; }

	public string? Blocked { get; private set; }

	public int? PickedMinutes { get; private set; }

	public string? Problem { get; private set; }

	public bool PolicyControls()
	{
		return ScreenSaverNames.All.Any(system.PolicySets);
	}

	public static bool IsOurs(string? exe)
	{
		if (string.IsNullOrWhiteSpace(exe))
		{
			return false;
		}
		string text = exe.Trim().Trim('"').TrimEnd();
		int num = text.LastIndexOfAny(new char[2] { '\\', '/' });
		return string.Equals((num >= 0) ? text.Substring(num + 1) : text, "Melora.scr", StringComparison.OrdinalIgnoreCase);
	}

	public ScreenSaverValues Read()
	{
		return new ScreenSaverValues(system.Get("SCRNSAVE.EXE"), system.Get("ScreenSaveActive"), system.Get("ScreenSaveTimeOut"), system.Get("ScreenSaverIsSecure"));
	}

	public ScreenSaverOutcome Apply(ScreenSaverWish wish)
	{
		PickedMinutes = null;
		Blocked = (PolicyControls() ? "policy" : ((!wish.ScrThere) ? "missing" : null));
		if (!wish.On || !wish.Allowed || Blocked != null)
		{
			if (!Registered && memory.Before == null && !IsOurs(system.Get("SCRNSAVE.EXE")))
			{
				return ScreenSaverOutcome.Nothing;
			}
			try
			{
				return Restore(broadcast: true) switch
				{
					ScreenSaverRestore.NotOurs => ScreenSaverOutcome.Nothing, 
					ScreenSaverRestore.Replaced => wish.On ? ChangedOutside() : ScreenSaverOutcome.Nothing, 
					_ => ScreenSaverOutcome.Restored, 
				};
			}
			catch (Exception e)
			{
				Log.Error("screen saver: Windows' own not put back", e);
				return ScreenSaverOutcome.Nothing;
			}
		}
		if (Registered)
		{
			if (!IsOurs(system.Get("SCRNSAVE.EXE")))
			{
				Registered = false;
				applied = null;
				memory.Before = null;
				return ChangedOutside();
			}
			ScreenSaverWish screenSaverWish = applied;
			if ((object)screenSaverWish != null && screenSaverWish.Minutes == ((wish.Minutes > 0) ? ScreenSaverChoices.Effective(wish.Minutes) : screenSaverWish.Minutes) && screenSaverWish.Password == wish.Password && screenSaverWish.ScrPath == wish.ScrPath)
			{
				return ScreenSaverOutcome.Nothing;
			}
		}
		while (true)
		{
			try
			{
				Register(wish);
				Registered = true;
				return ScreenSaverOutcome.Registered;
			}
			catch (Exception e2)
			{
				Log.Error("screen saver: Windows didn't take Melora's", e2);
				Registered = false;
				applied = null;
				try
				{
					Restore(broadcast: true);
				}
				catch (Exception e3)
				{
					Log.Error("screen saver: Windows' own not put back", e3);
				}
				if (Fail("register"))
				{
					return ScreenSaverOutcome.Tripped;
				}
			}
		}
	}

	private ScreenSaverOutcome ChangedOutside()
	{
		Log.Info("screen saver: another one was picked in Windows — Melora's is off");
		Problem = "changed";
		return ScreenSaverOutcome.ChangedOutside;
	}

	private void Register(ScreenSaverWish wish)
	{
		ScreenSaverBefore screenSaverBefore = memory.Before;
		ScreenSaverValues screenSaverValues = Read();
		if (screenSaverBefore == null || !IsOurs(screenSaverValues.Exe))
		{
			ScreenSaverLive screenSaverLive = system.Live();
			screenSaverBefore = (IsOurs(screenSaverValues.Exe) ? new ScreenSaverBefore(screenSaverValues with
			{
				Exe = null,
				Active = "0"
			}, screenSaverLive with
			{
				Active = false
			}) : new ScreenSaverBefore(screenSaverValues, screenSaverLive));
			memory.Before = screenSaverBefore;
		}
		int num = ((wish.Minutes > 0) ? ScreenSaverChoices.Effective(wish.Minutes) : ScreenSaverChoices.FromWindows(screenSaverBefore.Values));
		if (wish.Minutes <= 0)
		{
			PickedMinutes = num;
		}
		system.Set("SCRNSAVE.EXE", system.ShortPath(wish.ScrPath));
		if (!system.SetLive(new ScreenSaverLive(Active: true, num * 60, wish.Password), persist: true, broadcast: true))
		{
			throw new InvalidOperationException("SystemParametersInfo refused the screen saver's values");
		}
		applied = wish with
		{
			Minutes = num
		};
		Log.Info($"screen saver: Melora Lock after {num} min{(wish.Password ? ", Windows asks for the password" : "")}");
	}

	public ScreenSaverRestore Restore(bool broadcast)
	{
		bool registered = Registered;
		Registered = false;
		applied = null;
		ScreenSaverBefore before = memory.Before;
		if (!IsOurs(system.Get("SCRNSAVE.EXE")))
		{
			if (before != null)
			{
				memory.Before = null;
			}
			if (before != null && Read() == before.Values)
			{
				return ScreenSaverRestore.NotOurs;
			}
			if (!registered && !(before != null))
			{
				return ScreenSaverRestore.NotOurs;
			}
			return ScreenSaverRestore.Replaced;
		}
		if (before == null)
		{
			system.Set("SCRNSAVE.EXE", null);
			system.SetLive(system.Live()with
			{
				Active = false
			}, persist: true, broadcast);
			Log.Info("screen saver: Melora's taken out (nothing kept from before: no screen saver)");
			return ScreenSaverRestore.Cleared;
		}
		system.Set("SCRNSAVE.EXE", before.Values.Exe);
		system.Set("ScreenSaveActive", before.Values.Active);
		system.Set("ScreenSaveTimeOut", before.Values.TimeOut);
		system.Set("ScreenSaverIsSecure", before.Values.Secure);
		system.SetLive(before.Live, persist: false, broadcast);
		memory.Before = null;
		Log.Info("screen saver: Windows' own is back");
		return ScreenSaverRestore.Restored;
	}

	public bool StartFailed()
	{
		return Fail("start");
	}

	private bool Fail(string why)
	{
		if (++failures < 2)
		{
			return false;
		}
		Problem = why;
		return true;
	}

	public void Reset()
	{
		failures = 0;
		Problem = null;
	}
}
