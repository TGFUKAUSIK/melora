using System;
using System.CodeDom.Compiler;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace Melora.ScreenSaver;

[JsonSerializable(typeof(ScreenSaverBefore))]
internal sealed class ScreenSaverJson : JsonSerializerContext, IJsonTypeInfoResolver
{
	private JsonTypeInfo<bool>? _Boolean;

	private JsonTypeInfo<ScreenSaverBefore>? _ScreenSaverBefore;

	private JsonTypeInfo<ScreenSaverLive>? _ScreenSaverLive;

	private JsonTypeInfo<ScreenSaverValues>? _ScreenSaverValues;

	private JsonTypeInfo<int>? _Int32;

	private JsonTypeInfo<string>? _String;

	private static readonly JsonSerializerOptions s_defaultOptions = new JsonSerializerOptions();

	private const BindingFlags InstanceMemberBindingFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

	private static readonly JsonEncodedText PropName_values = JsonEncodedText.Encode("values");

	private static readonly JsonEncodedText PropName_live = JsonEncodedText.Encode("live");

	private static readonly JsonEncodedText PropName_active = JsonEncodedText.Encode("active");

	private static readonly JsonEncodedText PropName_timeOut = JsonEncodedText.Encode("timeOut");

	private static readonly JsonEncodedText PropName_secure = JsonEncodedText.Encode("secure");

	private static readonly JsonEncodedText PropName_exe = JsonEncodedText.Encode("exe");

	public JsonTypeInfo<bool> Boolean => _Boolean ?? (_Boolean = (JsonTypeInfo<bool>)base.Options.GetTypeInfo(typeof(bool)));

	public JsonTypeInfo<ScreenSaverBefore> ScreenSaverBefore => _ScreenSaverBefore ?? (_ScreenSaverBefore = (JsonTypeInfo<ScreenSaverBefore>)base.Options.GetTypeInfo(typeof(ScreenSaverBefore)));

	public JsonTypeInfo<ScreenSaverLive> ScreenSaverLive => _ScreenSaverLive ?? (_ScreenSaverLive = (JsonTypeInfo<ScreenSaverLive>)base.Options.GetTypeInfo(typeof(ScreenSaverLive)));

	public JsonTypeInfo<ScreenSaverValues> ScreenSaverValues => _ScreenSaverValues ?? (_ScreenSaverValues = (JsonTypeInfo<ScreenSaverValues>)base.Options.GetTypeInfo(typeof(ScreenSaverValues)));

	public JsonTypeInfo<int> Int32 => _Int32 ?? (_Int32 = (JsonTypeInfo<int>)base.Options.GetTypeInfo(typeof(int)));

	public JsonTypeInfo<string> String => _String ?? (_String = (JsonTypeInfo<string>)base.Options.GetTypeInfo(typeof(string)));

	public static ScreenSaverJson Default { get; } = new ScreenSaverJson(new JsonSerializerOptions(s_defaultOptions));

	protected override JsonSerializerOptions? GeneratedSerializerOptions { get; } = s_defaultOptions;

