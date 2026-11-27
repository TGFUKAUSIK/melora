using System;
using System.Collections.Generic;
using System.Numerics;
using Melora.Desktop;
using Melora.Island;
using Melora.Media;
using Vortice.Direct2D1;

namespace Melora.Rendering.Desktop;

public static class ScenePieces
{
	private const double CaptionMargin = 20.0;

	public const double ClearTop = 0.2;

	public const double ClearBottom = 0.15;

	public static readonly (double Ax, double Ay, double Px, double Py, double Phase, double Turn, double Start)[] Drifts = new(double, double, double, double, double, double, double)[4]
	{
		(0.06, 0.05, 71.0, 53.0, 0.0, 3.0, 0.0),
		(0.28, 0.24, 41.0, 59.0, 1.0, -5.0, 90.0),
		(0.3, 0.26, 37.0, 31.0, 2.6, 7.0, 200.0),
		(0.26, 0.3, 29.0, 43.0, 4.1, -9.0, 40.0)
	};

	private static string Song(SceneState s)
	{
		return $"{s.Track?.Title}|{s.Track?.Artist}|{s.Art?.Key}";
	}

	public static List<ScenePiece> For(SceneState s, ScenePaint paint, Func<string, string> text)
	{
		double w = s.Width;
		double h = s.Height;
		double k = s.K;
		Artwork art = s.Art;
		List<ScenePiece> list = new List<ScenePiece>();
		switch (s.Style)
		{
		case DesktopStyle.Turntable:
		{
			list.Add(Backdrop());
			double side2 = DesktopLayout.TurntableSleeve(w, h).Side;
			double m = 22.0 * k * 2.0 + 18.0 * k;
			list.Add(new ScenePiece("sleeve", side2 + 2.0 * m, side2 + 2.0 * m, new Vector2((float)(side2 / 2.0 + m), (float)(side2 / 2.0 + m)), $"sl|{k}|{art?.Key}", delegate(ID2D1DeviceContext ctx)
			{
				paint.Sleeve(ctx, side2, k, art, m);
			}));
			double num6 = 600.0 * k;
			double num7 = 470.0 * k;
			double num8 = 26.0 * k * 2.0 + 20.0 * k;
			Vector2 o = new Vector2((float)num8, (float)num8);
			Vector2 anchor = new Vector2((float)(num6 / 2.0 + num8), (float)(num7 / 2.0 + num8));
			bool playing = s.Playing;
			list.Add(new ScenePiece("deck", num6 + 2.0 * num8, num7 + 2.0 * num8, anchor, $"dk|{k}|{playing}", delegate(ID2D1DeviceContext ctx)
			{
				paint.Deck(ctx, k, o, playing);
			}));
			double pr = 200.0 * k;
			list.Add(new ScenePiece("spin", 2.0 * pr, 2.0 * pr, new Vector2((float)pr, (float)pr), $"sp|{k}|{art?.Key}", delegate(ID2D1DeviceContext ctx)
			{
				Vector2 c = new Vector2((float)pr, (float)pr);
				ScenePaint.StrobeDots(ctx, c, pr - 4.5 * k, 2.6 * k);
				ScenePaint.Label(ctx, c, k, art);
			})
			{
				Spins = true
			});
			list.Add(new ScenePiece("record", num6 + 2.0 * num8, num7 + 2.0 * num8, anchor, $"rc|{k}", delegate(ID2D1DeviceContext ctx)
			{
				paint.RecordAndPivot(ctx, k, o);
			}));
			double num9 = 90.0 * k;
			double num10 = 410.0 * k;
			double num11 = 7.0 * k * 2.0;
			Vector2 ao = new Vector2((float)num11, (float)num11);
			Vector2 anchor2 = ao + DesktopLayout.ArmPivot * (float)k;
			list.Add(new ScenePiece("arm-shadow", num9 + 2.0 * num11, num10 + 2.0 * num11, anchor2, $"as|{k}|{playing}", delegate(ID2D1DeviceContext ctx)
			{
				ScenePaint.TonearmShadow(ctx, k, ao, playing);
			}));
			list.Add(new ScenePiece("arm", num9 + 2.0 * num11, num10 + 2.0 * num11, anchor2, $"ar|{k}", delegate(ID2D1DeviceContext ctx)
			{
				ScenePaint.Tonearm(ctx, k, ao);
			}));
			break;
		}
		case DesktopStyle.Sleeve:
		{
			list.Add(Backdrop());
			(Vector2, double, double, double) tuple = DesktopLayout.SleeveScene(w, h);
			double side3 = tuple.Item2;
			double disc = tuple.Item3;
			double item = tuple.Item4;
			double num12 = 16.0 * k * 2.0 + 14.0 * k;
			Rgb vinyl = s.Palette.Vinyl;
			Vector2 dc = new Vector2((float)(disc / 2.0 + num12), (float)(disc / 2.0 + num12));
			list.Add(new ScenePiece("disc", disc + 2.0 * num12, disc + 2.0 * num12, dc, $"dc|{k}|{vinyl}", delegate(ID2D1DeviceContext ctx)
			{
				ScenePaint.Disc(ctx, dc, disc, vinyl, k);
			}));
			double lk = disc / 380.0;
			double lr = 62.0 * lk;
			list.Add(new ScenePiece("disc-label", 2.0 * lr, 2.0 * lr, new Vector2((float)lr, (float)lr), $"dl|{k}|{art?.Key}", delegate(ID2D1DeviceContext ctx)
			{
				ScenePaint.Label(ctx, new Vector2((float)lr, (float)lr), lk, art);
			})
			{
				Spins = true
			});
			double dot = 9.0 * lk;
			list.Add(new ScenePiece("disc-dot", dot, dot, new Vector2((float)(dot / 2.0), (float)(dot / 2.0)), $"dd|{k}", delegate(ID2D1DeviceContext ctx)
			{
				ScenePaint.DiscDot(ctx, new Vector2((float)(dot / 2.0), (float)(dot / 2.0)), disc);
			}));
			double m2 = 22.0 * k * 2.0 + 18.0 * k;
			list.Add(new ScenePiece("sleeve", side3 + 2.0 * m2, side3 + 2.0 * m2, new Vector2((float)(side3 / 2.0 + m2), (float)(side3 / 2.0 + m2)), $"sl|{k}|{art?.Key}", delegate(ID2D1DeviceContext ctx)
			{
				paint.Sleeve(ctx, side3, k, art, m2);
			}));
			list.Add(Caption(s, paint, item, k, centred: false));
			break;
		}
		case DesktopStyle.Aura:
		{
			list.Add(new ScenePiece("aura-base", w, h, Vector2.Zero, $"ab|{w}|{h}", delegate(ID2D1DeviceContext ctx)
			{
				ScenePaint.AuraBase(ctx, w, h);
			}));
			if (art != null)
			{
				double num3 = Math.Max(w, h);
				double[] array = new double[4]
				{
					num3 * 1.5,
					num3 * 1.15,
					num3 * 0.95,
					num3 * 0.75
				};
				for (int num4 = 0; num4 < 4; num4++)
				{
					double side = array[num4];
					bool soft = num4 > 0;
					list.Add(new ScenePiece($"aura-{num4}", side, side, new Vector2((float)(side / 2.0), (float)(side / 2.0)), $"a{num4}|{side}|{art.Key}", delegate(ID2D1DeviceContext ctx)
					{
						ScenePaint.AuraCopy(ctx, art, side, soft);
					})
					{
						Drift = num4,
						MaxPixels = 256.0
					});
				}
			}
			list.Add(new ScenePiece("aura-veil", w, h, Vector2.Zero, $"av|{w}|{h}", delegate(ID2D1DeviceContext ctx)
			{
				ScenePaint.AuraVeil(ctx, w, h);
			}));
			double big360 = 360.0 * k;
			double cm = 44.0 * k * 2.0 + 26.0 * k;
			Rgb deep = s.Palette.Deep;
			double num5 = DesktopLayout.AuraDrawScale(s.LyricsShown, s.LyricsResting);
			list.Add(new ScenePiece("cover", big360 + 2.0 * cm, big360 + 2.0 * cm, new Vector2((float)(big360 / 2.0 + cm), (float)(big360 / 2.0 + cm)), $"cv|{k}|{art?.Key}|{deep}|{num5:F4}", delegate(ID2D1DeviceContext ctx)
			{
				ScenePaint.AuraCover(ctx, big360, k, art, deep, cm);
			})
			{
				Density = num5
			});
			ScenePiece scenePiece = Caption(s, paint, 420.0 * k, k, centred: true);
			list.Add(scenePiece with
			{
				Density = num5,
				Key = $"{scenePiece.Key}|{num5:F4}"
			});
			if (s.LyricsShown)
			{
				list.Add(LyricsPiece(s, paint, DesktopLayout.AuraLyrics(w, h), k, text));
			}
			break;
		}
		default:
		{
			list.Add(Backdrop());
			double num = 900.0 * k;
			double num2 = 540.0 * k;
			list.Add(LyricsPiece(s, paint, new SceneRect((w - num) / 2.0, (h - num2) / 2.0, num, num2), k, text));
			break;
		}
		}
		return list;
		ScenePiece Backdrop()
		{
			return new ScenePiece("backdrop", w, h, Vector2.Zero, $"bd|{w}|{h}|{art?.Key}", delegate(ID2D1DeviceContext ctx)
			{
				paint.Backdrop(ctx, w, h, art);
			});
		}
	}

