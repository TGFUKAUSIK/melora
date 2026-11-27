using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace Melora.Lyrics;

[JsonSerializable(typeof(LyricsCache.Entry))]
internal sealed class CacheJson : JsonSerializerContext, IJsonTypeInfoResolver
{
	private JsonTypeInfo<double>? _Double;

	private JsonTypeInfo<LyricsCache.Entry>? _Entry;

	private JsonTypeInfo<LyricsCache.Entry.Line>? _Line;

	private JsonTypeInfo<List<LyricsCache.Entry.Line>>? _ListLine;

	private JsonTypeInfo<string>? _String;

	private static readonly JsonSerializerOptions s_defaultOptions = new JsonSerializerOptions();

	private const BindingFlags InstanceMemberBindingFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

	private static readonly JsonEncodedText PropName_status = JsonEncodedText.Encode("status");

	private static readonly JsonEncodedText PropName_lines = JsonEncodedText.Encode("lines");

	private static readonly JsonEncodedText PropName_saved = JsonEncodedText.Encode("saved");

	private static readonly JsonEncodedText PropName_t = JsonEncodedText.Encode("t");

	private static readonly JsonEncodedText PropName_x = JsonEncodedText.Encode("x");

	public JsonTypeInfo<double> Double => _Double ?? (_Double = (JsonTypeInfo<double>)base.Options.GetTypeInfo(typeof(double)));

	public JsonTypeInfo<LyricsCache.Entry> Entry => _Entry ?? (_Entry = (JsonTypeInfo<LyricsCache.Entry>)base.Options.GetTypeInfo(typeof(LyricsCache.Entry)));

	public JsonTypeInfo<LyricsCache.Entry.Line> Line => _Line ?? (_Line = (JsonTypeInfo<LyricsCache.Entry.Line>)base.Options.GetTypeInfo(typeof(LyricsCache.Entry.Line)));

	public JsonTypeInfo<List<LyricsCache.Entry.Line>> ListLine => _ListLine ?? (_ListLine = (JsonTypeInfo<List<LyricsCache.Entry.Line>>)base.Options.GetTypeInfo(typeof(List<LyricsCache.Entry.Line>)));

	public JsonTypeInfo<string> String => _String ?? (_String = (JsonTypeInfo<string>)base.Options.GetTypeInfo(typeof(string)));

	public static CacheJson Default { get; } = new CacheJson(new JsonSerializerOptions(s_defaultOptions));

	protected override JsonSerializerOptions? GeneratedSerializerOptions { get; } = s_defaultOptions;

