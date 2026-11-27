using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Melora.Localization;
using Melora.Platform;
using WinRT;
using Windows.System;
using Windows.UI.Core;

namespace Melora.Ui.Mini;

[WinRTRuntimeClassName("Microsoft.UI.Xaml.IUIElementOverrides")]
public sealed class ShortcutField : UserControl
{
	private readonly Look look;

	private readonly Border box;

	private readonly TextBlock text;

	private string keys;

	private bool listening;

	private bool taken;

	public bool Taken
	{
		get
		{
			return taken;
		}
		set
		{
			if (taken != value)
			{
				taken = value;
				Draw(null);
			}
		}
	}

	public event Action<string>? Picked;

	public ShortcutField(Look look, string keys)
	{
		this.look = look;
		this.keys = keys;
		base.IsTabStop = true;
		base.UseSystemFocusVisuals = false;
		text = Kit.Text("", 11.5, Kit.Regular, look.Label);
		text.VerticalAlignment = VerticalAlignment.Center;
		text.HorizontalAlignment = HorizontalAlignment.Center;
		box = new Border
		{
			Height = 20.0,
			MinWidth = 64.0,
			Padding = new Thickness(9.0, 0.0, 9.0, 0.0),
			CornerRadius = new CornerRadius(5.0),
			Child = text
		};
		base.Content = box;
		Kit.Tap(box, delegate
		{
			listening = !listening;
			if (listening)
			{
				Focus(FocusState.Programmatic);
			}
			Draw(null);
		});
		base.KeyDown += Key;
		base.LostFocus += delegate
		{
			if (listening)
			{
				listening = false;
				Draw(null);
			}
		};
		Draw(null);
	}

	public void Show(string now)
	{
		if (!(now == keys))
		{
			keys = now;
			if (!listening)
			{
				Draw(null);
			}
		}
	}

	private void Draw(string? partial)
	{
		text.Text = (listening ? (partial ?? Strings.Get("Mini.General.MixerHotkeyType")) : ((keys.Length == 0) ? Strings.Get("Mini.General.MixerHotkeyNone") : keys));
		text.Foreground = ((listening || keys.Length == 0) ? look.Secondary : look.Label);
		box.Background = look.PrimaryBrush(look.Dark ? 0.16 : 0.07);
		bool flag = taken && !listening && keys.Length > 0;
		box.BorderBrush = (listening ? Look.Brush(look.Accent) : (flag ? Look.Brush(Look.Red) : look.PrimaryBrush(look.Dark ? 0.06 : 0.1)));
		box.BorderThickness = new Thickness((listening || flag) ? 1.5 : 0.5);
	}

	private static bool Down(VirtualKey k)
	{
		return InputKeyboardSource.GetKeyStateForCurrentThread(k).HasFlag(CoreVirtualKeyStates.Down);
	}

	private void Key(object sender, KeyRoutedEventArgs e)
	{
		if (!listening)
		{
			return;
		}
		e.Handled = true;
		VirtualKey key = e.Key;
		bool flag;
		switch (key)
		{
		case VirtualKey.Escape:
			listening = false;
			Draw(null);
			return;
		case VirtualKey.Back:
		case VirtualKey.Delete:
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (flag)
		{
			Take("");
			return;
		}
		List<string> list = new List<string>();
		if (Down(VirtualKey.LeftWindows) || Down(VirtualKey.RightWindows))
		{
			list.Add("Win");
		}
		if (Down(VirtualKey.Control))
		{
			list.Add("Ctrl");
		}
		if (Down(VirtualKey.Menu))
		{
			list.Add("Alt");
		}
		if (Down(VirtualKey.Shift))
		{
			list.Add("Shift");
		}
		string text = KeyName(key);
		if (text == null)
		{
			Draw((list.Count > 0) ? (string.Join("+", list) + "+…") : null);
		}
		else if ((key >= VirtualKey.F1 && key <= VirtualKey.F24) || list.Any(delegate(string m)
		{
			switch (m)
			{
			case "Ctrl":
			case "Alt":
			case "Win":
				return true;
			default:
				return false;
			}
		}))
		{
			list.Add(text);
			string picked = string.Join("+", list);
			if (Hotkey.Parse(picked).HasValue)
			{
				Take(picked);
			}
		}
	}

	private void Take(string picked)
	{
		listening = false;
		keys = picked;
		Draw(null);
		this.Picked?.Invoke(picked);
	}

	private static string? KeyName(VirtualKey k)
	{
		int num = (int)k;
		bool flag;
		switch (num)
		{
		case 48:
		case 49:
		case 50:
		case 51:
		case 52:
		case 53:
		case 54:
		case 55:
		case 56:
		case 57:
		case 65:
		case 66:
		case 67:
		case 68:
		case 69:
		case 70:
		case 71:
		case 72:
		case 73:
		case 74:
		case 75:
		case 76:
		case 77:
		case 78:
		case 79:
		case 80:
		case 81:
		case 82:
		case 83:
		case 84:
		case 85:
		case 86:
		case 87:
		case 88:
		case 89:
		case 90:
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (flag)
		{
			return ((char)num).ToString();
		}
		if (((uint)(k - 16) <= 2u || (uint)(k - 91) <= 1u || (uint)(k - 160) <= 5u) ? true : false)
		{
			return null;
		}
		string text = num switch
		{
			186 => ";", 
			187 => "=", 
			188 => ",", 
			189 => "-", 
			190 => ".", 
			191 => "/", 
			192 => "`", 
			219 => "[", 
			220 => "\\", 
			221 => "]", 
			222 => "'", 
			_ => null, 
		};
		if (text != null)
		{
			return text;
		}
		string text2 = k.ToString();
		if (!int.TryParse(text2, out var _))
		{
			return text2;
		}
		return null;
	}
}
