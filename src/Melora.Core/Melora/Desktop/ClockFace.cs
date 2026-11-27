using System;
using System.Collections.Generic;

namespace Melora.Desktop;

public sealed class ClockFace
{
	private readonly Dictionary<char, FaceGlyph> glyphs = new Dictionary<char, FaceGlyph>();

	public static ClockFace Mond { get; } = MondLetters.Make();

	public double Stroke { get; }

	public double Tracking { get; }

	public string Letters { get; }

	public ClockFace(double stroke, double tracking, IEnumerable<(char Letter, double Width, FaceStroke[] Strokes)> letters)
	{
		Stroke = stroke;
		Tracking = tracking;
		foreach (var (c, width, strokes) in letters)
		{
			glyphs[c] = new FaceGlyph(c, width, strokes, FaceOutline.Of(strokes, stroke / 2.0));
		}
		Letters = string.Concat(glyphs.Keys);
	}

	public FaceGlyph? Glyph(char c)
	{
		return glyphs.GetValueOrDefault(char.ToUpperInvariant(c));
	}

	public IReadOnlyList<(char Letter, FaceGlyph? Glyph, double X, double Width)> Lay(string word, Func<char, double> other)
	{
		List<(char, FaceGlyph, double, double)> list = new List<(char, FaceGlyph, double, double)>();
		double num = 0.0;
		foreach (char c in word)
		{
			if (c == ' ')
			{
				num += Tracking;
				continue;
			}
			FaceGlyph faceGlyph = Glyph(c);
			double num2 = faceGlyph?.Width ?? other(c);
			if (list.Count > 0)
			{
				num += Tracking;
			}
			list.Add((c, faceGlyph, num, num2));
			num += num2;
		}
		return list;
	}

	public double Width(string word, Func<char, double>? other = null)
	{
		FaceGlyph value;
		IReadOnlyList<(char, FaceGlyph, double, double)> readOnlyList = Lay(word, other ?? ((Func<char, double>)((char _) => (!glyphs.TryGetValue('N', out value)) ? 0.75 : value.Width)));
		if (readOnlyList.Count != 0)
		{
			return readOnlyList[readOnlyList.Count - 1].Item3 + readOnlyList[readOnlyList.Count - 1].Item4;
		}
		return 0.0;
	}
}
