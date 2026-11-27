using System;
using Vortice.Direct2D1;

namespace Melora.App.Desktop;

internal sealed record ClockPiece(string Name, double X, double Y, double Width, double Height, string Key, Action<ID2D1DeviceContext> Paint);
