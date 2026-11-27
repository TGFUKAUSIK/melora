using System;

namespace Melora.App.Desktop;

internal sealed record PlayerCommands(Action PlayPause, Action Next, Action Previous, Action Shuffle, Action<double> Seek);
