using System;
using System.Collections.Generic;

namespace Melora.Media;

public sealed record SessionListing<T>(IReadOnlyDictionary<string, T> Sessions, bool Complete, Exception? Failure) where T : class;
public static class SessionListing
{
	public static SessionListing<T> Read<T>(Func<IEnumerable<T?>?> list, Func<T, string?> id) where T : class
	{
		Dictionary<string, T> dictionary = new Dictionary<string, T>();
		bool complete = true;
		Exception ex = null;
		try
		{
			IEnumerable<T> enumerable = list();
			if (enumerable == null)
			{
				return new SessionListing<T>(dictionary, Complete: false, null);
			}
			foreach (T item in enumerable)
			{
				if (item == null)
				{
					complete = false;
					continue;
				}
				string text;
				try
				{
					text = id(item);
				}
				catch (Exception ex2)
				{
					if (ex == null)
					{
						ex = ex2;
					}
					complete = false;
					continue;
				}
				if (text == null)
				{
					complete = false;
				}
				else
				{
					dictionary.TryAdd(text, item);
				}
			}
		}
		catch (Exception ex3)
		{
			if (ex == null)
			{
				ex = ex3;
			}
			complete = false;
		}
		return new SessionListing<T>(dictionary, complete, ex);
	}
}
