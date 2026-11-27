using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text.Json;
using Melora.Diagnostics;
using Vortice.DXGI;
using Vortice.Direct3D11;

namespace Melora.Rendering.Live;

public sealed class LiveModel : IDisposable
{
	public readonly record struct Part(int Offset, int Count, ID3D11ShaderResourceView? Texture, ID3D11ShaderResourceView? Normals);

	private readonly List<LiveTexture> textures;

	public ID3D11Buffer VertexBuffer { get; }

	public ID3D11ShaderResourceView Vertices { get; }

	public ID3D11Buffer Indices { get; }

	public IReadOnlyList<Part> Parts { get; }

	public Vector3 Centre { get; }

	public float Height { get; }

	public int IndexCount { get; }

	private LiveModel(ID3D11Buffer vb, ID3D11ShaderResourceView vertices, ID3D11Buffer ib, List<Part> parts, Vector3 centre, float height, int indexCount, List<LiveTexture> textures)
	{
		VertexBuffer = vb;
		Vertices = vertices;
		Indices = ib;
		Parts = parts;
		Centre = centre;
		Height = height;
		IndexCount = indexCount;
		this.textures = textures;
	}

	public void Draw(LiveGpu gpu, int slot = 0, int textureSlot = -1, int normalSlot = -1)
	{
		ID3D11DeviceContext context = gpu.Context;
		context.VSSetShaderResource((uint)slot, Vertices);
		context.IASetIndexBuffer(Indices, Format.R32_UInt, 0u);
		foreach (Part part in Parts)
		{
			if (textureSlot >= 0)
			{
				context.PSSetShaderResource((uint)textureSlot, part.Texture ?? gpu.White);
			}
			if (normalSlot >= 0)
			{
				context.PSSetShaderResource((uint)normalSlot, part.Normals ?? gpu.FlatNormal);
			}
			context.DrawIndexed((uint)part.Count, (uint)part.Offset, 0);
		}
	}

