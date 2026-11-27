using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Melora.Animation;
using Melora.Desktop;
using Melora.Diagnostics;
using Melora.Island;
using Melora.Rendering;
using Melora.Rendering.Desktop;
using Vortice.Direct2D1;
using Windows.System;
using Windows.UI;
using Windows.UI.Composition;

namespace Melora.App.Desktop;

internal sealed class AuraLyricsColumn : IDisposable
{
	private sealed class Rows : IDisposable
	{
		private sealed class Row
		{
			public required ContainerVisual Holder;

			public required int Index;

			public readonly SortedDictionary<int, Look> Looks = new SortedDictionary<int, Look>();

			public readonly Dictionary<int, Fade> Fades = new Dictionary<int, Fade>();
		}

		private sealed class Look
		{
			public required SpriteVisual Sprite;

			public required CompositionSurfaceBrush Brush;

			public (double From, double To) Span = (From: double.NaN, To: double.NaN);
		}

		private sealed class Fade
		{
			public required SpriteVisual Sprite;

			public required CompositionEffectBrush Brush;

			public required List<CompositionSurfaceBrush> Own;

			public (double From, double To) Span = (From: double.NaN, To: double.NaN);
		}

		private readonly AuraLyricsColumn o;

		public SceneLyrics Lyrics;

		public readonly SpriteVisual Box;

		private readonly ContainerVisual source;

		private readonly ContainerVisual pixels;

		private readonly ContainerVisual lift;

		private readonly ContainerVisual column;

		private readonly CompositionVisualSurface surface;

		private readonly CompositionSurfaceBrush surfaceBrush;

		private readonly CompositionMaskBrush masked;

		private readonly CompositionLinearGradientBrush mask;

		private readonly Dictionary<int, Row> rows = new Dictionary<int, Row>();

		private readonly CompositionPropertySet sungAt;

		private float pre;

		private int current;

		private int spanLo;

		private int spanHi;

		private AuraLyricsMotion.Kind kind = AuraLyricsMotion.Kind.Snap;

		private long started;

		private readonly SpringValue reckoned;

		private int moves;

		private bool keyed;

		private bool disposed;

		private bool preparing;

		public ContainerVisual ColumnVisual => column;

		public Rows(AuraLyricsColumn owner, SceneLyrics lyrics, int current)
		{
			o = owner;
			Compositor c = o.c;
			Lyrics = lyrics;
			this.current = (spanLo = (spanHi = current));
			source = c.CreateContainerVisual();
			pixels = c.CreateContainerVisual();
			pixels.Scale = new Vector3((float)o.scale, (float)o.scale, 1f);
			source.Children.InsertAtTop(pixels);
			lift = c.CreateContainerVisual();
			pixels.Children.InsertAtTop(lift);
			column = c.CreateContainerVisual();
			lift.Children.InsertAtTop(column);
			column.Offset = new Vector3(0f, (float)o.grid.Offset(current), 0f);
			reckoned = new SpringValue(o.grid.Offset(current));
			sungAt = c.CreatePropertySet();
			pre = (float)AuraLyricsMotion.Pre(current);
			sungAt.InsertScalar("Pre", pre);
			surface = c.CreateVisualSurface();
			surface.SourceVisual = source;
			surface.SourceSize = new Vector2(PixelGrid.SurfacePixels(o.w, o.scale), PixelGrid.SurfacePixels(o.h, o.scale));
			surfaceBrush = c.CreateSurfaceBrush(surface);
			surfaceBrush.Stretch = CompositionStretch.Fill;
			mask = c.CreateLinearGradientBrush();
			mask.StartPoint = new Vector2(0f, 0f);
			mask.EndPoint = new Vector2(0f, 1f);
			(double, double)[] array = AuraLyricsLook.Mask;
			for (int i = 0; i < array.Length; i++)
			{
				var (num, num2) = array[i];
				mask.ColorStops.Add(c.CreateColorGradientStop((float)num, Color.FromArgb((byte)Math.Round(num2 * 255.0), 0, 0, 0)));
			}
			masked = c.CreateMaskBrush();
			masked.Source = surfaceBrush;
			masked.Mask = mask;
			Box = c.CreateSpriteVisual();
			float num3 = (float)PixelGrid.Snap(o.m, o.scale);
			Box.Offset = new Vector3(num3, num3, 0f);
			Box.Size = o.Dips(o.w, o.h);
			Box.Brush = masked;
			o.frame.Children.InsertAtBottom(Box);
			(int First, int Last) tuple2 = AuraLyricsMotion.Window(current, lyrics.Lines.Count);
			int item = tuple2.First;
			int item2 = tuple2.Last;
			for (int j = item; j <= item2; j++)
			{
				Add(j);
			}
			Prepare();
		}

