using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace Melora.Weather;

[JsonSerializable(typeof(Forecast))]
internal sealed class ForecastJson : JsonSerializerContext, IJsonTypeInfoResolver
{
	private JsonTypeInfo<bool>? _Boolean;

	private JsonTypeInfo<double>? _Double;

	private JsonTypeInfo<Forecast>? _Forecast;

	private JsonTypeInfo<ForecastHour>? _ForecastHour;

	private JsonTypeInfo<IReadOnlyList<ForecastHour>>? _IReadOnlyListForecastHour;

	private JsonTypeInfo<DateTimeOffset>? _DateTimeOffset;

	private JsonTypeInfo<string>? _String;

	private static readonly JsonSerializerOptions s_defaultOptions = new JsonSerializerOptions();

	private const BindingFlags InstanceMemberBindingFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

	private static readonly JsonEncodedText PropName_Place = JsonEncodedText.Encode("Place");

	private static readonly JsonEncodedText PropName_Fetched = JsonEncodedText.Encode("Fetched");

	private static readonly JsonEncodedText PropName_Hours = JsonEncodedText.Encode("Hours");

	private static readonly JsonEncodedText PropName_Time = JsonEncodedText.Encode("Time");

	private static readonly JsonEncodedText PropName_Temp = JsonEncodedText.Encode("Temp");

	private static readonly JsonEncodedText PropName_Symbol = JsonEncodedText.Encode("Symbol");

	private static readonly JsonEncodedText PropName_Rain = JsonEncodedText.Encode("Rain");

	private static readonly JsonEncodedText PropName_Wet = JsonEncodedText.Encode("Wet");

	public JsonTypeInfo<bool> Boolean => _Boolean ?? (_Boolean = (JsonTypeInfo<bool>)base.Options.GetTypeInfo(typeof(bool)));

	public JsonTypeInfo<double> Double => _Double ?? (_Double = (JsonTypeInfo<double>)base.Options.GetTypeInfo(typeof(double)));

	public JsonTypeInfo<Forecast> Forecast => _Forecast ?? (_Forecast = (JsonTypeInfo<Forecast>)base.Options.GetTypeInfo(typeof(Forecast)));

	public JsonTypeInfo<ForecastHour> ForecastHour => _ForecastHour ?? (_ForecastHour = (JsonTypeInfo<ForecastHour>)base.Options.GetTypeInfo(typeof(ForecastHour)));

	public JsonTypeInfo<IReadOnlyList<ForecastHour>> IReadOnlyListForecastHour => _IReadOnlyListForecastHour ?? (_IReadOnlyListForecastHour = (JsonTypeInfo<IReadOnlyList<ForecastHour>>)base.Options.GetTypeInfo(typeof(IReadOnlyList<ForecastHour>)));

	public JsonTypeInfo<DateTimeOffset> DateTimeOffset => _DateTimeOffset ?? (_DateTimeOffset = (JsonTypeInfo<DateTimeOffset>)base.Options.GetTypeInfo(typeof(DateTimeOffset)));

	public JsonTypeInfo<string> String => _String ?? (_String = (JsonTypeInfo<string>)base.Options.GetTypeInfo(typeof(string)));

	public static ForecastJson Default { get; } = new ForecastJson(new JsonSerializerOptions(s_defaultOptions));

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

