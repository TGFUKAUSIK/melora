using System;
using System.Collections.Generic;
using Melora.Diagnostics;
using Melora.Live;
using Melora.Rendering.Live.Scenes;

namespace Melora.Rendering.Live;

public static class LiveScenes
{
	private static readonly HashSet<LiveSceneKind> told = new HashSet<LiveSceneKind>();

	private static Func<LiveGpu, LiveScene>? Factory(LiveSceneKind kind)
	{
		return kind switch
		{
			LiveSceneKind.Wall => (LiveGpu gpu) => new LightWall(gpu), 
			LiveSceneKind.Orb => (LiveGpu gpu) => new OrbScene(gpu), 
			LiveSceneKind.Sea => (LiveGpu gpu) => new WireSea(gpu), 
			LiveSceneKind.Dream => (LiveGpu gpu) => new Daydream(gpu), 
			LiveSceneKind.Fall => (LiveGpu gpu) => new Freefall(gpu), 
			LiveSceneKind.Silk => (LiveGpu gpu) => new Silk(gpu), 
			LiveSceneKind.Aurora => (LiveGpu gpu) => new AuroraField(gpu), 
			LiveSceneKind.Shoal => (LiveGpu gpu) => new Shoal(gpu), 
			LiveSceneKind.Veil => (LiveGpu gpu) => new Veil(gpu), 
			LiveSceneKind.Lane => (LiveGpu gpu) => new Hyperlane(gpu), 
			LiveSceneKind.Tide => (LiveGpu gpu) => new Tide(gpu), 
			LiveSceneKind.City => (LiveGpu gpu) => new NeonCity(gpu), 
			_ => null, 
		};
	}

	public static bool IsPorted(LiveSceneKind kind)
	{
		return Factory(kind) != null;
	}

	public static LiveScene Make(LiveSceneKind kind, LiveGpu gpu)
	{
		try
		{
			Func<LiveGpu, LiveScene> func = Factory(kind);
			if (func != null)
			{
				return func(gpu);
			}
			Tell(kind, "isn't ported yet: a dark backdrop instead");
		}
		catch (Exception ex) when (!(ex is OutOfMemoryException))
		{
			Tell(kind, "couldn't be made (" + ex.Message + "): a dark backdrop instead");
		}
		return new LiveBackdrop(gpu);
	}

	private static void Tell(LiveSceneKind kind, string what)
	{
		lock (told)
		{
			if (!told.Add(kind))
			{
				return;
			}
		}
		Log.Warn("live wallpaper: " + LiveCatalog.Raw(kind) + " " + what);
	}
}