		public void SettleIn()
		{
			float y = (float)(24.0 * o.k);
			lift.StartAnimation("Offset", o.Settle(new Vector3(0f, y, 0f), Vector3.Zero, AuraLyricsMotion.SettleDelay));
			Box.StartAnimation("Opacity", o.SettleOpacity(0f, 1f, AuraLyricsMotion.SettleDelay));
			kind = AuraLyricsMotion.Kind.Glide;
			started = Stopwatch.GetTimestamp();
		}

		public void MoveTo(int to, bool moving)
		{
			if (disposed)
			{
				return;
			}
			double totalSeconds = Stopwatch.GetElapsedTime(started).TotalSeconds;
			AuraLyricsMotion.Kind kind = AuraLyricsMotion.Then(this.kind, totalSeconds, AuraLyricsMotion.Move(current, to, fresh: false, moving));
			if (kind == AuraLyricsMotion.Kind.None)
			{
				return;
			}
			int num = current;
			current = to;
			if (kind == AuraLyricsMotion.Kind.Glide)
			{
				(spanLo, spanHi) = AuraLyricsMotion.Span((o.grid.Anchor - reckoned.Value((double)Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency)) / o.grid.Row, num, to);
			}
			else
			{
				spanLo = (spanHi = to);
			}
			(int First, int Last) tuple2 = AuraLyricsMotion.Window(to, Lyrics.Lines.Count);
			int item = tuple2.First;
			int item2 = tuple2.Last;
			for (int i = item; i <= Math.Min(item2, Math.Max(to, 0) + 8 - 2); i++)
			{
				if (!rows.ContainsKey(i))
				{
					Add(i);
				}
			}
			foreach (Row value in rows.Values)
			{
				Ensure(value, spanLo, spanHi);
			}
			Play(kind);
			Prepare();
		}

		private void Play(AuraLyricsMotion.Kind how)
		{
			kind = how;
			int move = ++moves;
			long timestamp = Stopwatch.GetTimestamp();
			double now = (double)timestamp / (double)Stopwatch.Frequency;
			started = timestamp;
			Vector3 vector = new Vector3(0f, (float)o.grid.Offset(current), 0f);
			CompositionScopedBatch compositionScopedBatch = o.c.CreateScopedBatch(CompositionBatchTypes.Animation);
			float num = (float)AuraLyricsMotion.Pre(current);
			if ((uint)(how - 2) > 1u)
			{
				sungAt.StopAnimation("Pre");
				sungAt.InsertScalar("Pre", num);
			}
			else if (num != pre)
			{
				sungAt.StartAnimation("Pre", (how == AuraLyricsMotion.Kind.Glide) ? o.PreSpring(num) : o.PreJump(num));
			}
			pre = num;
			switch (how)
			{
			case AuraLyricsMotion.Kind.Glide:
			{
				bool flag = reckoned.Remaining(now) > 0.0;
				double y = reckoned.Value(now) - (double)vector.Y;
				double v = (flag ? reckoned.Velocity(now) : 0.0);
				reckoned.Retarget(vector.Y, DesktopLayout.LyricsGlide, now);
				column.StartAnimation("Offset", flag ? o.Glide(vector, y, v, keyed) : o.SetOff(vector, y));
				keyed = flag || !NaturalSprings;
				break;
			}
			case AuraLyricsMotion.Kind.Dip:
				reckoned.Set(vector.Y);
				column.StartAnimation("Offset", o.Jump(vector));
				Box.StartAnimation("Opacity", o.Dip());
				break;
			default:
				reckoned.Set(vector.Y);
				column.StopAnimation("Offset");
				column.Offset = vector;
				break;
			}
			compositionScopedBatch.End();
			compositionScopedBatch.Completed += delegate
			{
				if (move == moves)
				{
					Trim();
				}
			};
		}

		private void Prepare()
		{
			if (preparing)
			{
				return;
			}
			preparing = true;
			o.queue.TryEnqueue(DispatcherQueuePriority.Low, delegate
			{
				preparing = false;
				if (disposed || o.disposed)
				{
					return;
				}
				try
				{
					(int First, int Last) tuple = AuraLyricsMotion.Window(current, Lyrics.Lines.Count);
					int item = tuple.First;
					int item2 = tuple.Last;
					for (int i = item; i <= item2; i++)
					{
						if (!rows.ContainsKey(i))
						{
							Add(i);
						}
					}
					foreach (Row value in rows.Values)
					{
						Ensure(value, current, current + 1);
					}
				}
				catch (Exception ex)
				{
					Log.Warn("desktop scene: the aura's next lines: " + ex.Message);
				}
			});
		}