	private JsonTypeInfo<double> Create_Double(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<double> jsonTypeInfo))
		{
			jsonTypeInfo = JsonMetadataServices.CreateValueInfo<double>(options, JsonMetadataServices.DoubleConverter);
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private JsonTypeInfo<Forecast> Create_Forecast(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<Forecast> jsonTypeInfo))
		{
			JsonObjectInfoValues<Forecast> objectInfo = new JsonObjectInfoValues<Forecast>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new Forecast((string)args[0], (DateTimeOffset)args[1], (IReadOnlyList<ForecastHour>)args[2]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => ForecastPropInit(options),
				ConstructorParameterMetadataInitializer = ForecastCtorParamInit,
				ConstructorAttributeProviderFactory = () => typeof(Forecast).GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[3]
				{
					typeof(string),
					typeof(DateTimeOffset),
					typeof(IReadOnlyList<ForecastHour>)
				}, null),
				SerializeHandler = ForecastSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] ForecastPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[3];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(Forecast),
			Converter = null,
			Getter = (object obj) => ((Forecast)obj).Place,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Place",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(Forecast).GetProperty("Place", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<DateTimeOffset> propertyInfo2 = new JsonPropertyInfoValues<DateTimeOffset>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(Forecast),
			Converter = null,
			Getter = (object obj) => ((Forecast)obj).Fetched,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Fetched",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(Forecast).GetProperty("Fetched", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(DateTimeOffset), Array.Empty<Type>(), null)
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		JsonPropertyInfoValues<IReadOnlyList<ForecastHour>> propertyInfo3 = new JsonPropertyInfoValues<IReadOnlyList<ForecastHour>>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(Forecast),
			Converter = null,
			Getter = (object obj) => ((Forecast)obj).Hours,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Hours",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(Forecast).GetProperty("Hours", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(IReadOnlyList<ForecastHour>), Array.Empty<Type>(), null)
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		array[2].IsGetNullable = false;
		array[2].IsSetNullable = false;
		return array;
	}

	private void ForecastSerializeHandler(Utf8JsonWriter writer, Forecast? value)
	{
		if ((object)value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteString(PropName_Place, value.Place);
		writer.WriteString(PropName_Fetched, value.Fetched);
		writer.WritePropertyName(PropName_Hours);
		IReadOnlyListForecastHourSerializeHandler(writer, value.Hours);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] ForecastCtorParamInit()
	{
		return new JsonParameterInfoValues[3]
		{
			new JsonParameterInfoValues
			{
				Name = "Place",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = true
			},
			new JsonParameterInfoValues
			{
				Name = "Fetched",
				ParameterType = typeof(DateTimeOffset),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "Hours",
				ParameterType = typeof(IReadOnlyList<ForecastHour>),
				Position = 2,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			}
		};
	}

	private JsonTypeInfo<ForecastHour> Create_ForecastHour(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<ForecastHour> jsonTypeInfo))
		{
			JsonObjectInfoValues<ForecastHour> objectInfo = new JsonObjectInfoValues<ForecastHour>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new ForecastHour((DateTimeOffset)args[0], (double)args[1], (string)args[2], (double)args[3]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => ForecastHourPropInit(options),
				ConstructorParameterMetadataInitializer = ForecastHourCtorParamInit,
				ConstructorAttributeProviderFactory = () => typeof(ForecastHour).GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[4]
				{
					typeof(DateTimeOffset),
					typeof(double),
					typeof(string),
					typeof(double)
				}, null),
				SerializeHandler = ForecastHourSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] ForecastHourPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[5];
		JsonPropertyInfoValues<DateTimeOffset> propertyInfo = new JsonPropertyInfoValues<DateTimeOffset>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(ForecastHour),
			Converter = null,
			Getter = (object obj) => ((ForecastHour)obj).Time,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Time",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(ForecastHour).GetProperty("Time", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(DateTimeOffset), Array.Empty<Type>(), null)
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<double> propertyInfo2 = new JsonPropertyInfoValues<double>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(ForecastHour),
			Converter = null,
			Getter = (object obj) => ((ForecastHour)obj).Temp,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Temp",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(ForecastHour).GetProperty("Temp", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(double), Array.Empty<Type>(), null)
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		JsonPropertyInfoValues<string> propertyInfo3 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(ForecastHour),
			Converter = null,
			Getter = (object obj) => ((ForecastHour)obj).Symbol,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Symbol",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(ForecastHour).GetProperty("Symbol", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		array[2].IsGetNullable = false;
		array[2].IsSetNullable = false;
		JsonPropertyInfoValues<double> propertyInfo4 = new JsonPropertyInfoValues<double>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(ForecastHour),
			Converter = null,
			Getter = (object obj) => ((ForecastHour)obj).Rain,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Rain",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(ForecastHour).GetProperty("Rain", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(double), Array.Empty<Type>(), null)
		};
		array[3] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo4);
		JsonPropertyInfoValues<bool> propertyInfo5 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(ForecastHour),
			Converter = null,
			Getter = (object obj) => ((ForecastHour)obj).Wet,
			Setter = null,
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Wet",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(ForecastHour).GetProperty("Wet", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[4] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo5);
		return array;
	}

	private void ForecastHourSerializeHandler(Utf8JsonWriter writer, ForecastHour? value)
	{
		if ((object)value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteString(PropName_Time, value.Time);
		writer.WriteNumber(PropName_Temp, value.Temp);
		writer.WriteString(PropName_Symbol, value.Symbol);
		writer.WriteNumber(PropName_Rain, value.Rain);
		writer.WriteBoolean(PropName_Wet, value.Wet);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] ForecastHourCtorParamInit()
	{
		return new JsonParameterInfoValues[4]
		{
			new JsonParameterInfoValues
			{
				Name = "Time",
				ParameterType = typeof(DateTimeOffset),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "Temp",
				ParameterType = typeof(double),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "Symbol",
				ParameterType = typeof(string),
				Position = 2,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "Rain",
				ParameterType = typeof(double),
				Position = 3,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			}
		};
	}

	private JsonTypeInfo<IReadOnlyList<ForecastHour>> Create_IReadOnlyListForecastHour(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<IReadOnlyList<ForecastHour>> jsonTypeInfo))
		{
			JsonCollectionInfoValues<IReadOnlyList<ForecastHour>> collectionInfo = new JsonCollectionInfoValues<IReadOnlyList<ForecastHour>>
			{
				ObjectCreator = null,
				SerializeHandler = IReadOnlyListForecastHourSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateIEnumerableInfo<IReadOnlyList<ForecastHour>, ForecastHour>(options, collectionInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private void IReadOnlyListForecastHourSerializeHandler(Utf8JsonWriter writer, IReadOnlyList<ForecastHour>? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartArray();
		foreach (ForecastHour item in value)
		{
			ForecastHourSerializeHandler(writer, item);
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

	public ForecastJson()
		: base(null)
	{
	}

	public ForecastJson(JsonSerializerOptions options)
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
		if (type == typeof(double))
		{
			return Create_Double(options);
		}
		if (type == typeof(Forecast))
		{
			return Create_Forecast(options);
		}
		if (type == typeof(ForecastHour))
		{
			return Create_ForecastHour(options);
		}
		if (type == typeof(IReadOnlyList<ForecastHour>))
		{
			return Create_IReadOnlyListForecastHour(options);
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
