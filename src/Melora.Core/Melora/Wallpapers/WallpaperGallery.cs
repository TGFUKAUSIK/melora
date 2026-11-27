using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Melora.Diagnostics;
using Melora.Localization;

namespace Melora.Wallpapers;

public sealed class WallpaperGallery
{
	public enum Phase
	{
		Loading,
		Ready,
		Failed
	}

	private readonly Func<long> clock;

	private readonly IWallpaperFiles _003Cfiles_003EP;

	private readonly IDesktop? _003Cdesktop_003EP;

	private readonly Func<string?> _003ClicenceStatus_003EP;

	private readonly Func<OwnWallpaperSet?>? _003Cpublished_003EP;

	private readonly Func<string?>? _003ClockPicture_003EP;


	private OwnWallpaperSet? mine;

	public const int FreeCount = 5;

	private OwnWallpaperSet? LastSet
	{
		get
		{
			OwnWallpaperSet ownWallpaperSet = _003Cpublished_003EP?.Invoke();
			if ((object)ownWallpaperSet == null || (!(mine == null) && ownWallpaperSet.AtMs < mine.AtMs))
			{
				return mine;
			}
			return ownWallpaperSet;
		}
	}

	public Phase State { get; private set; }

	public IReadOnlyList<Wallpaper> Items { get; private set; }

	public IReadOnlyList<string> Categories { get; private set; }

	public string? Category { get; private set; }

	public Wallpaper? Selected { get; private set; }

	public string? Applying { get; private set; }

	public string? OnDesktop { get; private set; }

	public string? OnLock { get; private set; }

	public string? Problem { get; private set; }

	public bool PanelHidden { get; set; }

	public IReadOnlyList<Wallpaper> Shown
	{
		get
		{
			if (!Trying)
			{
				if (Category != null)
				{
					List<Wallpaper> list = new List<Wallpaper>();
					list.AddRange(Items.Where((Wallpaper w) => w.Category == Category));
					return new _003C_003Ez__ReadOnlyList<Wallpaper>(list);
				}
				return Items;
			}
			List<Wallpaper> list2 = new List<Wallpaper>();
			list2.AddRange(Items.Take(5));
			return new _003C_003Ez__ReadOnlyList<Wallpaper>(list2);
		}
	}

	public bool Trying => _003ClicenceStatus_003EP() == "trial";

	public bool Allowed
	{
		get
		{
			switch (_003ClicenceStatus_003EP())
			{
			case "free":
			case "trial":
			case "activated":
				return true;
			default:
				return false;
			}
		}
	}

	public int LockedCount
	{
		get
		{
			if (!Trying)
			{
				return 0;
			}
			return Math.Max(0, Items.Count - 5);
		}
	}

	public event Action? Changed;

	public event Action<Wallpaper>? Picked;

	public event Action<OwnWallpaperSet>? DesktopSet;

	public event Action<WallpaperSetDone>? SetDone;

	public WallpaperGallery(IWallpaperFiles files, IDesktop? desktop, Func<string?> licenceStatus, Func<OwnWallpaperSet?>? published = null, Func<long>? nowMs = null, Func<string?>? lockPicture = null)
	{
		_003Cfiles_003EP = files;
		_003Cdesktop_003EP = desktop;
		_003ClicenceStatus_003EP = licenceStatus;
		_003Cpublished_003EP = published;
		_003ClockPicture_003EP = lockPicture;
		clock = nowMs ?? ((Func<long>)(() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()));
		Items = Array.Empty<Wallpaper>();
		Categories = Array.Empty<string>();
	}

	public async Task OpenAsync()
	{
		Problem = null;
		ReadDesktop();
		ReadLock();
		this.Changed?.Invoke();
		await LoadCatalogAsync();
	}

