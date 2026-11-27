using System;

namespace Melora.Island;

public sealed record CalendarEvent(string Title, DateTimeOffset Start, bool AllDay, uint Color);