	private JsonTypeInfo<bool> Create_Boolean(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<bool> jsonTypeInfo))
		{
			jsonTypeInfo = JsonMetadataServices.CreateValueInfo<bool>(options, JsonMetadataServices.BooleanConverter);
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private JsonTypeInfo<ScreenSaverBefore> Create_ScreenSaverBefore(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<ScreenSaverBefore> jsonTypeInfo))
		{
			JsonObjectInfoValues<ScreenSaverBefore> objectInfo = new JsonObjectInfoValues<ScreenSaverBefore>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new ScreenSaverBefore((ScreenSaverValues)args[0], (ScreenSaverLive)args[1]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => ScreenSaverBeforePropInit(options),
				ConstructorParameterMetadataInitializer = ScreenSaverBeforeCtorParamInit,
				ConstructorAttributeProviderFactory = () => typeof(ScreenSaverBefore).GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[2]
				{
					typeof(ScreenSaverValues),
					typeof(ScreenSaverLive)
				}, null),
				SerializeHandler = ScreenSaverBeforeSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] ScreenSaverBeforePropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[2];
		JsonPropertyInfoValues<ScreenSaverValues> propertyInfo = new JsonPropertyInfoValues<ScreenSaverValues>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(ScreenSaverBefore),
			Converter = null,
			Getter = (object obj) => ((ScreenSaverBefore)obj).Values,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Values",
			JsonPropertyName = "values",
			AttributeProviderFactory = () => typeof(ScreenSaverBefore).GetProperty("Values", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(ScreenSaverValues), Array.Empty<Type>(), null)
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		array[0].IsGetNullable = false;
		array[0].IsSetNullable = false;
		JsonPropertyInfoValues<ScreenSaverLive> propertyInfo2 = new JsonPropertyInfoValues<ScreenSaverLive>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(ScreenSaverBefore),
			Converter = null,
			Getter = (object obj) => ((ScreenSaverBefore)obj).Live,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Live",
			JsonPropertyName = "live",
			AttributeProviderFactory = () => typeof(ScreenSaverBefore).GetProperty("Live", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(ScreenSaverLive), Array.Empty<Type>(), null)
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		array[1].IsGetNullable = false;
		array[1].IsSetNullable = false;
		return array;
	}

	private void ScreenSaverBeforeSerializeHandler(Utf8JsonWriter writer, ScreenSaverBefore? value)
	{
		if ((object)value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WritePropertyName(PropName_values);
		ScreenSaverValuesSerializeHandler(writer, value.Values);
		writer.WritePropertyName(PropName_live);
		ScreenSaverLiveSerializeHandler(writer, value.Live);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] ScreenSaverBeforeCtorParamInit()
	{
		return new JsonParameterInfoValues[2]
		{
			new JsonParameterInfoValues
			{
				Name = "Values",
				ParameterType = typeof(ScreenSaverValues),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "Live",
				ParameterType = typeof(ScreenSaverLive),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			}
		};
	}

	private JsonTypeInfo<ScreenSaverLive> Create_ScreenSaverLive(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<ScreenSaverLive> jsonTypeInfo))
		{
			JsonObjectInfoValues<ScreenSaverLive> objectInfo = new JsonObjectInfoValues<ScreenSaverLive>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new ScreenSaverLive((bool)args[0], (int)args[1], (bool)args[2]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => ScreenSaverLivePropInit(options),
				ConstructorParameterMetadataInitializer = ScreenSaverLiveCtorParamInit,
				ConstructorAttributeProviderFactory = () => typeof(ScreenSaverLive).GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[3]
				{
					typeof(bool),
					typeof(int),
					typeof(bool)
				}, null),
				SerializeHandler = ScreenSaverLiveSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] ScreenSaverLivePropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[3];
		JsonPropertyInfoValues<bool> propertyInfo = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(ScreenSaverLive),
			Converter = null,
			Getter = (object obj) => ((ScreenSaverLive)obj).Active,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Active",
			JsonPropertyName = "active",
			AttributeProviderFactory = () => typeof(ScreenSaverLive).GetProperty("Active", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<int> propertyInfo2 = new JsonPropertyInfoValues<int>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(ScreenSaverLive),
			Converter = null,
			Getter = (object obj) => ((ScreenSaverLive)obj).TimeOutSeconds,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "TimeOutSeconds",
			JsonPropertyName = "timeOut",
			AttributeProviderFactory = () => typeof(ScreenSaverLive).GetProperty("TimeOutSeconds", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(int), Array.Empty<Type>(), null)
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		JsonPropertyInfoValues<bool> propertyInfo3 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(ScreenSaverLive),
			Converter = null,
			Getter = (object obj) => ((ScreenSaverLive)obj).Secure,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Secure",
			JsonPropertyName = "secure",
			AttributeProviderFactory = () => typeof(ScreenSaverLive).GetProperty("Secure", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		return array;
	}

	private void ScreenSaverLiveSerializeHandler(Utf8JsonWriter writer, ScreenSaverLive? value)
	{
		if ((object)value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteBoolean(PropName_active, value.Active);
		writer.WriteNumber(PropName_timeOut, value.TimeOutSeconds);
		writer.WriteBoolean(PropName_secure, value.Secure);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] ScreenSaverLiveCtorParamInit()
	{
		return new JsonParameterInfoValues[3]
		{
			new JsonParameterInfoValues
			{
				Name = "Active",
				ParameterType = typeof(bool),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "TimeOutSeconds",
				ParameterType = typeof(int),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "Secure",
				ParameterType = typeof(bool),
				Position = 2,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			}
		};
	}

	private JsonTypeInfo<ScreenSaverValues> Create_ScreenSaverValues(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<ScreenSaverValues> jsonTypeInfo))
		{
			JsonObjectInfoValues<ScreenSaverValues> objectInfo = new JsonObjectInfoValues<ScreenSaverValues>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new ScreenSaverValues((string)args[0], (string)args[1], (string)args[2], (string)args[3]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => ScreenSaverValuesPropInit(options),
				ConstructorParameterMetadataInitializer = ScreenSaverValuesCtorParamInit,
				ConstructorAttributeProviderFactory = () => typeof(ScreenSaverValues).GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[4]
				{
					typeof(string),
					typeof(string),
					typeof(string),
					typeof(string)
				}, null),
				SerializeHandler = ScreenSaverValuesSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] ScreenSaverValuesPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[4];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(ScreenSaverValues),
			Converter = null,
			Getter = (object obj) => ((ScreenSaverValues)obj).Exe,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Exe",
			JsonPropertyName = "exe",
			AttributeProviderFactory = () => typeof(ScreenSaverValues).GetProperty("Exe", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<string> propertyInfo2 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(ScreenSaverValues),
			Converter = null,
			Getter = (object obj) => ((ScreenSaverValues)obj).Active,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Active",
			JsonPropertyName = "active",
			AttributeProviderFactory = () => typeof(ScreenSaverValues).GetProperty("Active", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		JsonPropertyInfoValues<string> propertyInfo3 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(ScreenSaverValues),
			Converter = null,
			Getter = (object obj) => ((ScreenSaverValues)obj).TimeOut,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "TimeOut",
			JsonPropertyName = "timeOut",
			AttributeProviderFactory = () => typeof(ScreenSaverValues).GetProperty("TimeOut", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		JsonPropertyInfoValues<string> propertyInfo4 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(ScreenSaverValues),
			Converter = null,
			Getter = (object obj) => ((ScreenSaverValues)obj).Secure,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Secure",
			JsonPropertyName = "secure",
			AttributeProviderFactory = () => typeof(ScreenSaverValues).GetProperty("Secure", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[3] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo4);
		return array;
	}

	private void ScreenSaverValuesSerializeHandler(Utf8JsonWriter writer, ScreenSaverValues? value)
	{
		if ((object)value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteString(PropName_exe, value.Exe);
		writer.WriteString(PropName_active, value.Active);
		writer.WriteString(PropName_timeOut, value.TimeOut);
		writer.WriteString(PropName_secure, value.Secure);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] ScreenSaverValuesCtorParamInit()
	{
		return new JsonParameterInfoValues[4]
		{
			new JsonParameterInfoValues
			{
				Name = "Exe",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = true
			},
			new JsonParameterInfoValues
			{
				Name = "Active",
				ParameterType = typeof(string),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = true
			},
			new JsonParameterInfoValues
			{
				Name = "TimeOut",
				ParameterType = typeof(string),
				Position = 2,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = true
			},
			new JsonParameterInfoValues
			{
				Name = "Secure",
				ParameterType = typeof(string),
				Position = 3,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = true
			}
		};
	}

	private JsonTypeInfo<int> Create_Int32(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<int> jsonTypeInfo))
		{
			jsonTypeInfo = JsonMetadataServices.CreateValueInfo<int>(options, JsonMetadataServices.Int32Converter);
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

	public ScreenSaverJson()
		: base(null)
	{
	}

	public ScreenSaverJson(JsonSerializerOptions options)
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
		if (type == typeof(bool))
		{
			return Create_Boolean(options);
		}
		if (type == typeof(ScreenSaverBefore))
		{
			return Create_ScreenSaverBefore(options);
		}
		if (type == typeof(ScreenSaverLive))
		{
			return Create_ScreenSaverLive(options);
		}
		if (type == typeof(ScreenSaverValues))
		{
			return Create_ScreenSaverValues(options);
		}
		if (type == typeof(int))
		{
			return Create_Int32(options);
		}
		if (type == typeof(string))
		{
			return Create_String(options);
		}
		return null;
	}
}
