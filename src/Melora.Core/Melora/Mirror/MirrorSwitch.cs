namespace Melora.Mirror;

public sealed class MirrorSwitch
{
	public const double NoAccessSeconds = 3.0;

	public MirrorLook Look { get; private set; }

	public int Run { get; private set; }

	public MirrorTrouble? Trouble { get; private set; }

	public double NoAccessUntil { get; private set; }

	public bool CameraWanted
	{
		get
		{
			MirrorLook look = Look;
			if ((uint)(look - 1) <= 1u)
			{
				return true;
			}
			return false;
		}
	}

	public MirrorDo Click()
	{
		if (CameraWanted)
		{
			Look = MirrorLook.Off;
			return MirrorDo.Stop | MirrorDo.Redraw;
		}
		Look = MirrorLook.Starting;
		Trouble = null;
		Run++;
		return MirrorDo.Start | MirrorDo.Redraw;
	}

	public MirrorDo Started(int run)
	{
		if (run != Run || Look != MirrorLook.Starting)
		{
			return MirrorDo.None;
		}
		Look = MirrorLook.On;
		return MirrorDo.Redraw;
	}

	public MirrorDo Failed(int run, MirrorTrouble why, double now)
	{
		if (run != Run || !CameraWanted)
		{
			return MirrorDo.None;
		}
		Trouble = null;
		if (why == MirrorTrouble.Lost)
		{
			Look = MirrorLook.Off;
			return MirrorDo.Stop | MirrorDo.Redraw;
		}
		Look = MirrorLook.NoAccess;
		Trouble = why;
		NoAccessUntil = now + 3.0;
		return MirrorDo.Stop | MirrorDo.Redraw;
	}

	public MirrorDo Off()
	{
		MirrorLook look = Look;
		if (look == MirrorLook.Off)
		{
			return MirrorDo.None;
		}
		Look = MirrorLook.Off;
		Trouble = null;
		bool flag = (uint)(look - 1) <= 1u;
		return (MirrorDo)((flag ? 2 : 0) | 4);
	}

	public MirrorDo Tick(double now)
	{
		if (Look != MirrorLook.NoAccess || now < NoAccessUntil)
		{
			return MirrorDo.None;
		}
		Look = MirrorLook.Off;
		Trouble = null;
		return MirrorDo.Redraw;
	}
}
