using System;
using System.Collections.Generic;
using Melora.Audio;
using Melora.Lock;
using Melora.Media;

namespace Melora.App.Lock;

internal sealed class CardContent
{
	public Track? Track { get; set; }

	public IReadOnlyList<OutputDevice> Outputs { get; set; } = Array.Empty<OutputDevice>();

	public string? CurrentOutput { get; set; }

	public double Volume { get; set; }

	public bool Portable { get; set; }

	public int DeviceTop { get; set; }

	public bool ShowDevices { get; set; }

	public bool VolumeHeld { get; set; }

	public bool Output { get; set; } = true;

	public string Glass { get; set; } = "liquid";

	public double Opacity { get; set; } = 1.0;

	public CardState State(CardShape shape)
	{
		bool showDevices = ShowDevices;
		int count = Outputs.Count;
		int deviceTop = DeviceTop;
		int shuffle;
		if (shape.Roomy)
		{
			Track track = Track;
			shuffle = (((object)track != null && !track.Video && track.Shuffle.HasValue) ? 1 : 0);
		}
		else
		{
			shuffle = 0;
		}
		return new CardState(showDevices, count, deviceTop, (byte)shuffle != 0, Output, Track?.Duration ?? 0.0);
	}
}