		private void Trim()
		{
			if (disposed)
			{
				return;
			}
			int key = (spanLo = (spanHi = current));
			var (first, last) = AuraLyricsMotion.Window(current, Lyrics.Lines.Count);
			foreach (int item in rows.Keys.Where((int i) => i < first || i > last).ToList())
			{
				Row row = rows[item];
				rows.Remove(item);
				column.Children.Remove(row.Holder);
				Release(row);
			}
			foreach (KeyValuePair<int, Row> row4 in rows)
			{
				row4.Deconstruct(out key, out var value);
				int row2 = key;
				Row row3 = value;
				(int, int) tuple2 = AuraLyricsMotion.Stations(row2, current, current + 1);
				int keepLo = tuple2.Item1;
				int keepHi = tuple2.Item2;
				List<KeyValuePair<int, Look>> list = row3.Looks.Where<KeyValuePair<int, Look>>((KeyValuePair<int, Look> x) => x.Key < keepLo || x.Key > keepHi).ToList();
				if (list.Count == 0)
				{
					continue;
				}
				Look value2;
				foreach (KeyValuePair<int, Look> item2 in list)
				{
					item2.Deconstruct(out key, out value2);
					int key3 = key;
					row3.Looks.Remove(key3);
				}
				Rewire(row3);
				foreach (KeyValuePair<int, Look> item3 in list)
				{
					item3.Deconstruct(out key, out value2);
					Look look = value2;
					row3.Holder.Children.Remove(look.Sprite);
					DesktopSceneController.Release(look.Sprite);
				}
			}
		}

		private void Add(int i)
		{
			ContainerVisual containerVisual = o.c.CreateContainerVisual();
			containerVisual.Offset = new Vector3(0f, (float)o.grid.Top(i), 0f);
			containerVisual.Size = new Vector2((float)o.w, (float)o.grid.Row);
			containerVisual.CenterPoint = new Vector3(0f, (float)(o.grid.Row / 2.0), 0f);
			containerVisual.Properties.InsertScalar("I", i);
			string d = Distance();
			containerVisual.StartAnimation("Scale", Expression($"Vector3({AuraLyricsMotion.ScaleExpression(d)}, {AuraLyricsMotion.ScaleExpression(d)}, 1)", containerVisual));
			containerVisual.StartAnimation("Opacity", Expression(AuraLyricsMotion.OpacityExpression(d), containerVisual));
			Row row = new Row
			{
				Holder = containerVisual,
				Index = i
			};
			column.Children.InsertAtTop(containerVisual);
			rows[i] = row;
			Ensure(row, spanLo, spanHi);
		}

		private string Distance()
		{
			return AuraLyricsMotion.DistanceExpression("L.I", "col.Offset.Y", "S.Pre", o.grid);
		}

		private ExpressionAnimation Expression(string e, ContainerVisual holder)
		{
			ExpressionAnimation expressionAnimation = o.c.CreateExpressionAnimation(e);
			expressionAnimation.SetReferenceParameter("col", column);
			expressionAnimation.SetReferenceParameter("L", holder.Properties);
			expressionAnimation.SetReferenceParameter("S", sungAt);
			return expressionAnimation;
		}

		private void Ensure(Row r, int lo, int hi)
		{
			(int First, int Last) tuple = AuraLyricsMotion.Stations(r.Index, lo, hi);
			int item = tuple.First;
			int item2 = tuple.Last;
			bool flag = false;
			for (int i = item; i <= item2; i++)
			{
				if (!r.Looks.ContainsKey(i))
				{
					AddLook(r, i);
					flag = true;
				}
			}
			if (flag)
			{
				Rewire(r);
			}
		}

		private void AddLook(Row r, int station)
		{
			var (spriteVisual, brush) = Line(r.Index, station);
			if (o.fades == null)
			{
				SpriteVisual spriteVisual2 = (from x in r.Looks
					where x.Key < station
					select x.Value.Sprite).LastOrDefault();
				if (spriteVisual2 == null)
				{
					r.Holder.Children.InsertAtBottom(spriteVisual);
				}
				else
				{
					r.Holder.Children.InsertAbove(spriteVisual, spriteVisual2);
				}
			}
			else
			{
				r.Holder.Children.InsertAtTop(spriteVisual);
			}
			r.Looks[station] = new Look
			{
				Sprite = spriteVisual,
				Brush = brush
			};
		}

