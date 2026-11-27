using System;
using System.Buffers.Binary;
using System.Text;

namespace Melora.Keys;

public static class Caf
{
	public static float[]? Read(byte[] b, int rate)
	{
		if (b.Length < 8 || b[0] != 99 || b[1] != 97 || b[2] != 102 || b[3] != 102)
		{
			return null;
		}
		int num = 8;
		double num2 = 0.0;
		uint num3 = 0u;
		uint num4 = 0u;
		uint num5 = 0u;
		bool flag = false;
		while (num + 12 <= b.Length)
		{
			string text = Encoding.ASCII.GetString(b, num, 4);
			long num6 = BinaryPrimitives.ReadInt64BigEndian(b.AsSpan(num + 4));
			num += 12;
			if (text == "desc" && num + 32 <= b.Length)
			{
				num2 = BitConverter.Int64BitsToDouble(BinaryPrimitives.ReadInt64BigEndian(b.AsSpan(num)));
				flag = Encoding.ASCII.GetString(b, num + 8, 4) == "lpcm";
				num3 = BinaryPrimitives.ReadUInt32BigEndian(b.AsSpan(num + 12));
				num4 = BinaryPrimitives.ReadUInt32BigEndian(b.AsSpan(num + 16));
				Math.Max(1u, BinaryPrimitives.ReadUInt32BigEndian(b.AsSpan(num + 24)));
				num5 = BinaryPrimitives.ReadUInt32BigEndian(b.AsSpan(num + 28));
			}
			else if (text == "data")
			{
				if (!flag || num2 <= 0.0 || num4 == 0)
				{
					return null;
				}
				long num7 = ((num6 < 0) ? b.Length : Math.Min(b.Length, num + num6));
				int num8 = num + 4;
				bool flag2 = (num3 & 1) != 0;
				bool flag3 = (num3 & 2) != 0;
				int num9 = (int)num4;
				int num10 = (int)(Math.Max(0L, num7 - num8) / num9);
				if (num9 < Math.Max(1, (int)num5 / 8))
				{
					return null;
				}
				float[] array = new float[num10];
				float[] array2;
				int num11;
				float num12;
				for (int i = 0; i < num10; array2[num11] = num12, i++)
				{
					Span<byte> span = b.AsSpan(num8 + i * num9);
					array2 = array;
					num11 = i;
					if (flag2)
					{
						if (num5 == 32)
						{
							num12 = (flag3 ? BinaryPrimitives.ReadSingleLittleEndian(span) : BinaryPrimitives.ReadSingleBigEndian(span));
							continue;
						}
					}
					else
					{
						switch (num5)
						{
						case 16u:
							num12 = (float)(flag3 ? BinaryPrimitives.ReadInt16LittleEndian(span) : BinaryPrimitives.ReadInt16BigEndian(span)) / 32768f;
							continue;
						case 32u:
							num12 = (float)(flag3 ? BinaryPrimitives.ReadInt32LittleEndian(span) : BinaryPrimitives.ReadInt32BigEndian(span)) / 2.1474836E+09f;
							continue;
						}
					}
					num12 = 0f;
				}
				return Resample(array, num2, rate);
			}
			if (num6 < 0 || num6 > b.Length - num)
			{
				break;
			}
			num += (int)num6;
		}
		return null;
	}

	public static float[] Resample(float[] s, double from, int to)
	{
		if (Math.Abs(from - (double)to) < 0.5 || s.Length == 0)
		{
			return s;
		}
		int num = (int)((double)(s.Length * to) / from);
		float[] array = new float[num];
		for (int i = 0; i < num; i++)
		{
			double num2 = (double)i * from / (double)to;
			int num3 = (int)num2;
			double num4 = num2 - (double)num3;
			array[i] = (float)((double)s[Math.Min(num3, s.Length - 1)] * (1.0 - num4) + (double)s[Math.Min(num3 + 1, s.Length - 1)] * num4);
		}
		return array;
	}
}
