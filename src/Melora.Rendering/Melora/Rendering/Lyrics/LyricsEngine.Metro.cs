using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Melora.Lyrics;

namespace Melora.Rendering.Lyrics;

// Metro's transit-map look: routes, stations, trains and a camera that
// follows the sung line, with weighted labels and optical spacing.
public sealed partial class LyricsEngine
{
	private enum MetroShape
	{
		Bar,
		Slope,
		Drop
	}

	private sealed class MetroPiece
	{
		public bool Arc;

		public Vector2 A;

		public Vector2 B;

		public Vector2 C;

		public float R;

		public float A0;

		public float Sweep;

		public float S0;

		public float Len;

		public Vector2 Point(float along)
		{
			if (!Arc)
			{
				return A + (B - A) * (along / Len);
			}
			float x = A0 + Sweep * along / Len;
			return C + R * new Vector2(MathF.Cos(x), MathF.Sin(x));
		}

		public Vector2 Tangent(float along)
		{
			if (!Arc)
			{
				return Vector2.Normalize(B - A);
			}
			float x = A0 + Sweep * along / Len;
			Vector2 vector = new Vector2(0f - MathF.Sin(x), MathF.Cos(x));
			if (!(Sweep >= 0f))
			{
				return -vector;
			}
			return vector;
		}
	}

	private sealed class MetroRoute
	{
		public int First;

		public int End;

		public MetroShape Shape;

		public int Side;

		public readonly List<MetroPiece> Pieces = new List<MetroPiece>();

		public float Length;

		public float[] S = Array.Empty<float>();

		public Vector2[] At = Array.Empty<Vector2>();

		public string[] Text = Array.Empty<string>();

		public float[] Regular = Array.Empty<float>();

		public float[] Bold = Array.Empty<float>();

		public float[] Scale = Array.Empty<float>();

		public Vector2 Min;

		public Vector2 Max;

		public int LastShot;

		public Vector2 LastMin;

		public Vector2 LastMax;
	}

	private readonly record struct MetroShot(double At, Vector2 Centre, float Zoom);

	private sealed class MetroPlan
	{
		public required IReadOnlyList<LyricWord> Words;

		public required float W;

		public required float H;

		public required float F;

		public required double Centre;

		public readonly List<(int Start, int End)> Lines = new List<(int, int)>();

		public int[] LineOf = Array.Empty<int>();

		public readonly List<MetroRoute> Routes = new List<MetroRoute>();

		public readonly List<MetroShot> Shots = new List<MetroShot>();

		public float FrameW;

		public float FrameH;

		public bool Mirror;
	}

	private sealed class MetroTry
	{
		public MetroShape Shape;

		public int Side;

		public readonly List<Vector2> Corners = new List<Vector2>();

		public Vector2[] At = Array.Empty<Vector2>();

		public Vector2 Min;

		public Vector2 Max;

		public float Zoom;

		public float Score;
	}

	private readonly record struct MetroInks(Vector3 Now, Vector3 Next, Vector3 Past, Vector3 Hollow, Vector3 Lit, Vector3 Hub, Vector3 HubPast, float Glow, float Shadow, bool OnWhite, float Hue, float Sat)
	{
		private static readonly float[] Turns = new float[3] { 0f, 0.4f, 0.73f };

		public Vector3 Route(int r)
		{
			double h = Hue + Turns[r % Turns.Length];
			if (!OnWhite)
			{
				return Rgb(Ink.FromHsv(h, Math.Clamp(Sat, 0.5, 0.8), 0.95).Lowered(0.5).Lifted(0.3));
			}
			return Rgb(Ink.FromHsv(h, Math.Clamp((double)Sat * 1.05, 0.62, 0.9), 0.74).Lowered(0.36));
		}

		public Vector3 Passed(int r)
		{
			if (!OnWhite)
			{
				return Mix(Route(r), new Vector3(0.25f, 0.25f, 0.27f), 0.78f);
			}
			return Mix(Route(r), new Vector3(0.83f, 0.83f, 0.85f), 0.62f);
		}
	}

	private readonly List<MetroPlan> metroPlans = new List<MetroPlan>();

	private readonly List<(int Route, int Station, float Alpha, float Appear)> metroNames = new List<(int, int, float, float)>(64);

	private static float MetroFont(float w, float h)
	{
		return MathF.Max(MathF.Min(h * 0.06f, w * 0.05f), 6f);
	}

	private static bool MetroRightToLeft(string text)
	{
		return text.Any(delegate(char c)
		{
			if (c >= '\ufb1d')
			{
				if (c >= '\ufe70')
				{
					if (c <= '\ufeff')
					{
						return true;
					}
				}
				else if (c <= '\ufdff')
				{
					return true;
				}
			}
			else if (c >= '\u0590' && c <= '\u08ff')
			{
				return true;
			}
			return false;
		});
	}

	private MetroPlan MetroPlanFor(IReadOnlyList<LyricWord> words, float w, float h, double centre)
	{
		foreach (MetroPlan metroPlan2 in metroPlans)
		{
			if (metroPlan2.Words == words && metroPlan2.W == w && metroPlan2.H == h && metroPlan2.Centre == centre)
			{
				return metroPlan2;
			}
		}
		float num = MetroFont(w, h);
		MetroPlan metroPlan = new MetroPlan
		{
			Words = words,
			W = w,
			H = h,
			F = num,
			Centre = centre,
			FrameW = w * 0.84f / num,
			FrameH = h * 0.6f / num
		};
		metroPlan.LineOf = new int[words.Count];
		int num2 = 0;
		for (int i = 0; i < words.Count; i++)
		{
			if (i == 0 || words[i].Line != words[i - 1].Line)
			{
				metroPlan.Lines.Add((i, i + 1));
			}
			else
			{
				List<(int Start, int End)> lines = metroPlan.Lines;
				int index = lines.Count - 1;
				List<(int Start, int End)> lines2 = metroPlan.Lines;
				lines[index] = (lines2[lines2.Count - 1].Start, i + 1);
			}
			metroPlan.LineOf[i] = metroPlan.Lines.Count - 1;
			if (MetroRightToLeft(words[i].Text))
			{
				num2++;
			}
		}
		metroPlan.Mirror = num2 * 2 > words.Count;
		metroPlans.Add(metroPlan);
		if (metroPlans.Count > 3)
		{
			metroPlans.RemoveAt(0);
		}
		return metroPlan;
	}

