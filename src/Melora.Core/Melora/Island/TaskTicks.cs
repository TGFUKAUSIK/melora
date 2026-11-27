using System;
using System.Collections.Generic;
using System.Linq;
using Melora.Settings;

namespace Melora.Island;

public static class TaskTicks
{
	public static readonly TimeSpan Linger = TimeSpan.FromSeconds(3L);

	public static IReadOnlySet<string> Ticked(IEnumerable<IslandTaskItem> tasks)
	{
		return (from t in tasks
			where t.Ticked.HasValue
			select t.Id).ToHashSet();
	}

	public static List<IslandTaskItem> Toggle(IEnumerable<IslandTaskItem> tasks, string id, DateTimeOffset now)
	{
		return tasks.Select((IslandTaskItem t) => (!(t.Id != id)) ? new IslandTaskItem
		{
			Id = t.Id,
			Title = t.Title,
			Ticked = ((!t.Ticked.HasValue) ? new DateTimeOffset?(now) : ((DateTimeOffset?)null))
		} : t).ToList();
	}

	public static IReadOnlyList<string> Due(IEnumerable<IslandTaskItem> tasks, DateTimeOffset now)
	{
		return (from t in tasks.Where(delegate(IslandTaskItem t)
			{
				DateTimeOffset? ticked = t.Ticked;
				if (ticked.HasValue)
				{
					DateTimeOffset valueOrDefault = ticked.GetValueOrDefault();
					if (!(now >= valueOrDefault + Linger))
					{
						return now < valueOrDefault;
					}
					return true;
				}
				return false;
			})
			select t.Id).ToList();
	}

	public static TimeSpan? Wait(IEnumerable<IslandTaskItem> tasks, DateTimeOffset now)
	{
		TimeSpan? timeSpan = null;
		foreach (IslandTaskItem task in tasks)
		{
			DateTimeOffset? ticked = task.Ticked;
			if (!ticked.HasValue)
			{
				continue;
			}
			DateTimeOffset valueOrDefault = ticked.GetValueOrDefault();
			TimeSpan timeSpan2 = ((now < valueOrDefault) ? TimeSpan.Zero : (valueOrDefault + Linger - now));
			if (timeSpan2 < TimeSpan.Zero)
			{
				timeSpan2 = TimeSpan.Zero;
			}
			if (timeSpan.HasValue)
			{
				TimeSpan value = timeSpan2;
				TimeSpan? timeSpan3 = timeSpan;
				if (!(value < timeSpan3))
				{
					continue;
				}
			}
			timeSpan = timeSpan2;
		}
		return timeSpan;
	}

	public static List<IslandTaskItem> Without(IEnumerable<IslandTaskItem> tasks, IReadOnlyCollection<string> ids)
	{
		return tasks.Where((IslandTaskItem t) => !t.Ticked.HasValue || !ids.Contains(t.Id)).ToList();
	}

	public static List<IslandTaskItem> Unticked(IEnumerable<IslandTaskItem> tasks)
	{
		return tasks.Where((IslandTaskItem t) => !t.Ticked.HasValue).ToList();
	}
}
