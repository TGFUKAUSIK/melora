using Melora.Live;

namespace Melora.Lock;

public readonly record struct LockBackdrop(LockBackdropKind Kind, string? Picture = null, LiveSceneKind Scene = LiveSceneKind.Wall)
{
	public static LockBackdrop Cover => new LockBackdrop(LockBackdropKind.Cover);

	public static LockBackdrop Still(string? picture)
	{
		return new LockBackdrop(LockBackdropKind.Picture, picture);
	}

	public static LockBackdrop Moving(LiveSceneKind scene, string? under)
	{
		return new LockBackdrop(LockBackdropKind.Live, under, scene);
	}

	public override string ToString()
	{
		return Kind switch
		{
			LockBackdropKind.Cover => "the cover", 
			LockBackdropKind.Live => "live " + LiveCatalog.Raw(Scene), 
			_ => (Picture == null) ? "no picture" : "a picture", 
		};
	}
}