	private static string MetroText(string raw)
	{
		string text = raw.TrimEnd(',', '.', ';', ':');
		if (text.Length == 0 || !text.Any(char.IsLetterOrDigit))
		{
			text = raw;
		}
		if (text.Length > 0 && char.IsLower(text[0]))
		{
			text = char.ToUpperInvariant(text[0]) + text.Substring(1);
		}
		return text;
	}

	private void MetroEnsure(MetroPlan plan, int r)
	{
		r = Math.Min(r, plan.Lines.Count - 1);
		while (plan.Routes.Count <= r)
		{
			MetroBuild(plan, plan.Routes.Count);
		}
	}

	private void MetroBuild(MetroPlan plan, int r)
	{
		(int Start, int End) tuple = plan.Lines[r];
		int item = tuple.Start;
		int item2 = tuple.End;
		int n = item2 - item;
		IReadOnlyList<LyricWord> words = plan.Words;
		MetroRoute route = new MetroRoute
		{
			First = item,
			End = item2
		};
		route.Text = new string[n];
		route.Regular = new float[n];
		route.Bold = new float[n];
		route.Scale = new float[n];
		float num = plan.FrameW * 0.6f;
		for (int i = 0; i < n; i++)
		{
			string text = MetroText(words[item + i].Text);
			route.Text[i] = text;
			route.Regular[i] = UnitWidth(text, Face.W500);
			route.Bold[i] = UnitWidth(text, Face.W800);
			route.Scale[i] = MathF.Min(1f, num / MathF.Max(route.Bold[i] * 1.16f, 0.01f));
		}
		MetroRoute metroRoute = ((r > 0) ? plan.Routes[r - 1] : null);
		Vector2 start = ((metroRoute != null) ? metroRoute.At[^1] : Vector2.Zero);
		int prevSide = metroRoute?.Side ?? (-1);
		float before = ((metroRoute == null) ? 0f : (metroRoute.Bold[^1] * 1.16f * metroRoute.Scale[^1]));
		float tangent45 = 1.15f * MathF.Tan((float)Math.PI / 8f);
		int line = words[item].Line;
		List<MetroTry> tries = new List<MetroTry>();
		Bar(0);
		if (prevSide == 0)
		{
			Bar(1);
		}
		Down(MetroShape.Slope);
		Down(MetroShape.Drop);
		bool flag = plan.H > plan.W * 1.05f;
		foreach (MetroTry item10 in tries)
		{
			Vector2 min = new Vector2(float.MaxValue);
			Vector2 max = new Vector2(float.MinValue);
			foreach (Vector2 corner in item10.Corners)
			{
				Take(corner - new Vector2(0.4f), corner + new Vector2(0.4f));
			}
			for (int j = 0; j < n; j++)
			{
				var (a, b) = MetroNameBox(item10.At[j], item10.Side, Big(j), 1.16f * route.Scale[j]);
				Take(a, b);
			}
			item10.Min = min;
			item10.Max = max;
			Vector2 vector = max - min;
			item10.Zoom = MathF.Min(1f, MathF.Min(plan.FrameW / vector.X, plan.FrameH / vector.Y));
			float num2 = ((item10.Zoom < 1f) ? ((1f - item10.Zoom) * 4f + (float)((item10.Zoom < 0.8f) ? 3 : 0)) : 0f);
			if (!flag)
			{
				num2 += MathF.Max(MathF.Abs(item10.At[^1].Y) - 6f, 0f) * 0.06f;
			}
			float num3 = num2;
			num2 = num3 + item10.Shape switch
			{
				MetroShape.Bar => flag ? 0.6f : 0f, 
				MetroShape.Slope => 0.22f, 
				_ => flag ? 0.05f : 0.75f, 
			};
			if (metroRoute != null && metroRoute.Shape == item10.Shape)
			{
				num2 += 0.35f;
			}
			num2 += Seeded(line, 91 + (int)item10.Shape * 7 + item10.Corners.Count) * 0.5f;
			item10.Score = num2;
			void Take(Vector2 value, Vector2 value2)
			{
				min = Vector2.Min(min, value);
				max = Vector2.Max(max, value2);
			}
		}
		MetroTry metroTry = tries.MinBy((MetroTry t) => t.Score);
		route.Shape = metroTry.Shape;
		route.Side = metroTry.Side;
		route.At = metroTry.At;
		route.Min = metroTry.Min;
		route.Max = metroTry.Max;
		MetroPieces(route, metroTry.Corners);
		route.S = new float[n];
		for (int num4 = 0; num4 < n; num4++)
		{
			route.S[num4] = route.Length - Vector2.Distance(route.At[num4], route.At[^1]);
		}
		plan.Routes.Add(route);
		float num5 = MathF.Max(metroTry.Zoom, 0.8f);
		float fw;
		float fh;
		if (metroTry.Zoom >= 0.8f)
		{
			plan.Shots.Add(new MetroShot((r == 0) ? double.NegativeInfinity : MetroShotTime(plan, item), (metroTry.Min + metroTry.Max) / 2f, num5));
			MetroRoute metroRoute2 = route;
			MetroRoute metroRoute3 = route;
			Vector2 min2 = metroTry.Min;
			Vector2 max2 = metroTry.Max;
			metroRoute2.LastMin = min2;
			metroRoute3.LastMax = max2;
		}
		else
		{
			fw = plan.FrameW / num5;
			fh = plan.FrameH / num5;
			int num6 = 0;
			while (true)
			{
				int num7;
				for (num7 = Math.Min(num6 + 1, n - 1); num7 + 1 < n && Fits(num6, num7 + 1); num7++)
				{
				}
				(Vector2 Min, Vector2 Max) tuple3 = Part(num6, num7);
				Vector2 item3 = tuple3.Min;
				Vector2 item4 = tuple3.Max;
				double at = ((num6 != 0) ? MetroShotTime(plan, item + num6 + 1) : ((r == 0) ? double.NegativeInfinity : MetroShotTime(plan, item)));
				plan.Shots.Add(new MetroShot(at, (item3 + item4) / 2f, num5));
				MetroRoute metroRoute4 = route;
				MetroRoute metroRoute3 = route;
				Vector2 max2 = item3;
				Vector2 min2 = item4;
				metroRoute4.LastMin = max2;
				metroRoute3.LastMax = min2;
				if (num7 >= n - 1)
				{
					break;
				}
				num6 = Math.Max(num7 - 1, num6 + 1);
			}
		}
		route.LastShot = plan.Shots.Count - 1;
		if (metroRoute != null)
		{
			MetroShot metroShot = plan.Shots[metroRoute.LastShot];
			(Vector2 Min, Vector2 Max) tuple4 = MetroNameBox(route.At[0], route.Side, Big(0), 1.16f * route.Scale[0]);
			Vector2 item5 = tuple4.Min;
			Vector2 item6 = tuple4.Max;
			Vector2 vector2 = Vector2.Min(metroRoute.LastMin, Vector2.Min(item5, route.At[0] - new Vector2(0.5f)));
			Vector2 vector3 = Vector2.Max(metroRoute.LastMax, Vector2.Max(item6, route.At[0] + new Vector2(0.5f)));
			if (vector3.X - vector2.X <= plan.FrameW / metroShot.Zoom && vector3.Y - vector2.Y <= plan.FrameH / metroShot.Zoom)
			{
				plan.Shots[metroRoute.LastShot] = metroShot with
				{
					Centre = (vector2 + vector3) / 2f
				};
			}
		}
		void Bar(int how)
		{
			MetroTry metroTry2 = new MetroTry
			{
				Shape = MetroShape.Bar,
				Side = 0
			};
			metroTry2.Corners.Add(start);
			float num8;
			float y;
			if (prevSide < 0)
			{
				num8 = start.X + 1.8f;
				y = start.Y;
			}
			else if (prevSide == 0 && how == 0)
			{
				float num9 = 2f + 1.3f * Seeded(line, 17) + MathF.Min(MathF.Max(start.Y - 3f, 0f), 3f);
				Vector2 item7 = start + new Vector2(num9, 0f - num9);
				metroTry2.Corners.Add(item7);
				num8 = item7.X + MathF.Max(tangent45 + 0.85f, Big(0) / 2f + 0.1f);
				y = item7.Y;
			}
			else if (prevSide == 0)
			{
				float num10 = 2f + 1.3f * Seeded(line, 18);
				Vector2 vector4 = start + new Vector2(MathF.Max(before / 2f + 0.45f, tangent45 + 0.9f), 0f);
				Vector2 item8 = vector4 + new Vector2(num10, num10);
				metroTry2.Corners.Add(vector4);
				metroTry2.Corners.Add(item8);
				num8 = item8.X + tangent45 + 0.85f;
				y = item8.Y;
			}
			else
			{
				Vector2 item9 = start + new Vector2(0f, MathF.Max(1.55f, 1.55f));
				metroTry2.Corners.Add(item9);
				num8 = item9.X + MathF.Max(2f, Big(0) / 2f - 0.2f);
				y = item9.Y;
			}
			metroTry2.At = new Vector2[n];
			float num11 = num8;
			for (int k = 0; k < n; k++)
			{
				if (k > 0)
				{
					num11 += MathF.Max(MathF.Max(Big(k - 1) + Small(k), Small(k - 1) + Big(k)) / 2f + 0.6f, 1.9f);
				}
				metroTry2.At[k] = new Vector2(num11, y);
			}
			metroTry2.Corners.Add(metroTry2.At[^1]);
			tries.Add(metroTry2);
		}
		float Big(int num8)
		{
			return route.Bold[num8] * 1.16f * route.Scale[num8];
		}
		void Down(MetroShape shape)
		{
			MetroTry metroTry2 = new MetroTry
			{
				Shape = shape,
				Side = 1
			};
			Vector2 vector4 = ((shape == MetroShape.Slope) ? new Vector2(1f, 1f) : new Vector2(0f, 1f));
			metroTry2.Corners.Add(start);
			Vector2 vector5;
			if (prevSide < 0)
			{
				vector5 = start + vector4 * ((shape == MetroShape.Slope) ? (1.8f / MathF.Sqrt(2f)) : 1.8f);
			}
			else if (prevSide == 0)
			{
				float num8 = ((shape == MetroShape.Slope) ? tangent45 : 1.15f);
				Vector2 vector6 = start + new Vector2(MathF.Max(before / 2f + ((shape == MetroShape.Slope) ? 0.4f : 0.75f), num8 + 0.5f), 0f);
				metroTry2.Corners.Add(vector6);
				vector5 = vector6 + vector4 * ((shape == MetroShape.Slope) ? 0.95f : 2.05f);
			}
			else if (shape == MetroShape.Slope)
			{
				Vector2 vector7 = start + new Vector2(0f, 0.9f);
				metroTry2.Corners.Add(vector7);
				vector5 = vector7 + vector4 * MathF.Max(0.95f, 0.72f);
			}
			else
			{
				vector5 = start + vector4 * 1.62f;
			}
			metroTry2.At = new Vector2[n];
			for (int k = 0; k < n; k++)
			{
				metroTry2.At[k] = vector5 + vector4 * ((float)k * 1.62f);
			}
			metroTry2.Corners.Add(metroTry2.At[^1]);
			tries.Add(metroTry2);
		}
		bool Fits(int a2, int b2)
		{
			var (vector4, vector5) = Part(a2, b2);
			if (vector5.X - vector4.X <= fw)
			{
				return vector5.Y - vector4.Y <= fh;
			}
			return false;
		}
		(Vector2 Min, Vector2 Max) Part(int num8, int num9)
		{
			Vector2 vector4 = new Vector2(float.MaxValue);
			Vector2 vector5 = new Vector2(float.MinValue);
			if (num8 == 0)
			{
				vector4 = Vector2.Min(vector4, start - new Vector2(0.4f));
				vector5 = Vector2.Max(vector5, start + new Vector2(0.4f));
			}
			for (int k = num8; k <= num9; k++)
			{
				(Vector2 Min, Vector2 Max) tuple5 = MetroNameBox(route.At[k], route.Side, Big(k), 1.16f * route.Scale[k]);
				Vector2 item7 = tuple5.Min;
				Vector2 item8 = tuple5.Max;
				vector4 = Vector2.Min(vector4, Vector2.Min(item7, route.At[k] - new Vector2(0.5f)));
				vector5 = Vector2.Max(vector5, Vector2.Max(item8, route.At[k] + new Vector2(0.5f)));
			}
			return (Min: vector4, Max: vector5);
		}
		float Small(int num8)
		{
			return route.Regular[num8] * route.Scale[num8];
		}
	}