		private void Rewire(Row r)
		{
			string d = Distance();
			int key;
			if (o.fades == null)
			{
				foreach (KeyValuePair<int, Look> look3 in r.Looks)
				{
					look3.Deconstruct(out key, out var value);
					int station = key;
					Look look = value;
					if (double.IsNaN(look.Span.From))
					{
						look.Sprite.StartAnimation("Opacity", Expression(AuraLyricsMotion.VisibilityExpression(station, d), r.Holder));
						look.Span = (From: 0.0, To: 0.0);
					}
				}
				return;
			}
			foreach (KeyValuePair<int, Fade> item in r.Fades.Where<KeyValuePair<int, Fade>>((KeyValuePair<int, Fade> x) => !r.Looks.ContainsKey(x.Key) || !r.Looks.ContainsKey(x.Key + 1)).ToList())
			{
				item.Deconstruct(out key, out var value2);
				int key2 = key;
				Fade f = value2;
				r.Fades.Remove(key2);
				Release(f, r.Holder);
			}
			foreach (AuraLyricsMotion.LookPart item2 in AuraLyricsMotion.LookParts(r.Looks.Keys))
			{
				(double, double) tuple = (item2.From, item2.To);
				Visual sprite;
				if (item2.Fade)
				{
					if (!r.Fades.TryGetValue(item2.Station, out Fade value3))
					{
						value3 = (r.Fades[item2.Station] = NewFade(r, item2, d));
					}
					(double, double) span = value3.Span;
					(double, double) tuple2 = tuple;
					if (span.Item1 == tuple2.Item1 && span.Item2 == tuple2.Item2)
					{
						continue;
					}
					value3.Span = tuple;
					sprite = value3.Sprite;
				}
				else
				{
					Look look2 = r.Looks[item2.Station];
					(double, double) span = look2.Span;
					(double, double) tuple2 = tuple;
					if (span.Item1 == tuple2.Item1 && span.Item2 == tuple2.Item2)
					{
						continue;
					}
					look2.Span = tuple;
					sprite = look2.Sprite;
				}
				sprite.StartAnimation("Opacity", Expression(AuraLyricsMotion.ShowsExpression(item2, d), r.Holder));
			}
		}

		private Fade NewFade(Row r, AuraLyricsMotion.LookPart part, string d)
		{
			double pad = o.grid.Pad;
			double row = o.grid.Row;
			double size = AuraLyricsMotion.FadeScale(part.Station);
			List<CompositionSurfaceBrush> own = new List<CompositionSurfaceBrush>();
			CompositionEffectBrush compositionEffectBrush = o.fades.CreateBrush();
			compositionEffectBrush.SetSourceParameter("a", Source(part.Station));
			compositionEffectBrush.SetSourceParameter("b", Source(part.Next));
			compositionEffectBrush.StartAnimation("Fade.Weight", Expression(AuraLyricsMotion.WeightExpression(part, d), r.Holder));
			SpriteVisual spriteVisual = o.c.CreateSpriteVisual();
			Place(spriteVisual, r.Looks[part.Station].Sprite.Size, size);
			spriteVisual.Brush = compositionEffectBrush;
			spriteVisual.Opacity = 0f;
			r.Holder.Children.InsertAtTop(spriteVisual);
			return new Fade
			{
				Sprite = spriteVisual,
				Brush = compositionEffectBrush,
				Own = own
			};
			CompositionSurfaceBrush Source(int station)
			{
				Look look = r.Looks[station];
				double num = AuraLyricsMotion.StationScale(station);
				if (num == size)
				{
					return look.Brush;
				}
				CompositionSurfaceBrush compositionSurfaceBrush = o.c.CreateSurfaceBrush(look.Brush.Surface);
				compositionSurfaceBrush.Stretch = CompositionStretch.Fill;
				compositionSurfaceBrush.TransformMatrix = Matrix3x2.CreateScale((float)(size / num), new Vector2((float)pad, (float)(pad + row / 2.0)));
				own.Add(compositionSurfaceBrush);
				return compositionSurfaceBrush;
			}
		}

		private void Place(SpriteVisual v, Vector2 dips, double size)
		{
			double pad = o.grid.Pad;
			double row = o.grid.Row;
			v.Size = dips;
			v.Offset = new Vector3((float)(0.0 - pad), (float)(0.0 - pad), 0f);
			if (size != 1.0)
			{
				v.CenterPoint = new Vector3((float)pad, (float)(pad + row / 2.0), 0f);
				v.Scale = new Vector3((float)(1.0 / size), (float)(1.0 / size), 1f);
			}
		}

