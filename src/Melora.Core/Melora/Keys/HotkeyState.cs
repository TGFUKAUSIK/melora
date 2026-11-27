using System;
using Melora.Diagnostics;

namespace Melora.Keys;

public sealed class HotkeyState
{
	private readonly Func<(uint modifiers, uint vk), (bool ok, int error)> register;

	private readonly Action unregister;

	private readonly Func<(uint modifiers, uint vk), string?> typedBy;

	private bool registered;

	private string? failed;

	public string Current { get; private set; } = "";

	public bool Taken
	{
		get
		{
			if (Current.Length > 0 && !registered)
			{
				return Typing == null;
			}
			return false;
		}
	}

	public string? Typing { get; private set; }

	public bool Registered => registered;

	public HotkeyState(Func<(uint modifiers, uint vk), (bool ok, int error)> register, Action unregister, Func<(uint modifiers, uint vk), string?> typedBy)
	{
		this.register = register;
		this.unregister = unregister;
		this.typedBy = typedBy;
	}

	public bool Set(string? text)
	{
		text = text?.Trim() ?? "";
		if (text == Current && (registered || text.Length == 0))
		{
			return registered;
		}
		Release();
		Current = text;
		Typing = null;
		if (text.Length == 0)
		{
			return false;
		}
		(uint, uint)? tuple = ShortcutKeys.Parse(text);
		if (tuple.HasValue)
		{
			(uint, uint) valueOrDefault = tuple.GetValueOrDefault();
			string text2 = TypedBy(valueOrDefault);
			if (text2 != null)
			{
				LeftForTyping(text2);
				return false;
			}
			int value;
			(registered, value) = register(valueOrDefault);
			if (registered)
			{
				Log.Info("hotkey " + text + " registered");
			}
			else if (failed != text)
			{
				Log.Info($"hotkey {text}: taken by another app ({value})");
			}
			failed = (registered ? null : text);
			return registered;
		}
		Log.Warn("hotkey: can't read \"" + text + "\"");
		return false;
	}

	public void Recheck()
	{
		if (Current.Length == 0)
		{
			return;
		}
		if (registered)
		{
			(uint, uint)? tuple = ShortcutKeys.Parse(Current);
			if (!tuple.HasValue)
			{
				return;
			}
			(uint, uint) valueOrDefault = tuple.GetValueOrDefault();
			if (TypedBy(valueOrDefault) == null)
			{
				return;
			}
		}
		string current = Current;
		Release();
		Set(current);
	}

	public bool Press()
	{
		if (!registered)
		{
			return false;
		}
		(uint, uint)? tuple = ShortcutKeys.Parse(Current);
		if (tuple.HasValue)
		{
			(uint, uint) valueOrDefault = tuple.GetValueOrDefault();
			string text = TypedBy(valueOrDefault);
			if (text != null)
			{
				Release();
				LeftForTyping(text);
				return false;
			}
		}
		return true;
	}

	public void Release()
	{
		if (registered)
		{
			unregister();
		}
		registered = false;
	}

	private string? TypedBy((uint modifiers, uint vk) key)
	{
		if (!ShortcutTyping.MayType(key.modifiers))
		{
			return null;
		}
		return typedBy(key);
	}

	private void LeftForTyping(string typed)
	{
		Typing = typed;
		if (failed != "typed:" + Current)
		{
			Log.Info($"hotkey {Current}: a keyboard layout types \"{typed}\" with these keys, left unregistered");
		}
		failed = "typed:" + Current;
	}
}