	private static (Vector2 Min, Vector2 Max) MetroNameBox(Vector2 at, int side, float wide, float size)
	{
		if (side != 0)
		{
			return (Min: new Vector2(at.X + 0.74f, at.Y - 0.62f * size), Max: new Vector2(at.X + 0.74f + wide, at.Y + 0.62f * size));
		}
		return (Min: new Vector2(at.X - wide / 2f, at.Y + 0.66f - 0.1f * size), Max: new Vector2(at.X + wide / 2f, at.Y + 0.66f + 0.98f * size));
	}

	private static Vector2 MetroNameAt(Vector2 at, int side, float width, float size)
	{
		if (side != 0)
		{
			return new Vector2(at.X + 0.74f + width * size / 2f, at.Y - 0.035f * size);
		}
		return new Vector2(at.X, at.Y + 0.66f + 0.3635f * size);
	}

	private static void MetroPieces(MetroRoute route, List<Vector2> corners)
	{
		float s = 0f;
		Vector2 vector = corners[0];
		for (int i = 1; i < corners.Count; i++)
		{
			Vector2 vector2 = corners[i];
			if (i == corners.Count - 1)
			{
				Straight(vector, vector2);
				break;
			}
			Vector2 vector3 = Vector2.Normalize(vector2 - corners[i - 1]);
			Vector2 vector4 = Vector2.Normalize(corners[i + 1] - vector2);
			float num = MathF.Acos(Math.Clamp(Vector2.Dot(vector3, vector4), -1f, 1f));
			if (!(num < 0.01f))
			{
				float num2 = MathF.Min(Vector2.Distance(vector, vector2), Vector2.Distance(vector2, corners[i + 1]) * 0.5f);
				float num3 = MathF.Tan(num / 2f);
				float num4 = MathF.Min(1.15f * num3, num2 * 0.9f);
				float num5 = num4 / num3;
				Vector2 vector5 = vector2 - vector3 * num4;
				Vector2 vector6 = vector2 + vector4 * num4;
				Straight(vector, vector5);
				float num6 = vector3.X * vector4.Y - vector3.Y * vector4.X;
				Vector2 vector7 = ((num6 > 0f) ? new Vector2(0f - vector3.Y, vector3.X) : new Vector2(vector3.Y, 0f - vector3.X));
				Vector2 c = vector5 + vector7 * num5;
				route.Pieces.Add(new MetroPiece
				{
					Arc = true,
					A = vector5,
					B = vector6,
					C = c,
					R = num5,
					A0 = MathF.Atan2(vector5.Y - c.Y, vector5.X - c.X),
					Sweep = (float)((num6 > 0f) ? 1 : (-1)) * num,
					S0 = s,
					Len = num5 * num
				});
				s += num5 * num;
				vector = vector6;
			}
		}
		route.Length = s;
		void Straight(Vector2 p, Vector2 q)
		{
			float num7 = Vector2.Distance(p, q);
			if (!(num7 < 0.0001f))
			{
				route.Pieces.Add(new MetroPiece
				{
					A = p,
					B = q,
					S0 = s,
					Len = num7
				});
				s += num7;
			}
		}
	}