		private (SpriteVisual, CompositionSurfaceBrush) Line(int i, int station)
		{
			double pad = o.grid.Pad;
			double row = o.grid.Row;
			string words = ((i >= 0 && i < Lyrics.Lines.Count) ? Lyrics.Lines[i].Text : "");
			double size = AuraLyricsMotion.StationScale(station);
			double blur = AuraLyricsMotion.StationBlur(station) * o.k;
			ScenePiece scenePiece = new ScenePiece("lyric", o.w + 2.0 * pad, row + 2.0 * pad, Vector2.Zero, "", delegate(ID2D1DeviceContext ctx)
			{
				o.paint.LyricLine(ctx, new Vector2((float)pad, (float)pad), o.w, row, o.k, words, blur, size);
			});
			SpriteVisual spriteVisual = o.c.CreateSpriteVisual();
			CompositionSurfaceBrush item = (CompositionSurfaceBrush)(spriteVisual.Brush = o.picture(scenePiece));
			spriteVisual.Opacity = 0f;
			Place(spriteVisual, o.Dips(scenePiece.Width, scenePiece.Height), size);
			return (spriteVisual, item);
		}

		private static void Release(Fade f, ContainerVisual holder)
		{
			try
			{
				holder.Children.Remove(f.Sprite);
				f.Sprite.Brush = null;
				f.Brush.Dispose();
				foreach (CompositionSurfaceBrush item in f.Own)
				{
					item.Dispose();
				}
				f.Sprite.Dispose();
			}
			catch (Exception ex) when (((ex is ObjectDisposedException || ex is ArgumentException) ? 1 : 0) != 0)
			{
			}
		}

		private static void Release(Row r)
		{
			foreach (Fade value in r.Fades.Values)
			{
				Release(value, r.Holder);
			}
			r.Fades.Clear();
			foreach (Look value2 in r.Looks.Values)
			{
				DesktopSceneController.Release(value2.Sprite);
			}
			r.Looks.Clear();
			try
			{
				r.Holder.Dispose();
			}
			catch (ObjectDisposedException)
			{
			}
		}

		public void Dispose()
		{
			if (disposed)
			{
				return;
			}
			disposed = true;
			try
			{
				o.frame.Children.Remove(Box);
			}
			catch (Exception ex) when (((ex is ObjectDisposedException || ex is ArgumentException) ? 1 : 0) != 0)
			{
			}
			foreach (Row value in rows.Values)
			{
				Release(value);
			}
			rows.Clear();
			CompositionObject[] array = new CompositionObject[10] { Box, masked, mask, surfaceBrush, surface, column, lift, pixels, source, sungAt };
			foreach (CompositionObject compositionObject in array)
			{
				try
				{
					compositionObject.Dispose();
				}
				catch (ObjectDisposedException)
				{
				}
			}
		}
	}

	private readonly Compositor c;

	private readonly DispatcherQueue queue;

	private readonly ScenePaint paint;

	private readonly Func<ScenePiece, CompositionSurfaceBrush> picture;

	private readonly Func<string, string> text;

	private readonly SpriteVisual frame;

	private readonly double k;

	private readonly double w;

	private readonly double h;

	private readonly double m;

	private readonly double scale;

	private readonly AuraLyricsGrid grid;

	private readonly CompositionEffectFactory? fades;

	private ScalarKeyFrameAnimation? dip;

	private SceneLyrics? lyrics;

	private Rows? rows;

	private SpriteVisual? message;

	private string? messageId;

	private int sung;

	private bool disposed;

	private static readonly bool NaturalSprings = Environment.OSVersion.Version.Build >= 17763;

	private readonly CompositionPropertySet handoff;

	private readonly double dwmFrame = DisplayClock.Read()?.Period ?? (1.0 / 60.0);

	private readonly Dictionary<double, Vector3KeyFrameAnimation> glides = new Dictionary<double, Vector3KeyFrameAnimation>();

	internal Visual? Column => rows?.ColumnVisual;

	internal double RowPitch => grid.Row;

	public AuraLyricsColumn(Compositor c, DispatcherQueue queue, ScenePaint paint, Func<ScenePiece, CompositionSurfaceBrush> picture, Func<string, string> text, SpriteVisual frame, double k, double w, double h, double m, double scale)
	{
		this.c = c;
		this.queue = queue;
		this.paint = paint;
		this.picture = picture;
		this.text = text;
		this.frame = frame;
		this.k = k;
		this.w = w;
		this.h = h;
		this.m = m;
		this.scale = scale;
		grid = AuraLyricsGrid.For(h, k, scale);
		fades = CrossFadeEffect.Factory(c);
		handoff = c.CreatePropertySet();
		handoff.InsertScalar("Target", 0f);
		handoff.InsertScalar("V0", 0f);
		CompositionBrush brush = frame.Brush;
		frame.Brush = null;
		DesktopSceneController.Release(brush);
		frame.Size = new Vector2((float)(w + 2.0 * m), (float)(h + 2.0 * m));
		frame.AnchorPoint = new Vector2(0.5f, 0.5f);
		frame.CenterPoint = Vector3.Zero;
	}

