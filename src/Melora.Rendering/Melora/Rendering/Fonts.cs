using System;
using System.Collections.Generic;
using System.IO;
using Vortice.DirectWrite;

namespace Melora.Rendering;

public sealed class Fonts : IDisposable
{
	private readonly IDWriteFactory5 factory;

	public const string IconsFilled = "FluentSystemIcons-Filled";

	public const string IconsRegular = "FluentSystemIcons-Regular";

	public static string Folder => Path.Combine(AppContext.BaseDirectory, "Assets", "Fonts");

	public IDWriteFontCollection1 Collection { get; }

	public IReadOnlyList<string> Families { get; }

	public Fonts(IDWriteFactory dwrite)
	{
		factory = dwrite.QueryInterface<IDWriteFactory5>();
		using IDWriteFontSetBuilder1 iDWriteFontSetBuilder = factory.CreateFontSetBuilder();
		foreach (string item in Directory.EnumerateFiles(Folder, "*.ttf", SearchOption.AllDirectories))
		{
			using IDWriteFontFile fontFile = factory.CreateFontFileReference(item, null);
			iDWriteFontSetBuilder.AddFontFile(fontFile);
		}
		using IDWriteFontSet fontSet = iDWriteFontSetBuilder.CreateFontSet();
		Collection = factory.CreateFontCollectionFromFontSet(fontSet);
		List<string> list = new List<string>();
		for (uint num = 0u; num < Collection.FontFamilyCount; num++)
		{
			using IDWriteFontFamily1 iDWriteFontFamily = Collection.GetFontFamily(num);
			using IDWriteLocalizedStrings iDWriteLocalizedStrings = iDWriteFontFamily.FamilyNames;
			iDWriteLocalizedStrings.FindLocaleName("en-us", out var index);
			list.Add(iDWriteLocalizedStrings.GetString((index != uint.MaxValue) ? index : 0u));
		}
		Families = list;
	}

	public static string Family(FontDesign design)
	{
		return design switch
		{
			FontDesign.Rounded => "Nunito", 
			FontDesign.Serif => "Source Serif 4", 
			FontDesign.Monospaced => "JetBrains Mono", 
			FontDesign.Compressed => "Inter Tight", 
			FontDesign.CompressedAlt => "Barlow", 
			_ => "Inter", 
		};
	}

	public IDWriteTextFormat Format(float size, Weight weight = Weight.Regular, FontDesign design = FontDesign.Default, bool italic = false)
	{
		return factory.CreateTextFormat(Family(design), Collection, (FontWeight)weight, italic ? FontStyle.Italic : FontStyle.Normal, (design == FontDesign.CompressedAlt) ? FontStretch.Condensed : FontStretch.Normal, size, "en-us");
	}

	public IDWriteTextFormat Format(string family, float size, Weight weight)
	{
		return factory.CreateTextFormat(family, Collection, (FontWeight)weight, FontStyle.Normal, FontStretch.Normal, size, "en-us");
	}

	public IDWriteTextLayout Layout(string text, IDWriteTextFormat format, float maxWidth = 4000f, float maxHeight = 1000f)
	{
		IDWriteTextLayout iDWriteTextLayout = factory.CreateTextLayout(text, format, maxWidth, maxHeight);
		using IDWriteTextLayout4 iDWriteTextLayout2 = iDWriteTextLayout.QueryInterfaceOrNull<IDWriteTextLayout4>();
		if (iDWriteTextLayout2 != null)
		{
			iDWriteTextLayout2.AutomaticFontAxes = AutomaticFontAxes.OpticalSize;
		}
		return iDWriteTextLayout;
	}

	public IDWriteTextFormat IconFormat(float size, bool filled)
	{
		return factory.CreateTextFormat(filled ? "FluentSystemIcons-Filled" : "FluentSystemIcons-Regular", Collection, FontWeight.Normal, FontStyle.Normal, FontStretch.Normal, size, "en-us");
	}

	public void Dispose()
	{
		Collection.Dispose();
		factory.Dispose();
	}
}