	private static ScenePiece Caption(SceneState s, ScenePaint paint, double width, double k, bool centred)
	{
		Track track = s.Track;
		(string, string, double) tuple = DesktopLayout.CaptionTimes(s.Position, track?.Duration);
		string gone = tuple.Item1;
		string left = tuple.Item2;
		double fraction = tuple.Item3;
		string title = track?.Title ?? " ";
		string artist = track?.Artist ?? " ";
		double num = 20.0 * k;
		Vector2 origin = new Vector2((float)num, (float)num);
		if (s.LiveFill)
		{
			return new ScenePiece("caption", width + 2.0 * num, 120.0 * k + 2.0 * num, new Vector2((float)(width / 2.0 + num), (float)num), $"cp|{width}|{title}|{artist}|{gone}|{left}", delegate(ID2D1DeviceContext ctx)
			{
				paint.Caption(ctx, origin, width, k, centred, title, artist, gone, left, -1.0);
			})
			{
				Fill = paint.CaptionLine(origin, width, k, title, artist)
			};
		}
		return new ScenePiece("caption", width + 2.0 * num, 120.0 * k + 2.0 * num, new Vector2((float)(width / 2.0 + num), (float)num), $"cp|{width}|{title}|{artist}|{gone}|{left}|{fraction:F3}", delegate(ID2D1DeviceContext ctx)
		{
			paint.Caption(ctx, origin, width, k, centred, title, artist, gone, left, fraction);
		});
	}

