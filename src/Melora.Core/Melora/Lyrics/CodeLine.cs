using System.Collections.Generic;
using System.Linq;

namespace Melora.Lyrics;

public sealed class CodeLine
{
	public enum Kind
	{
		Keyword,
		Plain,
		Comment
	}

	public IReadOnlyList<string> Tokens { get; }

	public string Plain { get; }

	public IReadOnlyList<(string Text, Kind Kind)> Code { get; }

	public CodeLine(IEnumerable<LyricWord> words, int number)
	{
		List<string> list = (List<string>)(Tokens = words.Select(delegate(LyricWord word)
		{
			string text = word.Text.ToLowerInvariant();
			string text2 = text.Trim(',', '.', '!', '?', ';', ':', '"', '…', '-');
			return (text2.Length != 0) ? text2 : text;
		}).ToList());
		Plain = string.Join(' ', list);
		if (number % 5 == 3 && list.Count > 2)
		{
			Code = new _003C_003Ez__ReadOnlySingleElementList<(string, Kind)>(("// " + Plain, Kind.Comment));
		}
		else if (list.Count == 1)
		{
			Code = new _003C_003Ez__ReadOnlySingleElementList<(string, Kind)>((list[0] + "();", Kind.Plain));
		}
		else if (list.Count == 2)
		{
			Code = new _003C_003Ez__ReadOnlySingleElementList<(string, Kind)>((list[0] + "(" + list[1] + ");", Kind.Plain));
		}
		else if (Length(list[0]) <= 2)
		{
			Code = new global::_003C_003Ez__ReadOnlyArray<(string, Kind)>(new(string, Kind)[2]
			{
				(list[0], Kind.Keyword),
				("." + string.Join('.', list.Skip(1)), Kind.Plain)
			});
		}
		else
		{
			Code = new _003C_003Ez__ReadOnlySingleElementList<(string, Kind)>((string.Join('.', list), Kind.Plain));
		}
	}

	public static int Length(string s)
	{
		return WordTiming.Characters(s).Count();
	}
}
