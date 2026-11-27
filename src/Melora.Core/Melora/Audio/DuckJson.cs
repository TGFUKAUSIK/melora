using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace Melora.Audio;

[JsonSerializable(typeof(SavedDuck))]
internal sealed class DuckJson : JsonSerializerContext, IJsonTypeInfoResolver
{
	private JsonTypeInfo<double>? _Double;

	private JsonTypeInfo<DuckedApp>? _DuckedApp;

	private JsonTypeInfo<SavedDuck>? _SavedDuck;

	private JsonTypeInfo<List<DuckedApp>>? _ListDuckedApp;

	private JsonTypeInfo<DateTimeOffset>? _DateTimeOffset;

	private JsonTypeInfo<string>? _String;

	private static readonly JsonSerializerOptions s_defaultOptions = new JsonSerializerOptions();

	private const BindingFlags InstanceMemberBindingFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

	private static readonly JsonEncodedText PropName_key = JsonEncodedText.Encode("key");

	private static readonly JsonEncodedText PropName_before = JsonEncodedText.Encode("before");

	private static readonly JsonEncodedText PropName_ducked = JsonEncodedText.Encode("ducked");

	private static readonly JsonEncodedText PropName_at = JsonEncodedText.Encode("at");

	private static readonly JsonEncodedText PropName_apps = JsonEncodedText.Encode("apps");

	public JsonTypeInfo<double> Double => _Double ?? (_Double = (JsonTypeInfo<double>)base.Options.GetTypeInfo(typeof(double)));

	public JsonTypeInfo<DuckedApp> DuckedApp => _DuckedApp ?? (_DuckedApp = (JsonTypeInfo<DuckedApp>)base.Options.GetTypeInfo(typeof(DuckedApp)));

	public JsonTypeInfo<SavedDuck> SavedDuck => _SavedDuck ?? (_SavedDuck = (JsonTypeInfo<SavedDuck>)base.Options.GetTypeInfo(typeof(SavedDuck)));

	public JsonTypeInfo<List<DuckedApp>> ListDuckedApp => _ListDuckedApp ?? (_ListDuckedApp = (JsonTypeInfo<List<DuckedApp>>)base.Options.GetTypeInfo(typeof(List<DuckedApp>)));

	public JsonTypeInfo<DateTimeOffset> DateTimeOffset => _DateTimeOffset ?? (_DateTimeOffset = (JsonTypeInfo<DateTimeOffset>)base.Options.GetTypeInfo(typeof(DateTimeOffset)));

	public JsonTypeInfo<string> String => _String ?? (_String = (JsonTypeInfo<string>)base.Options.GetTypeInfo(typeof(string)));

	public static DuckJson Default { get; } = new DuckJson(new JsonSerializerOptions(s_defaultOptions));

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