	private static ScenePiece LyricsPiece(SceneState s, ScenePaint paint, SceneRect r, double k, Func<string, string> text)
	{
		int current = s.Lyrics.Current(s.Position, s.Track?.Duration ?? 0.0);
		double m = 12.0 * k;
		return new ScenePiece("lyrics", r.Width + 2.0 * m, r.Height + 2.0 * m, new Vector2((float)(r.Width / 2.0 + m), (float)(r.Height / 2.0 + m)), $"ly|{r.Width}|{s.Lyrics.GetHashCode()}|{current}", delegate(ID2D1DeviceContext ctx)
		{
			paint.Lyrics(ctx, new Vector2((float)m, (float)m), r.Width, r.Height, k, s.Lyrics, current, text);
		});
	}

	public static PiecePose Snapped(ScenePiece piece, PiecePose pose, double scale)
	{
		if (!piece.Spins && piece.Drift < 0 && !piece.MaxPixels.HasValue && pose.Rotation == 0.0)
		{
			return pose with
			{
				Position = PixelGrid.SnapOrigin(pose.Position, piece.Anchor, pose.Scale, scale)
			};
		}
		return pose;
	}

	public static PiecePose Below(ScenePiece piece, PiecePose pose, SceneState s, double top, double bottom = 0.0)
	{
		var (vector, num) = Room(s.Width, s.Height, top, bottom);
		if (num >= 1.0 || piece.Drift >= 0 || (piece.Width >= s.Width && piece.Height >= s.Height))
		{
			return pose;
		}
		return pose with
		{
			Position = vector + (pose.Position - vector) * (float)num,
			Scale = pose.Scale * num
		};
	}

	public static (Vector2 About, double Factor) Room(double width, double height, double top, double bottom)
	{
		if (top > 0.0)
		{
			return (About: new Vector2((float)(width / 2.0), (float)height), Factor: Math.Clamp((height - top) / (height * 0.8), 0.0, 1.0));
		}
		if (bottom > 0.0)
		{
			return (About: new Vector2((float)(width / 2.0), 0f), Factor: Math.Clamp(bottom / (height * 0.85), 0.0, 1.0));
		}
		return (About: Vector2.Zero, Factor: 1.0);
	}