	private static Vector2 MetroPoint(MetroRoute route, float s, out Vector2 tangent)
	{
		List<MetroPiece> pieces = route.Pieces;
		int num = pieces.Count - 1;
		while (num > 0 && pieces[num].S0 > s)
		{
			num--;
		}
		MetroPiece metroPiece = pieces[num];
		float along = Math.Clamp(s - metroPiece.S0, 0f, metroPiece.Len);
		tangent = metroPiece.Tangent(along);
		return metroPiece.Point(along);
	}

	private static double MetroTravel(MetroPlan plan, int i)
	{
		IReadOnlyList<LyricWord> words = plan.Words;
		MetroRoute metroRoute = plan.Routes[plan.LineOf[i]];
		int num = i - metroRoute.First;
		float num2 = MathF.Max(metroRoute.S[num] - ((num == 0) ? 0f : metroRoute.S[num - 1]), 0.1f);
		double val = ((i == 0) ? 0.72 : ((num == 0) ? 0.6 : 0.42)) * Math.Clamp(Math.Sqrt((double)num2 / 3.2), 0.8, 1.3);
		double num3 = ((i > 0) ? (words[i].Start - words[i - 1].Start) : double.PositiveInfinity);
		return Math.Max(Math.Min(val, Math.Max(num3 * 0.62, Math.Min(0.14, num3))), 0.001);
	}

