using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace Melora.Keys;

public sealed record KeycapColor(string Id, string Name, string Buddy, uint Shine, uint Top, uint Side, uint Legend, uint Light, uint? Phones = null)
{
	public static readonly IReadOnlyList<KeycapColor> All = new global::_003C_003Ez__ReadOnlyArray<KeycapColor>(new KeycapColor[6]
	{
		new KeycapColor("graphite", "Graphite", "Michael", 4868945u, 3882049u, 2434602u, 15592941u, 8176895u, 1315862u),
		new KeycapColor("milk", "Milk", "Mochi", 16513265u, 15723231u, 13617078u, 4604475u, 16752451u),
		new KeycapColor("sage", "Sage", "Basil", 12833981u, 11518888u, 8887936u, 2503455u, 9240427u),
		new KeycapColor("lilac", "Lilac", "Luna", 14405874u, 13220584u, 10522822u, 3155274u, 13667583u),
		new KeycapColor("peach", "Peach", "Penny", 16438720u, 16106149u, 13998460u, 5056534u, 16739162u),
		new KeycapColor("ocean", "Ocean", "Finn", 3828376u, 2971778u, 1915996u, 15266559u, 5431551u)
	});

	public static KeycapColor Find(string? id)
	{
		return All.FirstOrDefault((KeycapColor c) => c.Id == id) ?? All[0];
	}

	[CompilerGenerated]
	private KeycapColor(KeycapColor original)
	{
		Id = original.Id;
		Name = original.Name;
		Buddy = original.Buddy;
		Shine = original.Shine;
		Top = original.Top;
		Side = original.Side;
		Legend = original.Legend;
		Light = original.Light;
		Phones = original.Phones;
	}
}
