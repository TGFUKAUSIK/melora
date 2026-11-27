using System.Collections.Generic;

namespace Melora.Ipc;

public sealed class Outbox
{
	public readonly record struct Line(string Text, string? Replaceable);

	public const int Soft = 16;

	public const int Hard = 256;

	private readonly LinkedList<Line> lines = new LinkedList<Line>();

	public int Count => lines.Count;

	public int Dropped { get; private set; }

	public bool Add(Line line)
	{
		if (lines.Count >= 16)
		{
			string replaceable = line.Replaceable;
			if (replaceable != null)
			{
				LinkedListNode<Line> linkedListNode = lines.First;
				while (linkedListNode != null)
				{
					LinkedListNode<Line>? next = linkedListNode.Next;
					if (linkedListNode.Value.Replaceable == replaceable)
					{
						lines.Remove(linkedListNode);
						Dropped++;
					}
					linkedListNode = next;
				}
			}
		}
		if (lines.Count >= 256)
		{
			Dropped++;
			return false;
		}
		lines.AddLast(line);
		return true;
	}

	public bool TryTake(out Line line)
	{
		LinkedListNode<Line> first = lines.First;
		if (first == null)
		{
			line = default(Line);
			return false;
		}
		lines.RemoveFirst();
		line = first.Value;
		return true;
	}

	public int TakeDropped()
	{
		int dropped = Dropped;
		Dropped = 0;
		return dropped;
	}

	public void Clear()
	{
		lines.Clear();
		Dropped = 0;
	}
}
