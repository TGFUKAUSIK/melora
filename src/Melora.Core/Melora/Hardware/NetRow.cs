namespace Melora.Hardware;

public readonly record struct NetRow(ulong Luid, uint Type, bool Up, bool Hardware, bool Filter, ulong In, ulong Out);
