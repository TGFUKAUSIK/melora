using System;
using System.Collections;
using System.Collections.Generic;

public sealed class _003C_003Ez__ReadOnlyArray<T> : IReadOnlyList<T>
{
	private readonly T[] _items;

	public _003C_003Ez__ReadOnlyArray(IEnumerable<T> items) { _items = System.Linq.Enumerable.ToArray(items); }

	public IEnumerator<T> GetEnumerator()
	{
		foreach (T item in _items) { yield return item; }
	}

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

	public int Count => _items.Length;

	public T this[int i] => _items[i];
}

public sealed class _003C_003Ez__ReadOnlyList<T> : IReadOnlyList<T>
{
	private readonly T[] _items;

	public _003C_003Ez__ReadOnlyList(IEnumerable<T> items) { _items = System.Linq.Enumerable.ToArray(items); }

	public IEnumerator<T> GetEnumerator()
	{
		foreach (T item in _items) { yield return item; }
	}

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

	public int Count => _items.Length;

	public T this[int i] => _items[i];
}

public sealed class _003C_003Ez__ReadOnlySingleElementList<T> : IReadOnlyList<T>
{
	private readonly T _item;

	public _003C_003Ez__ReadOnlySingleElementList(T item) { _item = item; }

	public IEnumerator<T> GetEnumerator()
	{
		yield return _item;
	}

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

	public int Count => 1;

	public T this[int i] { get { if (i != 0) { throw new ArgumentOutOfRangeException(nameof(i)); } return _item; } }
}