	public void Show(SceneLyrics now, int current, bool moving, bool entering)
	{
		if (disposed)
		{
			return;
		}
		bool flag = lyrics == null;
		sung = current;
		if ((object)now != lyrics)
		{
			lyrics = now;
			SceneLyricsStatus status = now.Status;
			bool flag2 = (uint)(status - 2) <= 1u;
			bool flag3 = flag2 && now.Lines.Count > 0;
			if (rows != null && (!flag3 || !rows.Lyrics.Lines.SequenceEqual(now.Lines)))
			{
				Retire(rows.Box, rows);
				rows = null;
			}
			else if (rows != null)
			{
				rows.Lyrics = now;
			}
			string text = (flag3 ? null : $"{now.Status}|{now.MessageKey}");
			if (text != messageId)
			{
				if (message != null)
				{
					Retire(message, null);
				}
				message = ((text == null) ? null : Message(now, !flag));
				messageId = text;
			}
			if (flag3 && rows == null && flag && entering)
			{
				queue.TryEnqueue(DispatcherQueuePriority.Low, delegate
				{
					if (disposed || rows != null || (object)lyrics != now)
					{
						return;
					}
					try
					{
						rows = new Rows(this, now, sung);
					}
					catch (Exception ex)
					{
						Log.Warn("desktop scene: the aura's lines: " + ex.Message);
					}
				});
				return;
			}
			if (flag3 && rows == null)
			{
				rows = new Rows(this, now, current);
				if (!flag || !entering)
				{
					rows.SettleIn();
				}
				return;
			}
		}
		rows?.MoveTo(current, moving);
	}

	private SpriteVisual Message(SceneLyrics now, bool fadeIn)
	{
		ScenePiece scenePiece = new ScenePiece("lyrics-message", w + 2.0 * m, h + 2.0 * m, Vector2.Zero, "", delegate(ID2D1DeviceContext ctx)
		{
			paint.Lyrics(ctx, new Vector2((float)m, (float)m), w, h, k, now, -1, text);
		});
		SpriteVisual spriteVisual = c.CreateSpriteVisual();
		spriteVisual.Brush = picture(scenePiece);
		spriteVisual.Size = Dips(scenePiece.Width, scenePiece.Height);
		frame.Children.InsertAtTop(spriteVisual);
		if (fadeIn)
		{
			spriteVisual.Opacity = 0f;
			Fade(spriteVisual, 1f, AuraLyricsMotion.Replace, TimeSpan.Zero);
		}
		return spriteVisual;
	}

	private Vector2 Dips(double width, double height)
	{
		return new Vector2((float)PixelGrid.SpriteDips(width, scale), (float)PixelGrid.SpriteDips(height, scale));
	}

	private void Retire(SpriteVisual v, Rows? those)
	{
		CompositionScopedBatch compositionScopedBatch = c.CreateScopedBatch(CompositionBatchTypes.Animation);
		Fade(v, 0f, AuraLyricsMotion.Replace, TimeSpan.Zero);
		compositionScopedBatch.End();
		compositionScopedBatch.Completed += delegate
		{
			try
			{
				frame.Children.Remove(v);
				if (those != null)
				{
					those.Dispose();
				}
				else
				{
					DesktopSceneController.Release(v);
				}
			}
			catch (Exception ex) when (((ex is ObjectDisposedException || ex is ArgumentException) ? 1 : 0) != 0)
			{
			}
		};
	}

	private void Fade(Visual v, float to, TimeSpan duration, TimeSpan delay)
	{
		ScalarKeyFrameAnimation scalarKeyFrameAnimation = c.CreateScalarKeyFrameAnimation();
		scalarKeyFrameAnimation.InsertKeyFrame(1f, to, c.CreateCubicBezierEasingFunction(new Vector2(0.42f, 0f), new Vector2(0.58f, 1f)));
		scalarKeyFrameAnimation.Duration = duration;
		scalarKeyFrameAnimation.DelayTime = delay;
		v.StartAnimation("Opacity", scalarKeyFrameAnimation);
	}