	private static double MetroDepart(MetroPlan plan, int i)
	{
		return plan.Words[i].Start - MetroTravel(plan, i);
	}

	private static double MetroShotTime(MetroPlan plan, int i)
	{
		IReadOnlyList<LyricWord> words = plan.Words;
		double num = MetroDepart(plan, i) - 0.06;
		if (i > 0 && words[i].Start - words[i - 1].End > 1.8)
		{
			num = Math.Min(num, words[i - 1].End + 1.05);
		}
		return num;
	}

	private static (double Start, double Length) MetroReveal(MetroPlan plan, int r)
	{
		MetroRoute metroRoute = plan.Routes[r];
		double num = Math.Clamp(0.35 + (double)(metroRoute.Length / 30f), 0.6, 1.3);
		double start = plan.Words[metroRoute.First].Start;
		if (r == 0)
		{
			return (Start: start - 1.05, Length: Math.Min(num, 0.85));
		}
		return (Start: Math.Min(plan.Words[plan.Routes[r - 1].First].Start + 0.35, MetroShotTime(plan, metroRoute.First) - 0.6 * num), Length: num);
	}

	private static float MetroCut(MetroPlan plan, int r, double t)
	{
		(double Start, double Length) tuple = MetroReveal(plan, r);
		double item = tuple.Start;
		double item2 = tuple.Length;
		float num = MetroClamp((float)((t - item) / item2));
		return (1f - (1f - num) * (1f - num) * (1f - num)) * (plan.Routes[r].Length + 1.4f);
	}

	private static float MetroShown(IReadOnlyList<LyricWord> words, int j, double t)
	{
		if (j < 0)
		{
			return 1f;
		}
		float num = 1f;
		if (j + 1 >= words.Count || words[j + 1].Start - words[j].End > 1.8)
		{
			num = 1f - MetroEase(MetroClamp((float)((t - words[j].End - 0.7) / 0.35)));
		}
		if (j + 1 < words.Count && words[j + 1].Start - words[j].End > 1.8)
		{
			num = MathF.Max(num, MetroEase(MetroClamp((float)((t - (words[j + 1].Start - 1.0)) / 0.35))));
		}
		return num;
	}

	private static float MetroStep01(double u)
	{
		if (u <= 0.0)
		{
			return 0f;
		}
		double num = u * 8.5;
		if (num >= 12.0)
		{
			return 1f;
		}
		return (float)(S(num) / S(12.0));
		static double S(double x)
		{
			return 1.0 - (1.0 + x + x * x / 2.0) * Math.Exp(0.0 - x);
		}
	}

	private static float MetroPace(double u)
	{
		if (u <= 0.0)
		{
			return 0f;
		}
		double num = u * 8.5;
		if (num >= 12.0)
		{
			return 0f;
		}
		return (float)(num * num / 4.0 * Math.Exp(2.0 - num));
	}

	private static (Vector2 Centre, float Zoom) MetroCamera(MetroPlan plan, double t)
	{
		List<MetroShot> shots = plan.Shots;
		int num = shots.Count - 1;
		while (num > 0 && shots[num].At > t)
		{
			num--;
		}
		int num2 = num;
		while (num2 > 0 && t - shots[num2].At < 1.411764705882353)
		{
			num2--;
		}
		Vector2 centre = shots[num2].Centre;
		float num3 = MathF.Log(shots[num2].Zoom);
		float num4 = 0f;
		for (int i = num2 + 1; i <= num; i++)
		{
			double u = t - shots[i].At;
			float num5 = MetroStep01(u);
			Vector2 vector = shots[i].Centre - shots[i - 1].Centre;
			centre += vector * num5;
			num3 += (MathF.Log(shots[i].Zoom) - MathF.Log(shots[i - 1].Zoom)) * num5;
			num4 += MathF.Min(vector.Length() / plan.FrameW, 1.5f) * 0.07f * MetroPace(u);
		}
		return (Centre: centre, Zoom: MathF.Exp(num3) / (1f + num4));
	}

	private static float MetroMiddle(MetroPlan plan)
	{
		return Math.Clamp(plan.H * (float)plan.Centre, plan.H * 0.37f, plan.H * 0.63f);
	}

	private static MetroInks MetroInksFor(LyricsScene scene)
	{
		bool onWhite = scene.Backdrop == LyricsBackdrop.White;
		bool plain = scene.Inks.Now == scene.Inks.Past;
		(double H, double S, double V) hsv = scene.Inks.Now.Hsv;
		double item = hsv.H;
		double item2 = hsv.S;
		double item3 = hsv.V;
		CoverPalette coverPalette = LyricsScene.Palette(scene.Artwork);
		(double H, double S, double V) hsv2 = coverPalette.Accent.Hsv;
		double item4 = hsv2.H;
		double item5 = hsv2.S;
		float hue = (float)((plain && item2 > 0.25 && item3 > 0.2) ? item : item4);
		float sat = (float)((plain && item2 > 0.25 && item3 > 0.2) ? item2 : (coverPalette.Colourful ? item5 : 0.42));
		return new MetroInks(Rgb(scene.Inks.Now), Rgb(scene.Inks.Next), Rgb(scene.Inks.Past), onWhite ? Vector3.One : new Vector3(0.055f, 0.055f, 0.065f), onWhite ? new Vector3(0.06f, 0.06f, 0.08f) : Vector3.One, onWhite ? new Vector3(0.1f, 0.1f, 0.12f) : new Vector3(0.93f, 0.93f, 0.95f), onWhite ? new Vector3(0.66f, 0.66f, 0.68f) : new Vector3(0.36f, 0.36f, 0.39f), onWhite ? 0f : 0.8f, WordShadow(scene.Backdrop), onWhite, hue, sat);
	}

