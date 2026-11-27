using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Melora.Platform.Shell;
using Melora.Rendering;
using Windows.System;

namespace Melora.App;

internal static class LeyPictures
{
	private const int Size = 160;

	private static readonly Dictionary<string, Artwork?> made = new Dictionary<string, Artwork>(StringComparer.OrdinalIgnoreCase);

	private static readonly HashSet<string> asked = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	public static Artwork? Of(string path)
	{
		return made.GetValueOrDefault(path);
	}

	public static void Want(IReadOnlyList<string> paths, DispatcherQueue queue, Action arrived)
	{
		HashSet<string> keep = new HashSet<string>(paths, StringComparer.OrdinalIgnoreCase);
		foreach (string item in asked.Where((string p) => !keep.Contains(p)).ToList())
		{
			asked.Remove(item);
			made.Remove(item);
		}
		List<string> fresh = paths.Where(asked.Add).ToList();
		if (fresh.Count == 0)
		{
			return;
		}
		Thread thread = new Thread((ThreadStart)delegate
		{
			foreach (string path in fresh)
			{
				(int, int, byte[])? tuple = ShellFiles.Picture(path, 160);
				Artwork art;
				if (tuple.HasValue)
				{
					(int width, int height, byte[] pixels) = tuple.GetValueOrDefault();
					art = new Artwork
					{
						Key = "ley:" + path,
						Width = width,
						Height = height,
						Pixels = pixels
					};
				}
				else
				{
					art = null;
				}
				queue.TryEnqueue(delegate
				{
					Guard.Run("ley: a picture", delegate
					{
						if (asked.Contains(path))
						{
							made[path] = art;
							arrived();
						}
					});
				});
			}
		});
		thread.IsBackground = true;
		thread.Name = "Ley pictures";
		thread.SetApartmentState(ApartmentState.STA);
		thread.Start();
	}
}