	private CompositionAnimation SetOff(Vector3 to, double y0)
	{
		if (!NaturalSprings)
		{
			return Glide(to, y0, 0.0);
		}
		Spring lyricsGlide = DesktopLayout.LyricsGlide;
		SpringVector3NaturalMotionAnimation springVector3NaturalMotionAnimation = c.CreateSpringVector3Animation();
		springVector3NaturalMotionAnimation.FinalValue = to;
		springVector3NaturalMotionAnimation.DampingRatio = (float)lyricsGlide.DampingFraction;
		springVector3NaturalMotionAnimation.Period = TimeSpan.FromSeconds(1.0 / lyricsGlide.Omega);
		return springVector3NaturalMotionAnimation;
	}

	private Vector3KeyFrameAnimation Glide(Vector3 to, double y0, double v0, bool afterKeys = false)
	{
		double num = (afterKeys ? dwmFrame : 0.0);
		handoff.InsertScalar("Target", to.Y);
		handoff.InsertScalar("V0", (float)v0);
		if (glides.TryGetValue(num, out Vector3KeyFrameAnimation value))
		{
			return value;
		}
		Spring lyricsGlide = DesktopLayout.LyricsGlide;
		double num2 = AuraLyricsMotion.HandoffSeconds(lyricsGlide);
		(double[] Times, double[] A, double[] B) tuple = AuraLyricsMotion.HandoffCurve(lyricsGlide, num2, num);
		double[] item = tuple.Times;
		double[] item2 = tuple.A;
		double[] item3 = tuple.B;
		Vector3KeyFrameAnimation vector3KeyFrameAnimation = c.CreateVector3KeyFrameAnimation();
		LinearEasingFunction easingFunction = c.CreateLinearEasingFunction();
		int num3 = item2.Length - 1;
		for (int i = 0; i < num3; i++)
		{
			vector3KeyFrameAnimation.InsertExpressionKeyFrame((float)(item[i] / num2), AuraLyricsMotion.GlideKey(item2[i], item3[i]), easingFunction);
		}
		vector3KeyFrameAnimation.InsertExpressionKeyFrame(1f, "Vector3(0, H.Target, 0)", easingFunction);
		vector3KeyFrameAnimation.Duration = TimeSpan.FromSeconds(num2);
		vector3KeyFrameAnimation.SetReferenceParameter("H", handoff);
		return glides[num] = vector3KeyFrameAnimation;
	}

	private Vector3KeyFrameAnimation Settle(Vector3 from, Vector3 to, TimeSpan delay)
	{
		Spring lyricsGlide = DesktopLayout.LyricsGlide;
		double[] array = AuraLyricsMotion.Curve(lyricsGlide, AuraLyricsMotion.KeyFrames(AuraLyricsMotion.Duration(lyricsGlide)));
		Vector3KeyFrameAnimation vector3KeyFrameAnimation = c.CreateVector3KeyFrameAnimation();
		LinearEasingFunction easingFunction = c.CreateLinearEasingFunction();
		for (int i = 0; i < array.Length; i++)
		{
			vector3KeyFrameAnimation.InsertKeyFrame((float)i / (float)(array.Length - 1), Vector3.Lerp(from, to, (float)array[i]), easingFunction);
		}
		vector3KeyFrameAnimation.Duration = TimeSpan.FromSeconds(AuraLyricsMotion.Duration(lyricsGlide));
		vector3KeyFrameAnimation.DelayTime = delay;
		vector3KeyFrameAnimation.DelayBehavior = AnimationDelayBehavior.SetInitialValueBeforeDelay;
		return vector3KeyFrameAnimation;
	}

	private ScalarKeyFrameAnimation SettleOpacity(float from, float to, TimeSpan delay)
	{
		Spring lyricsGlide = DesktopLayout.LyricsGlide;
		double[] array = AuraLyricsMotion.Curve(lyricsGlide, 60);
		ScalarKeyFrameAnimation scalarKeyFrameAnimation = c.CreateScalarKeyFrameAnimation();
		LinearEasingFunction easingFunction = c.CreateLinearEasingFunction();
		for (int i = 0; i < array.Length; i++)
		{
			scalarKeyFrameAnimation.InsertKeyFrame((float)i / (float)(array.Length - 1), (float)((double)from + (double)(to - from) * array[i]), easingFunction);
		}
		scalarKeyFrameAnimation.Duration = TimeSpan.FromSeconds(AuraLyricsMotion.Duration(lyricsGlide));
		scalarKeyFrameAnimation.DelayTime = delay;
		scalarKeyFrameAnimation.DelayBehavior = AnimationDelayBehavior.SetInitialValueBeforeDelay;
		return scalarKeyFrameAnimation;
	}