	public static LiveModel Load(LiveGpu gpu, string path)
	{
		byte[] data = File.ReadAllBytes(path);
		if (data.Length <= 20 || data[0] != 103 || data[1] != 108 || data[2] != 84 || data[3] != 70)
		{
			throw new InvalidDataException("not a binary glTF file");
		}
		int i = 12;
		JsonDocument jsonDocument = null;
		ArraySegment<byte> bin = default(ArraySegment<byte>);
		int num;
		for (; i + 8 <= data.Length; i += 8 + num)
		{
			num = U(i);
			int num2 = U(i + 4);
			ArraySegment<byte> arraySegment = new ArraySegment<byte>(data, i + 8, Math.Min(num, data.Length - i - 8));
			if (num2 == 1313821514)
			{
				jsonDocument = JsonDocument.Parse((ReadOnlyMemory<byte>)arraySegment, default(JsonDocumentOptions));
			}
			if (num2 == 5130562)
			{
				bin = arraySegment;
			}
		}
		if (jsonDocument == null)
		{
			throw new InvalidDataException("no JSON chunk");
		}
		JsonElement accessors;
		JsonElement views;
		JsonElement images;
		JsonElement textureList;
		JsonElement materials;
		Dictionary<int, LiveTexture> loaded;
		List<LiveTexture> made;
		using (JsonDocument jsonDocument2 = jsonDocument)
		{
			JsonElement rootElement = jsonDocument2.RootElement;
			if (rootElement.TryGetProperty("extensionsRequired", out var value) && value.GetArrayLength() > 0)
			{
				throw new InvalidDataException($"the model needs {value}");
			}
			accessors = rootElement.GetProperty("accessors");
			views = rootElement.GetProperty("bufferViews");
			JsonElement property = rootElement.GetProperty("meshes");
			JsonElement value3;
			JsonElement jsonElement;
			if (!rootElement.TryGetProperty("images", out var value2))
			{
				value3 = default(JsonElement);
				jsonElement = value3;
			}
			else
			{
				jsonElement = value2;
			}
			images = jsonElement;
			JsonElement jsonElement2;
			if (!rootElement.TryGetProperty("textures", out var value4))
			{
				value3 = default(JsonElement);
				jsonElement2 = value3;
			}
			else
			{
				jsonElement2 = value4;
			}
			textureList = jsonElement2;
			JsonElement jsonElement3;
			if (!rootElement.TryGetProperty("materials", out var value5))
			{
				value3 = default(JsonElement);
				jsonElement3 = value3;
			}
			else
			{
				jsonElement3 = value5;
			}
			materials = jsonElement3;
			loaded = new Dictionary<int, LiveTexture>();
			made = new List<LiveTexture>();
			Float4x4 float4x = Float4x4.Identity;
			if (rootElement.TryGetProperty("nodes", out var value6))
			{
				foreach (JsonElement item4 in value6.EnumerateArray())
				{
					JsonElement mx;
					if (item4.TryGetProperty("mesh", out value3))
					{
						if (item4.TryGetProperty("matrix", out mx) && mx.GetArrayLength() == 16)
						{
							float4x = new Float4x4(new Vector4(M(0), M(1), M(2), M(3)), new Vector4(M(4), M(5), M(6), M(7)), new Vector4(M(8), M(9), M(10), M(11)), new Vector4(M(12), M(13), M(14), M(15)));
							break;
						}
						JsonElement value7;
						Vector3 t = (item4.TryGetProperty("translation", out value7) ? new Vector3((float)value7[0].GetDouble(), (float)value7[1].GetDouble(), (float)value7[2].GetDouble()) : Vector3.Zero);
						JsonElement value8;
						Quaternion q = (item4.TryGetProperty("rotation", out value8) ? new Quaternion((float)value8[0].GetDouble(), (float)value8[1].GetDouble(), (float)value8[2].GetDouble(), (float)value8[3].GetDouble()) : Quaternion.Identity);
						JsonElement value9;
						Vector3 s = (item4.TryGetProperty("scale", out value9) ? new Vector3((float)value9[0].GetDouble(), (float)value9[1].GetDouble(), (float)value9[2].GetDouble()) : Vector3.One);
						float4x = Float4x4.Translation(t) * Float4x4.Rotation(q) * Float4x4.Scale(s);
						break;
					}
					float M(int index)
					{
						return (float)mx[index].GetDouble();
					}
				}
			}
			List<Vector4> list = new List<Vector4>();
			List<uint> list2 = new List<uint>();
			List<(int, int, int)> list3 = new List<(int, int, int)>();
			Vector3 vector = new Vector3(float.MaxValue);
			Vector3 vector2 = -vector;
			foreach (JsonElement item5 in property.EnumerateArray())
			{
				if (!item5.TryGetProperty("primitives", out var value10))
				{
					continue;
				}
				foreach (JsonElement item6 in value10.EnumerateArray())
				{
					if (!item6.TryGetProperty("attributes", out var value11) || !value11.TryGetProperty("POSITION", out var value12))
					{
						continue;
					}
					float[] array = Floats(value12.GetInt32(), 3);
					if (array == null)
					{
						continue;
					}
					int num3 = array.Length / 3;
					JsonElement value13;
					float[] array2 = (value11.TryGetProperty("NORMAL", out value13) ? Floats(value13.GetInt32(), 3) : null);
					JsonElement value14;
					float[] array3 = (value11.TryGetProperty("TEXCOORD_0", out value14) ? Floats(value14.GetInt32(), 2) : null);
					uint first = (uint)(list.Count / 3);
					for (int j = 0; j < num3; j++)
					{
						Vector4 vector3 = float4x * new Vector4(array[j * 3], array[j * 3 + 1], array[j * 3 + 2], 1f);
						Vector3 vector4 = new Vector3(vector3.X, vector3.Y, vector3.Z);
						Vector3 value15 = Vector3.UnitY;
						if (array2 != null)
						{
							Vector4 vector5 = float4x * new Vector4(array2[j * 3], array2[j * 3 + 1], array2[j * 3 + 2], 0f);
							value15 = Vector3.Normalize(new Vector3(vector5.X, vector5.Y, vector5.Z));
						}
						Vector2 vector6 = ((array3 != null) ? new Vector2(array3[j * 2], array3[j * 2 + 1]) : Vector2.Zero);
						list.Add(new Vector4(vector4, 1f));
						list.Add(new Vector4(value15, 0f));
						list.Add(new Vector4(vector6.X, vector6.Y, 0f, 0f));
						vector = Vector3.Min(vector, vector4);
						vector2 = Vector3.Max(vector2, vector4);
					}
					uint[] array5;
					if (item6.TryGetProperty("indices", out var value16))
					{
						uint[] array4 = Ints(value16.GetInt32());
						if (array4 != null)
						{
							array5 = array4;
							goto IL_0720;
						}
					}
					array5 = (from k in Enumerable.Range(0, num3)
						select (uint)k).ToArray();
					goto IL_0720;
					IL_0720:
					uint[] array6 = array5;
					list3.Add((list2.Count, array6.Length, item6.TryGetProperty("material", out var value17) ? value17.GetInt32() : (-1)));
					list2.AddRange(array6.Select((uint k) => k + first));
				}
			}
			if (list.Count == 0 || list2.Count == 0)
			{
				throw new InvalidDataException("no triangles");
			}
			(ID3D11Buffer Buffer, ID3D11ShaderResourceView View) tuple = gpu.StructuredBuffer(list.ToArray(), 16);
			ID3D11Buffer item = tuple.Buffer;
			ID3D11ShaderResourceView item2 = tuple.View;
			ID3D11Buffer ib = gpu.Device.CreateBuffer((ReadOnlySpan<uint>)list2.ToArray(), new BufferDescription((uint)(list2.Count * 4), BindFlags.IndexBuffer, ResourceUsage.Immutable));
			List<Part> parts = list3.Select<(int, int, int), Part>(((int Offset, int Count, int Material) p) => new Part(p.Offset, p.Count, Texture(p.Material, normals: false), Texture(p.Material, normals: true))).ToList();
			Vector3 vector7 = vector2 - vector;
			return new LiveModel(item, item2, ib, parts, (vector + vector2) / 2f, MathF.Max(vector7.Y, MathF.Max(vector7.X, vector7.Z)), list2.Count, made);
		}
		float[]? Floats(int index, int width)
		{
			if (index < 0 || index >= accessors.GetArrayLength())
			{
				return null;
			}
			JsonElement e = accessors[index];
			if (Int(e, "componentType") == 5126)
			{
				(ArraySegment<byte>, int)? tuple2 = View(Int(e, "bufferView", -1));
				if (tuple2.HasValue)
				{
					(ArraySegment<byte>, int) valueOrDefault = tuple2.GetValueOrDefault();
					int num4 = Int(e, "count");
					int num5 = Int(e, "byteOffset");
					int num6 = ((valueOrDefault.Item2 > 0) ? valueOrDefault.Item2 : (width * 4));
					float[] array7 = new float[num4 * width];
					ArraySegment<byte> item3 = valueOrDefault.Item1;
					for (int k = 0; k < num4; k++)
					{
						for (int l = 0; l < width; l++)
						{
							int num7 = num5 + k * num6 + l * 4;
							if (num7 + 4 <= item3.Count)
							{
								array7[k * width + l] = BitConverter.ToSingle(item3.Array, item3.Offset + num7);
							}
						}
					}
					return array7;
				}
			}
			return null;
		}
		static int Int(JsonElement e, string name, int fallback = 0)
		{
			if (!e.TryGetProperty(name, out var value18) || !value18.TryGetInt32(out var value19))
			{
				return fallback;
			}
			return value19;
		}
		uint[]? Ints(int index)
		{
			if (index < 0 || index >= accessors.GetArrayLength())
			{
				return null;
			}
			JsonElement e = accessors[index];
			(ArraySegment<byte>, int)? tuple2 = View(Int(e, "bufferView", -1));
			if (!tuple2.HasValue)
			{
				return null;
			}
			(ArraySegment<byte>, int) valueOrDefault = tuple2.GetValueOrDefault();
			int num4 = Int(e, "count");
			int num5 = Int(e, "byteOffset");
			int num6 = Int(e, "componentType");
			ArraySegment<byte> item3 = valueOrDefault.Item1;
			uint[] array7 = new uint[num4];
			for (int k = 0; k < num4; k++)
			{
				uint[] array8 = array7;
				int num7 = k;
				array8[num7] = num6 switch
				{
					5125 => BitConverter.ToUInt32(item3.Array, item3.Offset + num5 + k * 4), 
					5123 => BitConverter.ToUInt16(item3.Array, item3.Offset + num5 + k * 2), 
					_ => item3.Array[item3.Offset + num5 + k], 
				};
			}
			return array7;
		}
		ID3D11ShaderResourceView? Texture(int material, bool normals)
		{
			if (materials.ValueKind != JsonValueKind.Array || material < 0 || material >= materials.GetArrayLength())
			{
				return null;
			}
			JsonElement jsonElement4 = materials[material];
			JsonElement value18;
			JsonElement value19;
			if (normals)
			{
				if (!jsonElement4.TryGetProperty("normalTexture", out value18))
				{
					return null;
				}
			}
			else if (!jsonElement4.TryGetProperty("pbrMetallicRoughness", out value19) || !value19.TryGetProperty("baseColorTexture", out value18))
			{
				return null;
			}
			int num4 = Int(value18, "index", -1);
			if (textureList.ValueKind != JsonValueKind.Array || num4 < 0 || num4 >= textureList.GetArrayLength())
			{
				return null;
			}
			int num5 = Int(textureList[num4], "source", -1);
			if (images.ValueKind != JsonValueKind.Array || num5 < 0 || num5 >= images.GetArrayLength())
			{
				return null;
			}
			if (loaded.TryGetValue(num5, out LiveTexture value20))
			{
				return value20.View;
			}
			(ArraySegment<byte>, int)? tuple2 = View(Int(images[num5], "bufferView", -1));
			if (!tuple2.HasValue)
			{
				return null;
			}
			(ArraySegment<byte>, int) valueOrDefault = tuple2.GetValueOrDefault();
			try
			{
				value20 = LiveTexture.FromBytes(gpu, valueOrDefault.Item1.ToArray());
				loaded[num5] = value20;
				made.Add(value20);
				return value20.View;
			}
			catch (Exception ex)
			{
				Log.Warn($"live wallpaper: {Path.GetFileName(path)}'s picture {num5}: {ex.Message}");
				return null;
			}
		}
		int U(int at)
		{
			return BitConverter.ToInt32(data, at);
		}
		(ArraySegment<byte> Data, int Stride)? View(int index)
		{
			if (index < 0 || index >= views.GetArrayLength())
			{
				return null;
			}
			JsonElement e = views[index];
			int num4 = Int(e, "byteOffset");
			int num5 = Int(e, "byteLength");
			if (num4 + num5 > bin.Count)
			{
				return null;
			}
			return (bin.Slice(num4, num5), Int(e, "byteStride"));
		}
	}

	public void Dispose()
	{
		foreach (LiveTexture texture in textures)
		{
			texture.Dispose();
		}
		Vertices.Dispose();
		VertexBuffer.Dispose();
		Indices.Dispose();
	}
}