	private JsonTypeInfo<DuckedApp> Create_DuckedApp(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<DuckedApp> jsonTypeInfo))
		{
			JsonObjectInfoValues<DuckedApp> objectInfo = new JsonObjectInfoValues<DuckedApp>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new DuckedApp((string)args[0], (double)args[1], (double)args[2]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => DuckedAppPropInit(options),
				ConstructorParameterMetadataInitializer = DuckedAppCtorParamInit,
				ConstructorAttributeProviderFactory = () => typeof(DuckedApp).GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[3]
				{
					typeof(string),
					typeof(double),
					typeof(double)
				}, null),
				SerializeHandler = DuckedAppSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] DuckedAppPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[3];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(DuckedApp),
			Converter = null,
			Getter = (object obj) => ((DuckedApp)obj).Key,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Key",
			JsonPropertyName = "key",
			AttributeProviderFactory = () => typeof(DuckedApp).GetProperty("Key", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		array[0].IsGetNullable = false;
		array[0].IsSetNullable = false;
		JsonPropertyInfoValues<double> propertyInfo2 = new JsonPropertyInfoValues<double>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(DuckedApp),
			Converter = null,
			Getter = (object obj) => ((DuckedApp)obj).Before,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Before",
			JsonPropertyName = "before",
			AttributeProviderFactory = () => typeof(DuckedApp).GetProperty("Before", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(double), Array.Empty<Type>(), null)
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		JsonPropertyInfoValues<double> propertyInfo3 = new JsonPropertyInfoValues<double>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(DuckedApp),
			Converter = null,
			Getter = (object obj) => ((DuckedApp)obj).Ducked,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Ducked",
			JsonPropertyName = "ducked",
			AttributeProviderFactory = () => typeof(DuckedApp).GetProperty("Ducked", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(double), Array.Empty<Type>(), null)
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		return array;
	}

	private void DuckedAppSerializeHandler(Utf8JsonWriter writer, DuckedApp? value)
	{
		if ((object)value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteString(PropName_key, value.Key);
		writer.WriteNumber(PropName_before, value.Before);
		writer.WriteNumber(PropName_ducked, value.Ducked);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] DuckedAppCtorParamInit()
	{
		return new JsonParameterInfoValues[3]
		{
			new JsonParameterInfoValues
			{
				Name = "Key",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "Before",
				ParameterType = typeof(double),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "Ducked",
				ParameterType = typeof(double),
				Position = 2,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			}
		};
	}

	private JsonTypeInfo<SavedDuck> Create_SavedDuck(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<SavedDuck> jsonTypeInfo))
		{
			JsonObjectInfoValues<SavedDuck> objectInfo = new JsonObjectInfoValues<SavedDuck>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new SavedDuck((DateTimeOffset)args[0], (List<DuckedApp>)args[1]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => SavedDuckPropInit(options),
				ConstructorParameterMetadataInitializer = SavedDuckCtorParamInit,
				ConstructorAttributeProviderFactory = () => typeof(SavedDuck).GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[2]
				{
					typeof(DateTimeOffset),
					typeof(List<DuckedApp>)
				}, null),
				SerializeHandler = SavedDuckSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] SavedDuckPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[2];
		JsonPropertyInfoValues<DateTimeOffset> propertyInfo = new JsonPropertyInfoValues<DateTimeOffset>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(SavedDuck),
			Converter = null,
			Getter = (object obj) => ((SavedDuck)obj).At,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "At",
			JsonPropertyName = "at",
			AttributeProviderFactory = () => typeof(SavedDuck).GetProperty("At", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(DateTimeOffset), Array.Empty<Type>(), null)
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<List<DuckedApp>> propertyInfo2 = new JsonPropertyInfoValues<List<DuckedApp>>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(SavedDuck),
			Converter = null,
			Getter = (object obj) => ((SavedDuck)obj).Apps,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Apps",
			JsonPropertyName = "apps",
			AttributeProviderFactory = () => typeof(SavedDuck).GetProperty("Apps", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(List<DuckedApp>), Array.Empty<Type>(), null)
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		array[1].IsGetNullable = false;
		array[1].IsSetNullable = false;
		return array;
	}

	private void SavedDuckSerializeHandler(Utf8JsonWriter writer, SavedDuck? value)
	{
		if ((object)value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteString(PropName_at, value.At);
		writer.WritePropertyName(PropName_apps);
		ListDuckedAppSerializeHandler(writer, value.Apps);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] SavedDuckCtorParamInit()
	{
		return new JsonParameterInfoValues[2]
		{
			new JsonParameterInfoValues
			{
				Name = "At",
				ParameterType = typeof(DateTimeOffset),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "Apps",
				ParameterType = typeof(List<DuckedApp>),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			}
		};
	}

	private JsonTypeInfo<List<DuckedApp>> Create_ListDuckedApp(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<List<DuckedApp>> jsonTypeInfo))
		{
			JsonCollectionInfoValues<List<DuckedApp>> collectionInfo = new JsonCollectionInfoValues<List<DuckedApp>>
			{
				ObjectCreator = () => new List<DuckedApp>(),
				SerializeHandler = ListDuckedAppSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateListInfo<List<DuckedApp>, DuckedApp>(options, collectionInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private void ListDuckedAppSerializeHandler(Utf8JsonWriter writer, List<DuckedApp>? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartArray();
		for (int i = 0; i < value.Count; i++)
		{
			DuckedAppSerializeHandler(writer, value[i]);
		}
		writer.WriteEndArray();
	}

	private JsonTypeInfo<DateTimeOffset> Create_DateTimeOffset(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<DateTimeOffset> jsonTypeInfo))
		{
			jsonTypeInfo = JsonMetadataServices.CreateValueInfo<DateTimeOffset>(options, JsonMetadataServices.DateTimeOffsetConverter);
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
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

	public DuckJson()
		: base(null)
	{
	}

	public DuckJson(JsonSerializerOptions options)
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
		if (type == typeof(DuckedApp))
		{
			return Create_DuckedApp(options);
		}
		if (type == typeof(SavedDuck))
		{
			return Create_SavedDuck(options);
		}
		if (type == typeof(List<DuckedApp>))
		{
			return Create_ListDuckedApp(options);
		}
		if (type == typeof(DateTimeOffset))
		{
			return Create_DateTimeOffset(options);
		}
		if (type == typeof(string))
		{
			return Create_String(options);
		}
		return null;
	}
}