	private CompositionAnimation Jump(Vector3 to)
	{
		Vector3KeyFrameAnimation vector3KeyFrameAnimation = c.CreateVector3KeyFrameAnimation();
		LinearEasingFunction easingFunction = c.CreateLinearEasingFunction();
		vector3KeyFrameAnimation.InsertExpressionKeyFrame(0f, "this.StartingValue", easingFunction);
		vector3KeyFrameAnimation.InsertExpressionKeyFrame(0.5f, "this.StartingValue", easingFunction);
		vector3KeyFrameAnimation.InsertKeyFrame(0.501f, to, easingFunction);
		vector3KeyFrameAnimation.InsertKeyFrame(1f, to, easingFunction);
		vector3KeyFrameAnimation.Duration = AuraLyricsMotion.JumpDip;
		return vector3KeyFrameAnimation;
	}

	private CompositionAnimation PreSpring(float to)
	{
		Spring lyricsGlide = DesktopLayout.LyricsGlide;
		if (NaturalSprings)
		{
			SpringScalarNaturalMotionAnimation springScalarNaturalMotionAnimation = c.CreateSpringScalarAnimation();
			springScalarNaturalMotionAnimation.FinalValue = to;
			springScalarNaturalMotionAnimation.DampingRatio = (float)lyricsGlide.DampingFraction;
			springScalarNaturalMotionAnimation.Period = TimeSpan.FromSeconds(1.0 / lyricsGlide.Omega);
			return springScalarNaturalMotionAnimation;
		}
		double[] array = AuraLyricsMotion.Curve(lyricsGlide, AuraLyricsMotion.KeyFrames(AuraLyricsMotion.Duration(lyricsGlide)));
		ScalarKeyFrameAnimation scalarKeyFrameAnimation = c.CreateScalarKeyFrameAnimation();
		LinearEasingFunction easingFunction = c.CreateLinearEasingFunction();
		for (int i = 0; i < array.Length; i++)
		{
			scalarKeyFrameAnimation.InsertExpressionKeyFrame((float)i / (float)(array.Length - 1), "this.StartingValue + (" + F(to) + " - this.StartingValue) * " + F(array[i]), easingFunction);
		}
		scalarKeyFrameAnimation.Duration = TimeSpan.FromSeconds(AuraLyricsMotion.Duration(lyricsGlide));
		return scalarKeyFrameAnimation;
	}

	private ScalarKeyFrameAnimation PreJump(float to)
	{
		ScalarKeyFrameAnimation scalarKeyFrameAnimation = c.CreateScalarKeyFrameAnimation();
		LinearEasingFunction easingFunction = c.CreateLinearEasingFunction();
		scalarKeyFrameAnimation.InsertExpressionKeyFrame(0f, "this.StartingValue", easingFunction);
		scalarKeyFrameAnimation.InsertExpressionKeyFrame(0.5f, "this.StartingValue", easingFunction);
		scalarKeyFrameAnimation.InsertKeyFrame(0.501f, to, easingFunction);
		scalarKeyFrameAnimation.InsertKeyFrame(1f, to, easingFunction);
		scalarKeyFrameAnimation.Duration = AuraLyricsMotion.JumpDip;
		return scalarKeyFrameAnimation;
	}

	private ScalarKeyFrameAnimation Dip()
	{
		if (dip != null)
		{
			return dip;
		}
		CubicBezierEasingFunction easingFunction = c.CreateCubicBezierEasingFunction(new Vector2(0.42f, 0f), new Vector2(0.58f, 1f));
		dip = c.CreateScalarKeyFrameAnimation();
		dip.InsertKeyFrame(0.5f, 0f, easingFunction);
		dip.InsertKeyFrame(1f, 1f, easingFunction);
		dip.Duration = AuraLyricsMotion.JumpDip;
		return dip;
	}

	private static string F(double x)
	{
		return x.ToString("0.##########", CultureInfo.InvariantCulture);
	}

	public void Dispose()
	{
		if (disposed)
		{
			return;
		}
		disposed = true;
		rows?.Dispose();
		rows = null;
		if (message != null)
		{
			try
			{
				frame.Children.Remove(message);
			}
			catch (Exception ex) when (((ex is ObjectDisposedException || ex is ArgumentException) ? 1 : 0) != 0)
			{
			}
			DesktopSceneController.Release(message);
			message = null;
		}
		dip?.Dispose();
		dip = null;
		foreach (Vector3KeyFrameAnimation value in glides.Values)
		{
			value.Dispose();
		}
		glides.Clear();
		handoff.Dispose();
	}
}