	public static PiecePose Pose(ScenePiece piece, SceneState s)
	{
		double width = s.Width;
		double height = s.Height;
		double k = s.K;
		Vector2? landing = s.Landing;
		DesktopStyle style = s.Style;
		string name = piece.Name;
		switch (style)
		{
		case DesktopStyle.Turntable:
			switch (name)
			{
			case "sleeve":
			{
				Vector2 item = DesktopLayout.TurntableSleeve(width, height).Center;
				if (landing.HasValue)
				{
					Vector2 valueOrDefault = landing.GetValueOrDefault();
					return At(valueOrDefault, -4.0, 0.19095477386934673);
				}
				return At(item, -6.0);
			}
			case "deck":
			case "record":
				return At(DesktopLayout.PlinthCenter(width, height));
			case "spin":
				return At(DeckPoint(width, height, DesktopLayout.Spindle));
			case "arm":
			case "arm-shadow":
			{
				double progress = DesktopLayout.Progress(s.Position, s.Track?.Duration ?? 0.0);
				double rot = DesktopLayout.TonearmAngle(s.Settled, s.Track != null, progress);
				Vector2 p = DeckPoint(width, height, DesktopLayout.Pivot);
				if (piece.Name == "arm-shadow")
				{
					p += new Vector2((float)((double)(s.Playing ? 6 : 12) * k), (float)((double)(s.Playing ? 8 : 16) * k));
				}
				return At(p, rot);
			}
			}
			break;
		case DesktopStyle.Sleeve:
			switch (name)
			{
			case "disc":
			case "disc-label":
			case "disc-dot":
			{
				(Vector2 Home, double Side, double Disc, double Span) tuple3 = DesktopLayout.SleeveScene(width, height);
				Vector2 item2 = tuple3.Home;
				double item3 = tuple3.Side;
				double num = DesktopLayout.RecordOut(s.Settled, s.Playing);
				return At(new Vector2((float)((double)item2.X + item3 * num), item2.Y), 0.0, 1.0, (!landing.HasValue) ? 1 : 0);
			}
			case "sleeve":
				var (p3, side, _, _) = DesktopLayout.SleeveScene(width, height);
				if (landing.HasValue)
				{
					Vector2 valueOrDefault3 = landing.GetValueOrDefault();
					return At(valueOrDefault3, 0.0, DesktopLayout.LandingScale(side));
				}
				return At(p3);
			case "caption":
				return At(DesktopLayout.SleeveCaptionCenter(width, height) - new Vector2(0f, (float)(60.0 * k)), 0.0, 1.0, s.Settled ? 1 : 0);
			}
			break;
		case DesktopStyle.Aura:
			switch (name)
			{
			case "cover":
			{
				SceneRect sceneRect2 = DesktopLayout.AuraCover(width, height, s.LyricsShown);
				double scale2 = sceneRect2.Width / (360.0 * k) * DesktopLayout.AuraCoverScale(s.Playing, landing.HasValue, s.CoverHovered);
				if (landing.HasValue)
				{
					Vector2 valueOrDefault2 = landing.GetValueOrDefault();
					return At(valueOrDefault2, 0.0, DesktopLayout.LandingScale(sceneRect2.Width) * sceneRect2.Width / (360.0 * k));
				}
				return At(new Vector2((float)sceneRect2.MidX, (float)sceneRect2.MidY), 0.0, scale2);
			}
			case "caption":
				var (p2, scale) = DesktopLayout.AuraCaption(width, height, s.LyricsShown);
				return At(p2, 0.0, scale, s.Settled ? 1 : 0);
			case "lyrics":
			{
				SceneRect sceneRect = DesktopLayout.AuraLyrics(width, height);
				return At(new Vector2((float)sceneRect.MidX, (float)sceneRect.MidY));
			}
			}
			break;
		case DesktopStyle.Words:
			if (!(name == "lyrics"))
			{
				break;
			}
			return At(new Vector2((float)(width / 2.0), (float)(height / 2.0)));
		}
		if (piece.Drift >= 0)
		{
			return At(Orbit(piece.Drift, 0.0, width, height), DriftAngle(piece.Drift, 0.0));
		}
		return At(Vector2.Zero);
		static PiecePose At(Vector2 position, double rotation = 0.0, double scale3 = 1.0, double opacity = 1.0)
		{
			return new PiecePose(position, rotation, scale3, opacity);
		}
	}

	private static Vector2 DeckPoint(double w, double h, Vector2 deck)
	{
		double num = DesktopLayout.Scale(w, h);
		return DesktopLayout.PlinthCenter(w, h) - new Vector2((float)(300.0 * num), (float)(235.0 * num)) + deck * (float)num;
	}

	public static Vector2 Orbit(int i, double t, double w, double h)
	{
		(double, double, double, double, double, double, double) tuple = Drifts[i];
		return new Vector2((float)(w * (0.5 + tuple.Item1 * Math.Sin(Math.PI * 2.0 * t / tuple.Item3 + tuple.Item5))), (float)(h * (0.5 + tuple.Item2 * Math.Cos(Math.PI * 2.0 * t / tuple.Item4 + tuple.Item5 * 1.7))));
	}

	public static double DriftAngle(int i, double t)
	{
		return (Drifts[i].Turn * t + Drifts[i].Start) % 360.0;
	}
}