	private JsonTypeInfo<double> Create_Double(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<double> jsonTypeInfo))
		{
			jsonTypeInfo = JsonMetadataServices.CreateValueInfo<double>(options, JsonMetadataServices.DoubleConverter);
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private JsonTypeInfo<LyricsCache.Entry> Create_Entry(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<LyricsCache.Entry> jsonTypeInfo))
		{
			JsonObjectInfoValues<LyricsCache.Entry> objectInfo = new JsonObjectInfoValues<LyricsCache.Entry>
			{
				ObjectCreator = () => new LyricsCache.Entry(),
				ObjectWithParameterizedConstructorCreator = null,
				PropertyMetadataInitializer = (JsonSerializerContext _) => EntryPropInit(options),
				ConstructorParameterMetadataInitializer = null,
				ConstructorAttributeProviderFactory = () => typeof(LyricsCache.Entry).GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Array.Empty<Type>(), null),
				SerializeHandler = EntrySerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] EntryPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[3];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(LyricsCache.Entry),
			Converter = null,
			Getter = (object obj) => ((LyricsCache.Entry)obj).Status,
			Setter = delegate(object obj, string? value)
			{
				((LyricsCache.Entry)obj).Status = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Status",
			JsonPropertyName = "status",
			AttributeProviderFactory = () => typeof(LyricsCache.Entry).GetProperty("Status", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		array[0].IsGetNullable = false;
		array[0].IsSetNullable = false;
		JsonPropertyInfoValues<List<LyricsCache.Entry.Line>> propertyInfo2 = new JsonPropertyInfoValues<List<LyricsCache.Entry.Line>>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(LyricsCache.Entry),
			Converter = null,
			Getter = (object obj) => ((LyricsCache.Entry)obj).Lines,
			Setter = delegate(object obj, List<LyricsCache.Entry.Line>? value)
			{
				((LyricsCache.Entry)obj).Lines = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Lines",
			JsonPropertyName = "lines",
			AttributeProviderFactory = () => typeof(LyricsCache.Entry).GetProperty("Lines", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(List<LyricsCache.Entry.Line>), Array.Empty<Type>(), null)
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		array[1].IsGetNullable = false;
		array[1].IsSetNullable = false;
		JsonPropertyInfoValues<double> propertyInfo3 = new JsonPropertyInfoValues<double>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(LyricsCache.Entry),
			Converter = null,
			Getter = (object obj) => ((LyricsCache.Entry)obj).Saved,
			Setter = delegate(object obj, double value)
			{
				((LyricsCache.Entry)obj).Saved = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Saved",
			JsonPropertyName = "saved",
			AttributeProviderFactory = () => typeof(LyricsCache.Entry).GetProperty("Saved", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(double), Array.Empty<Type>(), null)
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		return array;
	}

	private void EntrySerializeHandler(Utf8JsonWriter writer, LyricsCache.Entry? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteString(PropName_status, value.Status);
		writer.WritePropertyName(PropName_lines);
		ListLineSerializeHandler(writer, value.Lines);
		writer.WriteNumber(PropName_saved, value.Saved);
		writer.WriteEndObject();
	}

	private JsonTypeInfo<LyricsCache.Entry.Line> Create_Line(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<LyricsCache.Entry.Line> jsonTypeInfo))
		{
			JsonObjectInfoValues<LyricsCache.Entry.Line> objectInfo = new JsonObjectInfoValues<LyricsCache.Entry.Line>
			{
				ObjectCreator = () => new LyricsCache.Entry.Line(),
				ObjectWithParameterizedConstructorCreator = null,
				PropertyMetadataInitializer = (JsonSerializerContext _) => LinePropInit(options),
				ConstructorParameterMetadataInitializer = null,
				ConstructorAttributeProviderFactory = () => typeof(LyricsCache.Entry.Line).GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Array.Empty<Type>(), null),
				SerializeHandler = LineSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] LinePropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[2];
		JsonPropertyInfoValues<double> propertyInfo = new JsonPropertyInfoValues<double>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(LyricsCache.Entry.Line),
			Converter = null,
			Getter = (object obj) => ((LyricsCache.Entry.Line)obj).T,
			Setter = delegate(object obj, double value)
			{
				((LyricsCache.Entry.Line)obj).T = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "T",
			JsonPropertyName = "t",
			AttributeProviderFactory = () => typeof(LyricsCache.Entry.Line).GetProperty("T", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(double), Array.Empty<Type>(), null)
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<string> propertyInfo2 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(LyricsCache.Entry.Line),
			Converter = null,
			Getter = (object obj) => ((LyricsCache.Entry.Line)obj).X,
			Setter = delegate(object obj, string? value)
			{
				((LyricsCache.Entry.Line)obj).X = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "X",
			JsonPropertyName = "x",
			AttributeProviderFactory = () => typeof(LyricsCache.Entry.Line).GetProperty("X", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		array[1].IsGetNullable = false;
		array[1].IsSetNullable = false;
		return array;
	}

	private void LineSerializeHandler(Utf8JsonWriter writer, LyricsCache.Entry.Line? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteNumber(PropName_t, value.T);
		writer.WriteString(PropName_x, value.X);
		writer.WriteEndObject();
	}

	private JsonTypeInfo<List<LyricsCache.Entry.Line>> Create_ListLine(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<List<LyricsCache.Entry.Line>> jsonTypeInfo))
		{
			JsonCollectionInfoValues<List<LyricsCache.Entry.Line>> collectionInfo = new JsonCollectionInfoValues<List<LyricsCache.Entry.Line>>
			{
				ObjectCreator = () => new List<LyricsCache.Entry.Line>(),
				SerializeHandler = ListLineSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateListInfo<List<LyricsCache.Entry.Line>, LyricsCache.Entry.Line>(options, collectionInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private void ListLineSerializeHandler(Utf8JsonWriter writer, List<LyricsCache.Entry.Line>? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartArray();
		for (int i = 0; i < value.Count; i++)
		{
			LineSerializeHandler(writer, value[i]);
		}
		writer.WriteEndArray();
	}

	private JsonTypeInfo<string> Create_String(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<string> jsonTypeInfo))
		{
			jsonTypeInfo = JsonMetadataServices.CreateValueInfo<string>(options, JsonMetadataServices.StringConverter);
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	public CacheJson()
		: base(null)
	{
	}

	public CacheJson(JsonSerializerOptions options)
		: base(options)
	{
	}

	private static bool TryGetTypeInfoForRuntimeCustomConverter<TJsonMetadataType>(JsonSerializerOptions options, out JsonTypeInfo<TJsonMetadataType> jsonTypeInfo)
	{
		JsonConverter runtimeConverterForType = GetRuntimeConverterForType(typeof(TJsonMetadataType), options);
		if (runtimeConverterForType != null)
		{
			jsonTypeInfo = JsonMetadataServices.CreateValueInfo<TJsonMetadataType>(options, runtimeConverterForType);
			return true;
		}
		jsonTypeInfo = null;
		return false;
	}

	private static JsonConverter? GetRuntimeConverterForType(Type type, JsonSerializerOptions options)
	{
		for (int i = 0; i < options.Converters.Count; i++)
		{
			JsonConverter jsonConverter = options.Converters[i];
			if (jsonConverter != null && jsonConverter.CanConvert(type))
			{
				return ExpandConverter(type, jsonConverter, options, validateCanConvert: false);
			}
		}
		return null;
	}

	private static JsonConverter ExpandConverter(Type type, JsonConverter converter, JsonSerializerOptions options, bool validateCanConvert = true)
	{
		if (validateCanConvert && !converter.CanConvert(type))
		{
			throw new InvalidOperationException($"The converter '{converter.GetType()}' is not compatible with the type '{type}'.");
		}
		if (converter is JsonConverterFactory jsonConverterFactory)
		{
			converter = jsonConverterFactory.CreateConverter(type, options);
			if (converter == null || converter is JsonConverterFactory)
			{
				throw new InvalidOperationException($"The converter '{jsonConverterFactory.GetType()}' cannot return null or a JsonConverterFactory instance.");
			}
		}
		return converter;
	}

	public override JsonTypeInfo? GetTypeInfo(Type type)
	{
		base.Options.TryGetTypeInfo(type, out JsonTypeInfo typeInfo);
		return typeInfo;
	}

	JsonTypeInfo? IJsonTypeInfoResolver.GetTypeInfo(Type type, JsonSerializerOptions options)
	{
		if (type == typeof(double))
		{
			return Create_Double(options);
		}
		if (type == typeof(LyricsCache.Entry))
		{
			return Create_Entry(options);
		}
		if (type == typeof(LyricsCache.Entry.Line))
		{
			return Create_Line(options);
		}
		if (type == typeof(List<LyricsCache.Entry.Line>))
		{
			return Create_ListLine(options);
		}
		if (type == typeof(string))
		{
			return Create_String(options);
		}
		return null;
	}
}