	private async Task LoadCatalogAsync()
	{
		if (Items.Count == 0)
		{
			State = Phase.Loading;
		}
		this.Changed?.Invoke();
		try
		{
			WallpaperCatalog wallpaperCatalog = await _003Cfiles_003EP.CatalogAsync();
			Items = wallpaperCatalog.Items;
			Categories = wallpaperCatalog.Categories;
			State = Phase.Ready;
			Wallpaper s = Selected;
			if ((object)s != null && Shown.Any((Wallpaper w) => w.Id == s.Id))
			{
				Select(s);
			}
			else
			{
				Wallpaper wallpaper = Shown.FirstOrDefault();
				if ((object)wallpaper != null)
				{
					Select(wallpaper);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Warn("wallpapers: no catalog (" + ex.Message + ")");
			if (Items.Count == 0)
			{
				State = Phase.Failed;
			}
		}
		this.Changed?.Invoke();
	}

	public void Show(string? category)
	{
		Category = category;
		Wallpaper s = Selected;
		if ((object)s != null && Shown.Any((Wallpaper w) => w.Id == s.Id))
		{
			this.Changed?.Invoke();
			return;
		}
		Wallpaper wallpaper = Shown.FirstOrDefault();
		if ((object)wallpaper != null)
		{
			Select(wallpaper);
		}
		else
		{
			this.Changed?.Invoke();
		}
	}

	public void Select(Wallpaper w)
	{
		Selected = w;
		Problem = null;
		this.Changed?.Invoke();
		this.Picked?.Invoke(w);
	}

	public void Move(int step)
	{
		IReadOnlyList<Wallpaper> shown = Shown;
		Wallpaper s = Selected;
		if ((object)s != null)
		{
			int num = shown.ToList().FindIndex((Wallpaper w) => w.Id == s.Id);
			if (num >= 0 && num + step >= 0 && num + step < shown.Count)
			{
				Select(shown[num + step]);
			}
		}
	}

	public IEnumerable<Wallpaper> Neighbours(Wallpaper w)
	{
		IReadOnlyList<Wallpaper> list = Shown;
		int num = list.ToList().FindIndex((Wallpaper x) => x.Id == w.Id);
		if (num < 0)
		{
			yield break;
		}
		int[] array = new int[2]
		{
			num + 1,
			num - 1
		};
		foreach (int num3 in array)
		{
			if (num3 >= 0 && num3 < list.Count)
			{
				yield return list[num3];
			}
		}
	}

	public async Task ApplyAsync(string? monitor = null, WallpaperTarget target = WallpaperTarget.Desktop)
	{
		if (!Allowed)
		{
			return;
		}
		Wallpaper w = Selected;
		if ((object)w == null || Applying != null || (Trying && !Shown.Any((Wallpaper x) => x.Id == w.Id)))
		{
			return;
		}
		Applying = w.Id;
		Problem = null;
		this.Changed?.Invoke();
		try
		{
			string text = await _003Cfiles_003EP.FileAsync("full", w.Id);
			WallpaperTarget wallpaperTarget = (WallpaperTarget)0;
			OwnWallpaperSet ownWallpaperSet = null;
			if (target.HasDesktop() && _003Cdesktop_003EP != null)
			{
				string[] before = Before(monitor);
				_003Cdesktop_003EP.Set(text, monitor);
				ownWallpaperSet = (mine = new OwnWallpaperSet(Path.GetFullPath(text), monitor, before, clock()));
				OnDesktop = w.Id;
				wallpaperTarget |= WallpaperTarget.Desktop;
				Log.Info("wallpapers: " + w.Id + " on " + ((monitor == null) ? "every monitor" : monitor));
				this.DesktopSet?.Invoke(ownWallpaperSet);
			}
			if (target.HasLock() && _003ClockPicture_003EP != null)
			{
				OnLock = w.Id;
				wallpaperTarget |= WallpaperTarget.Lock;
				Log.Info("wallpapers: " + w.Id + " on Melora Lock");
			}
			if (wallpaperTarget != 0)
			{
				this.SetDone?.Invoke(new WallpaperSetDone(wallpaperTarget, Path.GetFullPath(text), ownWallpaperSet));
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"wallpapers: {w.Id} couldn't be set ({ex.Message})");
			Problem = Strings.Get("Wallpapers.CouldntGet");
		}
		finally
		{
			Applying = null;
			this.Changed?.Invoke();
		}
	}

	public void DesktopChanged()
	{
		string onDesktop = OnDesktop;
		ReadDesktop();
		if (OnDesktop != onDesktop)
		{
			this.Changed?.Invoke();
		}
	}

	public void LockChanged()
	{
		string onLock = OnLock;
		ReadLock();
		if (OnLock != onLock)
		{
			this.Changed?.Invoke();
		}
	}

	private void ReadLock()
	{
		string text = _003ClockPicture_003EP?.Invoke();
		OnLock = ((text != null) ? Ours(text) : null);
	}

	private void ReadDesktop()
	{
		string kept = OnDesktop;
		OnDesktop = null;
		if (_003Cdesktop_003EP == null)
		{
			return;
		}
		OwnWallpaperSet own;
		long now;
		try
		{
			own = LastSet;
			now = clock();
			OnDesktop = Ours(Read(null));
			if (kept != null && kept != OnDesktop && _003Cdesktop_003EP.Monitors.Any((string m) => Ours(Read(m)) == kept))
			{
				OnDesktop = kept;
			}
		}
		catch (Exception ex)
		{
			Log.Warn("wallpapers: desktop not read (" + ex.Message + ")");
		}
		string Read(string? monitor)
		{
			if ((object)own == null)
			{
				return _003Cdesktop_003EP.Wallpaper(monitor);
			}
			OwnWallpaperSet ownWallpaperSet = own;
			return ownWallpaperSet.Seen(_003Cdesktop_003EP.Wallpaper(monitor), monitor ?? _003Cdesktop_003EP.Monitors.FirstOrDefault(), now);
		}
	}

	private string[] Before(string? monitor)
	{
		try
		{
			List<string> list = new List<string>();
			IReadOnlyList<string> readOnlyList2;
			if (monitor != null)
			{
				IReadOnlyList<string> readOnlyList = new _003C_003Ez__ReadOnlySingleElementList<string>(monitor);
				readOnlyList2 = readOnlyList;
			}
			else
			{
				readOnlyList2 = _003Cdesktop_003EP.Monitors;
			}
			foreach (string item in readOnlyList2)
			{
				list.Add(_003Cdesktop_003EP.Wallpaper(item));
			}
			list.Add(_003Cdesktop_003EP.Recorded);
			return list.Where((string n) => !string.IsNullOrWhiteSpace(n)).Distinct<string>(StringComparer.OrdinalIgnoreCase).ToArray();
		}
		catch (Exception ex)
		{
			Log.Warn("wallpapers: the desktop before the set not read (" + ex.Message + ")");
			return Array.Empty<string>();
		}
	}

	private string? Ours(string path)
	{
		if (path.Length == 0)
		{
			return null;
		}
		string directoryName = Path.GetDirectoryName(Path.GetFullPath(path));
		if (directoryName == null || !string.Equals(directoryName.TrimEnd('\\', '/'), Path.GetFullPath(_003Cfiles_003EP.Library).TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase))
		{
			return null;
		}
		return Path.GetFileNameWithoutExtension(path);
	}

	public void Pose(string? category = null, string? selected = null, string? onDesktop = null, string? applying = null, string? problem = null, bool panelHidden = false, string? onLock = null)
	{
		Category = category;
		Selected = ((selected == null) ? null : Items.FirstOrDefault((Wallpaper w) => w.Id == selected)) ?? Shown.FirstOrDefault();
		OnDesktop = onDesktop;
		OnLock = onLock;
		Applying = applying;
		Problem = problem;
		PanelHidden = panelHidden;
		this.Changed?.Invoke();
	}

	public void PoseFailed()
	{
		State = Phase.Failed;
		Items = Array.Empty<Wallpaper>();
		Selected = null;
		this.Changed?.Invoke();
	}
}
