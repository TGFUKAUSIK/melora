using System;
using Melora.Island;
using Windows.UI.Composition;

namespace Melora.App;

public sealed record Hit(string Name, Rect Area, Action? Tap = null, Visual? Pressed = null, Visual? Hover = null);