	private static float WordShadow(LyricsBackdrop backdrop)
	{
		return backdrop switch
		{
			LyricsBackdrop.Black or LyricsBackdrop.White => 0f, 
			_ => 0.5f, 
		};
	}

	private static float MetroClamp(float x)
	{
		if (!(x < 0f))
		{
			if (!(x > 1f))
			{
				if (!float.IsNaN(x))
				{
					return x;
				}
				return 0f;
			}
			return 1f;
		}
		return 0f;
	}

	private static float MetroEase(float u)
	{
		u = MetroClamp(u);
		return u * u * u * (u * (u * 6f - 15f) + 10f);
	}

	private static float MetroOut(float u)
	{
		u = MetroClamp(u);
		float num = 1f - u;
		return 1f - num * num * num;
	}

	private static float MetroBack(float u, float s = 1.6f)
	{
		u = MetroClamp(u);
		float num = u - 1f;
		return 1f + (s + 1f) * num * num * num + s * num * num;
	}

	private List<Draw> Metro(LyricsScene scene, float w, float h)
	{
		List<Draw> output = new List<Draw>();
		IReadOnlyList<LyricWord> words = scene.Words;
		if (words.Count == 0)
		{
			return output;
		}
		MetroPlan plan = MetroPlanFor(words, w, h, scene.Centre);
		double position = scene.Position;
		int index = new WordClock(words, position).Index;
		int count = words.Count;
		int num = index;
		if (index + 1 < count)
		{
			MetroEnsure(plan, plan.LineOf[index + 1]);
			if (position >= MetroDepart(plan, index + 1))
			{
				num = index + 1;
			}
		}
		MetroEnsure(plan, ((num >= 0) ? plan.LineOf[num] : 0) + 1);
		while (plan.Routes.Count < plan.Lines.Count)
		{
			List<MetroShot> shots = plan.Shots;
			if (!(shots[shots.Count - 1].At <= position))
			{
				break;
			}
			MetroBuild(plan, plan.Routes.Count);
		}
		int num2 = 0;
		for (int num3 = plan.Routes.Count - 1; num3 > 0; num3--)
		{
			if (MetroShotTime(plan, plan.Routes[num3].First) <= position)
			{
				num2 = num3;
				break;
			}
		}
		MetroEnsure(plan, num2 + 1);
		int count2 = plan.Routes.Count;
		float num4 = MetroShown(words, index, position);
		if (!(num4 > 0.002f))
		{
			return output;
		}
		MetroInks metroInks = MetroInksFor(scene);
		(Vector2, float) tuple = MetroCamera(plan, position);
		Vector2 cam = tuple.Item1;
		float item = tuple.Item2;
		Vector2 middle = new Vector2(w / 2f, MetroMiddle(plan));
		Vector2 flip = (plan.Mirror ? new Vector2(-1f, 1f) : Vector2.One);
		float unit = plan.F * item;
		float num5 = ((num2 == 0) ? 1f : MetroEase((float)((position - MetroShotTime(plan, plan.Routes[num2].First)) / 0.55)));
		float num6 = 1f;
		int onRoute;
		float num7 = (float)TrainAt(position, out onRoute);
		if (num < 0 || num == index)
		{
			num6 = 0f;
		}
		else if (num == 0 && index < 0)
		{
			num6 = MetroClamp((float)((position - MetroDepart(plan, 0)) / 0.25));
		}
		float shadow = metroInks.Shadow;
		float num8 = 0.17f * unit;
		float num9 = ((shadow > 0f) ? (num8 * 2.6f + 6f) : 2f);
		int num10 = Math.Max(num2 - 2, 0);
		int num11 = Math.Min(num2 + 1, count2 - 1);
		Span<float> span = stackalloc float[4];
		for (int i = num10; i <= num11; i++)
		{
			MetroRoute metroRoute = plan.Routes[i];
			float num12 = MetroCut(plan, i, position);
			span[i - num10] = num12;
			float num13 = num4 * ((i == num2 - 2) ? (1f - num5) : 1f);
			if (!(num13 > 0.002f) || num12 <= 0f)
			{
				continue;
			}
			float num14 = ((i < num2) ? (metroRoute.Length + 10f) : ((i > num2) ? (-10f) : ((i == onRoute) ? num7 : 0f)));
			Vector3 vector = metroInks.Route(i);
			Vector3 barInk = metroInks.Passed(i);
			foreach (MetroPiece piece in metroRoute.Pieces)
			{
				if (piece.S0 > num12 + 0.17f)
				{
					break;
				}
				Vector4 fx = new Vector4(piece.S0 * unit, piece.Len * unit, num12 * unit, num14 * unit);
				Draw item2;
				if (!piece.Arc)
				{
					Vector2 vector2 = Screen(piece.A);
					Vector2 vector3 = Screen(piece.B);
					Vector2 centre = (vector2 + vector3) / 2f;
					float num15 = piece.Len * unit;
					if (!OnScreen(centre, num15 / 2f + num8 + num9))
					{
						continue;
					}
					item2 = MetroShapeDraw(centre, new Vector2(num15 / 2f + num9, num8 + num9), MathF.Atan2(vector3.Y - vector2.Y, vector3.X - vector2.X), 1, vector, barInk, vector, 0f, num8, fx, num13, shadow);
				}
				else
				{
					Vector2 centre2 = Screen(piece.C);
					float num16 = piece.R * unit + num8 + num9;
					if (!OnScreen(centre2, num16))
					{
						continue;
					}
					item2 = MetroShapeDraw(centre2, new Vector2(num16), plan.Mirror ? ((float)Math.PI - piece.A0) : piece.A0, 2, vector, barInk, vector, piece.R * unit * (float)MathF.Sign(piece.Sweep) * (float)((!plan.Mirror) ? 1 : (-1)), num8, fx, num13, shadow);
				}
				if (i == 0)
				{
					item2.Size = 1.53f * unit;
				}
				output.Add(item2);
			}
		}
		List<(int, int, float, float)> list = metroNames;
		list.Clear();
		for (int j = num10; j <= num11; j++)
		{
			MetroRoute metroRoute2 = plan.Routes[j];
			float num17 = span[j - num10];
			float num18 = num4 * ((j == num2 - 2) ? (1f - num5) : 1f);
			if (!(num18 > 0.002f) || num17 <= 0f)
			{
				continue;
			}
			Vector3 vector4 = metroInks.Route(j);
			Vector3 a = metroInks.Passed(j);
			int num19 = metroRoute2.End - metroRoute2.First;
			float num20 = ((j + 1 < plan.Lines.Count && j + 1 < count2) ? MetroClamp(MetroCut(plan, j + 1, position) / 1.2f) : 0f);
			float num21 = ((j + 1 <= num11) ? (num4 * ((j + 1 == num2 - 2) ? (1f - num5) : 1f)) : num18);
			for (int k = 0; k < num19; k++)
			{
				float num22 = MetroClamp((num17 - metroRoute2.S[k]) / 0.9f);
				if (!(num22 > 0f))
				{
					break;
				}
				int num23 = metroRoute2.First + k;
				float num24 = 0f;
				float num25 = 0f;
				float num26 = 0f;
				if (num23 == index)
				{
					float num27 = (float)(position - words[num23].Start);
					num24 = MetroOut(num27 / 0.16f);
					num26 = MetroBack(num27 / 0.32f);
				}
				else if (num23 < index)
				{
					float num28 = ((num23 == index - 1) ? MetroEase((float)((position - words[index].Start) / 0.24)) : 1f);
					num24 = 1f - num28;
					num26 = 1f - num28;
					num25 = num28;
				}
				bool flag = k == num19 - 1;
				float num29 = (flag ? num20 : 0f);
				float num30 = (0.36f + 0.109999985f * num29) * (1f + 0.2f * num26 - 0.12f * num25 * (1f - num29)) * MetroBack(num22, 2.2f);
				float num31 = 0.115f + 0.014999993f * num29;
				Vector3 ink = Mix(Mix(Mix(vector4, metroInks.Hub, num29), Mix(a, metroInks.HubPast, num29), num25), metroInks.Lit, num24);
				Vector3 vector5 = Mix(metroInks.Hollow, Mix(a, metroInks.Hollow, num29), num25);
				float num32 = (flag ? MathF.Max(num18, num21 * num29) : num18);
				Vector2 centre3 = Screen(metroRoute2.At[k]);
				float num33 = num30 * unit;
				float num34 = 0.34f * unit;
				if (!OnScreen(centre3, num33 + num34 * 3f + 2f))
				{
					continue;
				}
				if (num24 > 0.002f && metroInks.Glow > 0f)
				{
					output.Add(MetroShapeDraw(centre3, new Vector2(num33 + num34 * 3f + 3f), 0f, 6, Mix(vector4, Vector3.One, 0.3f), vector4, vector4, metroInks.Glow * num24, 0f, new Vector4(num33 * 0.9f, num34, 0f, 0f), num32, 0f));
				}
				output.Add(MetroShapeDraw(centre3, new Vector2(num33 + ((shadow > 0f) ? num33 : 0f) + 3f), 0f, 3, ink, vector5, (num23 == index) ? metroInks.Lit : Mix(vector5, metroInks.Lit, num24), 0f, 0f, new Vector4(num33, num31 * unit, num33, 0f), num32, shadow));
				if (num23 == index)
				{
					float num35 = (float)(position - words[num23].Start);
					if (num35 < 0.55f)
					{
						float num36 = num35 / 0.55f;
						float num37 = num33 * (1.1f + 1.5f * MetroOut(num36));
						float num38 = (1f - num36) * (1f - num36) * 0.6f;
						output.Add(MetroShapeDraw(centre3, new Vector2(num37 + 0.3f * unit + 3f), 0f, 4, metroInks.OnWhite ? vector4 : Mix(vector4, Vector3.One, 0.35f), vector4, vector4, 0f, 0f, new Vector4(num37, 0.035f * unit + 0.6f, 0.18f * unit, 0f), num38 * num32, 0f));
					}
				}
				float num39 = MetroClamp((num22 - 0.35f) / 0.65f);
				list.Add((j, k, num32 * num39, num39));
			}
		}
		if (num6 > 0f && onRoute >= num10 && onRoute <= num11)
		{
			MetroRoute route = plan.Routes[onRoute];
			Vector2 tangent;
			Vector2 p = MetroPoint(route, num7, out tangent);
			Vector2 vector6 = Screen(p);
			int onRoute2;
			float s = (float)TrainAt(position - 0.035, out onRoute2);
			Vector2 vector7 = vector6;
			if (onRoute2 == onRoute)
			{
				vector7 = ScreenAt(MetroCamera(plan, position - 0.035), MetroPoint(route, s, out var _));
			}
			Vector2 value = vector6 - vector7;
			float num40 = MathF.Min(value.Length(), 2.8f * unit);
			Vector2 vector8 = ((num40 > 0.5f) ? Vector2.Normalize(value) : Vector2.Normalize(tangent * flip));
			float num41 = 0.2f * unit;
			float num42 = 0.36f * unit;
			Vector2 centre4 = vector6 - vector8 * (num40 / 2f);
			if (OnScreen(centre4, num40 / 2f + num41 + num42 * 3f))
			{
				output.Add(MetroShapeDraw(centre4, new Vector2(num40 / 2f + num41 + num42 * 3f + 2f, num41 + num42 * 3f + 2f), MathF.Atan2(vector8.Y, vector8.X), 5, metroInks.Lit, Mix(metroInks.Route(onRoute), Vector3.One, 0.3f), metroInks.Lit, metroInks.Glow, 0f, new Vector4(num40 / 2f, num41, num42, 0f), num4 * num6, 0f));
			}
		}
		foreach (var item3 in list)
		{
			var (num43, i2, num44, named) = item3;
			MetroRoute route2;
			Vector3 ink2;
			float alpha;
			float px;
			Vector2 slide;
			if (num44 > 0.002f)
			{
				route2 = plan.Routes[num43];
				int num45 = route2.First + i2;
				float num46 = 0f;
				float num47 = 0f;
				float num48 = 0f;
				if (num45 == index)
				{
					float num49 = (float)(position - words[num45].Start);
					num46 = MetroOut(num49 / 0.16f);
					num48 = MetroClamp(num49 / 0.03f);
				}
				else if (num45 < index)
				{
					float num50 = ((num45 == index - 1) ? ((float)(position - words[index].Start)) : 1f);
					float num51 = MetroOut(num50 / 0.2f);
					num46 = 1f - num51;
					num47 = num51;
					num48 = 1f - MetroClamp(num50 / 0.03f);
				}
				ink2 = Mix(Mix(metroInks.Next, metroInks.Past, num47), metroInks.Now, num46);
				float num52 = 0.8f + (((shadow > 0f) ? 0.62f : 0.5f) - 0.8f) * num47;
				num52 += (1f - num52) * num46;
				float num53 = ((num43 == num2 + 1) ? 0.55f : ((num43 == num2) ? (0.55f + 0.45f * num5) : 1f));
				alpha = num44 * num52 * num53;
				if (alpha > 0.002f)
				{
					float num54 = route2.Scale[i2] * (1f + 0.15999997f * num46);
					px = plan.F * 1.16f * route2.Scale[i2];
					slide = ((route2.Side == 0) ? new Vector2(0f, -0.3f) : new Vector2(-0.3f, 0f));
					float amount = MathF.Min(1f, num48 * 2f);
					float amount2 = MathF.Min(1f, (1f - num48) * 2f);
					float num55 = route2.Regular[i2] / MathF.Max(route2.Bold[i2], 0.01f);
					Name(Face.W500, route2.Regular[i2], num54, amount2);
					Name(Face.W800, route2.Bold[i2], num54 * (num55 + (1f - num55) * num46), amount);
				}
			}
			void Name(Face face, float width, float size, float num56)
			{
				if (num56 > 0.002f)
				{
					Vector2 vector9 = Screen(MetroNameAt(route2.At[i2], route2.Side, width, size) + slide * (1f - MetroOut(named)));
					float num57 = width * size * unit;
					if (OnScreen(vector9, num57 / 2f + size * unit))
					{
						Glyph glyph = TextGlyph(route2.Text[i2], face, px);
						if (glyph != null)
						{
							output.Add(Plain(glyph, vector9, size * unit, ink2, alpha * num56, 0f, shadow));
						}
					}
				}
			}
		}
		return output;
		bool OnScreen(Vector2 vector9, float reach)
		{
			if (vector9.X + reach > -4f && vector9.X - reach < w + 4f && vector9.Y + reach > -4f)
			{
				return vector9.Y - reach < h + 4f;
			}
			return false;
		}
		Vector2 Screen(Vector2 vector9)
		{
			return middle + (vector9 - cam) * flip * unit;
		}
		Vector2 ScreenAt((Vector2 Centre, float Zoom) camera, Vector2 vector9)
		{
			return middle + (vector9 - camera.Centre) * flip * (plan.F * camera.Zoom);
		}
		double TrainAt(double at, out int reference)
		{
			int index2 = new WordClock(words, at).Index;
			if (index2 + 1 < count && at >= MetroDepart(plan, index2 + 1))
			{
				int num56 = index2 + 1;
				MetroRoute metroRoute3 = plan.Routes[plan.LineOf[num56]];
				int num57 = num56 - metroRoute3.First;
				float num58 = ((num57 == 0) ? 0f : metroRoute3.S[num57 - 1]);
				float num59 = metroRoute3.S[num57];
				double num60 = MetroTravel(plan, num56);
				float u = (float)((at - (words[num56].Start - num60)) / num60);
				reference = plan.LineOf[num56];
				return num58 + (num59 - num58) * MetroEase(u);
			}
			if (index2 < 0)
			{
				reference = 0;
				return 0.0;
			}
			MetroRoute metroRoute4 = plan.Routes[plan.LineOf[index2]];
			reference = plan.LineOf[index2];
			return metroRoute4.S[index2 - metroRoute4.First];
		}
	}

	private Draw MetroShapeDraw(Vector2 centre, Vector2 half, float angle, int mode, Vector3 ink, Vector3 barInk, Vector3 barText, float bar, float stroke, Vector4 fx, float alpha, float shadow)
	{
		return new Draw
		{
			Glyph = lineGlyph,
			Center = centre,
			Size = 0f,
			Ink = ink,
			BarInk = barInk,
			BarText = barText,
			Bar = bar,
			Alpha = alpha,
			Angle = angle,
			Stretch = half,
			Glow = mode,
			Stroke = stroke,
			Shadow = shadow,
			Effect = 18f,
			Fx = fx
		};
	}
}
