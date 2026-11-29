using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Melora.Taskbar;

namespace Melora.Settings;

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(MeloraSettings))]
internal sealed class SettingsJson : JsonSerializerContext, IJsonTypeInfoResolver
{
	private JsonTypeInfo<bool>? _Boolean;

	private JsonTypeInfo<double>? _Double;

	private JsonTypeInfo<double?>? _NullableDouble;

	private JsonTypeInfo<double[]>? _DoubleArray;

	private JsonTypeInfo<IslandTaskItem>? _IslandTaskItem;

	private JsonTypeInfo<MeloraSettings>? _MeloraSettings;

	private JsonTypeInfo<TaskbarLookSetting>? _TaskbarLookSetting;

	private JsonTypeInfo<TaskbarSettings>? _TaskbarSettings;

	private JsonTypeInfo<Dictionary<string, JsonElement>>? _DictionaryStringJsonElement;

	private JsonTypeInfo<List<IslandTaskItem>>? _ListIslandTaskItem;

	private JsonTypeInfo<DateTimeOffset>? _DateTimeOffset;

	private JsonTypeInfo<DateTimeOffset?>? _NullableDateTimeOffset;

	private JsonTypeInfo<JsonElement>? _JsonElement;

	private JsonTypeInfo<int>? _Int32;

	private JsonTypeInfo<string>? _String;

	private static readonly JsonSerializerOptions s_defaultOptions = new JsonSerializerOptions
	{
		WriteIndented = true
	};

	private const BindingFlags InstanceMemberBindingFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

	private static readonly JsonEncodedText PropName_id = JsonEncodedText.Encode("id");

	private static readonly JsonEncodedText PropName_title = JsonEncodedText.Encode("title");

	private static readonly JsonEncodedText PropName_ticked = JsonEncodedText.Encode("ticked");

	private static readonly JsonEncodedText PropName_mode = JsonEncodedText.Encode("mode");

	private static readonly JsonEncodedText PropName_color = JsonEncodedText.Encode("color");

	private static readonly JsonEncodedText PropName_enabled = JsonEncodedText.Encode("enabled");

	private static readonly JsonEncodedText PropName_hideLine = JsonEncodedText.Encode("hideLine");

	private static readonly JsonEncodedText PropName_allowWithMods = JsonEncodedText.Encode("allowWithMods");

	private static readonly JsonEncodedText PropName_visibleWindow = JsonEncodedText.Encode("visibleWindow");

	private static readonly JsonEncodedText PropName_maximisedWindow = JsonEncodedText.Encode("maximisedWindow");

	private static readonly JsonEncodedText PropName_start = JsonEncodedText.Encode("start");

	private static readonly JsonEncodedText PropName_search = JsonEncodedText.Encode("search");

	private static readonly JsonEncodedText PropName_taskView = JsonEncodedText.Encode("taskView");

	public JsonTypeInfo<bool> Boolean => _Boolean ?? (_Boolean = (JsonTypeInfo<bool>)base.Options.GetTypeInfo(typeof(bool)));

	public JsonTypeInfo<double> Double => _Double ?? (_Double = (JsonTypeInfo<double>)base.Options.GetTypeInfo(typeof(double)));

	public JsonTypeInfo<double?> NullableDouble => _NullableDouble ?? (_NullableDouble = (JsonTypeInfo<double?>)base.Options.GetTypeInfo(typeof(double?)));

	public JsonTypeInfo<double[]> DoubleArray => _DoubleArray ?? (_DoubleArray = (JsonTypeInfo<double[]>)base.Options.GetTypeInfo(typeof(double[])));

	public JsonTypeInfo<IslandTaskItem> IslandTaskItem => _IslandTaskItem ?? (_IslandTaskItem = (JsonTypeInfo<IslandTaskItem>)base.Options.GetTypeInfo(typeof(IslandTaskItem)));

	public JsonTypeInfo<MeloraSettings> MeloraSettings => _MeloraSettings ?? (_MeloraSettings = (JsonTypeInfo<MeloraSettings>)base.Options.GetTypeInfo(typeof(MeloraSettings)));

	public JsonTypeInfo<TaskbarLookSetting> TaskbarLookSetting => _TaskbarLookSetting ?? (_TaskbarLookSetting = (JsonTypeInfo<TaskbarLookSetting>)base.Options.GetTypeInfo(typeof(TaskbarLookSetting)));

	public JsonTypeInfo<TaskbarSettings> TaskbarSettings => _TaskbarSettings ?? (_TaskbarSettings = (JsonTypeInfo<TaskbarSettings>)base.Options.GetTypeInfo(typeof(TaskbarSettings)));

	public JsonTypeInfo<Dictionary<string, JsonElement>> DictionaryStringJsonElement => _DictionaryStringJsonElement ?? (_DictionaryStringJsonElement = (JsonTypeInfo<Dictionary<string, JsonElement>>)base.Options.GetTypeInfo(typeof(Dictionary<string, JsonElement>)));

	public JsonTypeInfo<List<IslandTaskItem>> ListIslandTaskItem => _ListIslandTaskItem ?? (_ListIslandTaskItem = (JsonTypeInfo<List<IslandTaskItem>>)base.Options.GetTypeInfo(typeof(List<IslandTaskItem>)));

	public JsonTypeInfo<DateTimeOffset> DateTimeOffset => _DateTimeOffset ?? (_DateTimeOffset = (JsonTypeInfo<DateTimeOffset>)base.Options.GetTypeInfo(typeof(DateTimeOffset)));

	public JsonTypeInfo<DateTimeOffset?> NullableDateTimeOffset => _NullableDateTimeOffset ?? (_NullableDateTimeOffset = (JsonTypeInfo<DateTimeOffset?>)base.Options.GetTypeInfo(typeof(DateTimeOffset?)));

	public JsonTypeInfo<JsonElement> JsonElement => _JsonElement ?? (_JsonElement = (JsonTypeInfo<JsonElement>)base.Options.GetTypeInfo(typeof(JsonElement)));

	public JsonTypeInfo<int> Int32 => _Int32 ?? (_Int32 = (JsonTypeInfo<int>)base.Options.GetTypeInfo(typeof(int)));

	public JsonTypeInfo<string> String => _String ?? (_String = (JsonTypeInfo<string>)base.Options.GetTypeInfo(typeof(string)));

	public static SettingsJson Default { get; } = new SettingsJson(new JsonSerializerOptions(s_defaultOptions));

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

	private JsonTypeInfo<double?> Create_NullableDouble(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<double?> jsonTypeInfo))
		{
			JsonConverter nullableConverter = JsonMetadataServices.GetNullableConverter<double>(options);
			jsonTypeInfo = JsonMetadataServices.CreateValueInfo<double?>(options, nullableConverter);
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private JsonTypeInfo<double[]> Create_DoubleArray(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<double[]> jsonTypeInfo))
		{
			JsonCollectionInfoValues<double[]> collectionInfo = new JsonCollectionInfoValues<double[]>
			{
				ObjectCreator = null,
				SerializeHandler = DoubleArraySerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateArrayInfo(options, collectionInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private void DoubleArraySerializeHandler(Utf8JsonWriter writer, double[]? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartArray();
		for (int i = 0; i < value.Length; i++)
		{
			writer.WriteNumberValue(value[i]);
		}
		writer.WriteEndArray();
	}

	private JsonTypeInfo<IslandTaskItem> Create_IslandTaskItem(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<IslandTaskItem> jsonTypeInfo))
		{
			JsonObjectInfoValues<IslandTaskItem> objectInfo = new JsonObjectInfoValues<IslandTaskItem>
			{
				ObjectCreator = () => new IslandTaskItem(),
				ObjectWithParameterizedConstructorCreator = null,
				PropertyMetadataInitializer = (JsonSerializerContext _) => IslandTaskItemPropInit(options),
				ConstructorParameterMetadataInitializer = null,
				ConstructorAttributeProviderFactory = () => typeof(IslandTaskItem).GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Array.Empty<Type>(), null),
				SerializeHandler = IslandTaskItemSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] IslandTaskItemPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[3];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(IslandTaskItem),
			Converter = null,
			Getter = (object obj) => ((IslandTaskItem)obj).Id,
			Setter = delegate(object obj, string? value)
			{
				((IslandTaskItem)obj).Id = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Id",
			JsonPropertyName = "id",
			AttributeProviderFactory = () => typeof(IslandTaskItem).GetProperty("Id", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		array[0].IsGetNullable = false;
		array[0].IsSetNullable = false;
		JsonPropertyInfoValues<string> propertyInfo2 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(IslandTaskItem),
			Converter = null,
			Getter = (object obj) => ((IslandTaskItem)obj).Title,
			Setter = delegate(object obj, string? value)
			{
				((IslandTaskItem)obj).Title = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Title",
			JsonPropertyName = "title",
			AttributeProviderFactory = () => typeof(IslandTaskItem).GetProperty("Title", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		array[1].IsGetNullable = false;
		array[1].IsSetNullable = false;
		JsonPropertyInfoValues<DateTimeOffset?> propertyInfo3 = new JsonPropertyInfoValues<DateTimeOffset?>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(IslandTaskItem),
			Converter = null,
			Getter = (object obj) => ((IslandTaskItem)obj).Ticked,
			Setter = delegate(object obj, DateTimeOffset? value)
			{
				((IslandTaskItem)obj).Ticked = value;
			},
			IgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Ticked",
			JsonPropertyName = "ticked",
			AttributeProviderFactory = () => typeof(IslandTaskItem).GetProperty("Ticked", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(DateTimeOffset?), Array.Empty<Type>(), null)
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		return array;
	}

	private void IslandTaskItemSerializeHandler(Utf8JsonWriter writer, IslandTaskItem? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteString(PropName_id, value.Id);
		writer.WriteString(PropName_title, value.Title);
		DateTimeOffset? ticked = value.Ticked;
		if (ticked.HasValue)
		{
			writer.WritePropertyName(PropName_ticked);
			JsonSerializer.Serialize(writer, ticked, NullableDateTimeOffset);
		}
		writer.WriteEndObject();
	}

	private JsonTypeInfo<MeloraSettings> Create_MeloraSettings(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<MeloraSettings> jsonTypeInfo))
		{
			JsonObjectInfoValues<MeloraSettings> objectInfo = new JsonObjectInfoValues<MeloraSettings>
			{
				ObjectCreator = () => new MeloraSettings(),
				ObjectWithParameterizedConstructorCreator = null,
				PropertyMetadataInitializer = (JsonSerializerContext _) => meloraSettingsPropInit(options),
				ConstructorParameterMetadataInitializer = null,
				ConstructorAttributeProviderFactory = () => typeof(MeloraSettings).GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Array.Empty<Type>(), null),
				SerializeHandler = null
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] meloraSettingsPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[118];
		JsonPropertyInfoValues<bool> propertyInfo = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).DesktopClock,
			Setter = delegate(object obj, bool value)
			{
				((MeloraSettings)obj).DesktopClock = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "DesktopClock",
			JsonPropertyName = "desktopClock",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("DesktopClock", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<bool> propertyInfo2 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).DesktopClockDate,
			Setter = delegate(object obj, bool value)
			{
				((MeloraSettings)obj).DesktopClockDate = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "DesktopClockDate",
			JsonPropertyName = "desktopClockDate",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("DesktopClockDate", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		JsonPropertyInfoValues<bool> propertyInfo3 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).DesktopClockTime,
			Setter = delegate(object obj, bool value)
			{
				((MeloraSettings)obj).DesktopClockTime = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "DesktopClockTime",
			JsonPropertyName = "desktopClockTime",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("DesktopClockTime", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		JsonPropertyInfoValues<string> propertyInfo4 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).DesktopClockColor,
			Setter = delegate(object obj, string? value)
			{
				((MeloraSettings)obj).DesktopClockColor = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "DesktopClockColor",
			JsonPropertyName = "desktopClockColor",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("DesktopClockColor", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[3] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo4);
		array[3].IsGetNullable = false;
		array[3].IsSetNullable = false;
		JsonPropertyInfoValues<string> propertyInfo5 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).DesktopClockCustomColor,
			Setter = delegate(object obj, string? value)
			{
				((MeloraSettings)obj).DesktopClockCustomColor = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "DesktopClockCustomColor",
			JsonPropertyName = "desktopClockCustomColor",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("DesktopClockCustomColor", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[4] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo5);
		array[4].IsGetNullable = false;
		array[4].IsSetNullable = false;
		JsonPropertyInfoValues<double> propertyInfo6 = new JsonPropertyInfoValues<double>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).DesktopClockSize,
			Setter = delegate(object obj, double value)
			{
				((MeloraSettings)obj).DesktopClockSize = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "DesktopClockSize",
			JsonPropertyName = "desktopClockSize",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("DesktopClockSize", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(double), Array.Empty<Type>(), null)
		};
		array[5] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo6);
		JsonPropertyInfoValues<bool> propertyInfo7 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).DesktopClockGlow,
			Setter = delegate(object obj, bool value)
			{
				((MeloraSettings)obj).DesktopClockGlow = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "DesktopClockGlow",
			JsonPropertyName = "desktopClockGlow",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("DesktopClockGlow", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[6] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo7);
		JsonPropertyInfoValues<bool> propertyInfo8 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).DesktopClockTransparent,
			Setter = delegate(object obj, bool value)
			{
				((MeloraSettings)obj).DesktopClockTransparent = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "DesktopClockTransparent",
			JsonPropertyName = "desktopClockTransparent",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("DesktopClockTransparent", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[7] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo8);
		JsonPropertyInfoValues<string> propertyInfo9 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).DesktopClockPosition,
			Setter = delegate(object obj, string? value)
			{
				((MeloraSettings)obj).DesktopClockPosition = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "DesktopClockPosition",
			JsonPropertyName = "desktopClockPosition",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("DesktopClockPosition", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[8] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo9);
		array[8].IsGetNullable = false;
		array[8].IsSetNullable = false;
		JsonPropertyInfoValues<string> propertyInfo10 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).DesktopClockMonitor,
			Setter = delegate(object obj, string? value)
			{
				((MeloraSettings)obj).DesktopClockMonitor = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "DesktopClockMonitor",
			JsonPropertyName = "desktopClockMonitor",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("DesktopClockMonitor", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[9] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo10);
		JsonPropertyInfoValues<bool> propertyInfo11 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).LockScreen,
			Setter = delegate(object obj, bool value)
			{
				((MeloraSettings)obj).LockScreen = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "LockScreen",
			JsonPropertyName = "lockScreen",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("LockScreen", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[10] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo11);
		JsonPropertyInfoValues<bool> propertyInfo12 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).Island,
			Setter = delegate(object obj, bool value)
			{
				((MeloraSettings)obj).Island = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Island",
			JsonPropertyName = "islandEnabled",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("Island", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[11] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo12);
		JsonPropertyInfoValues<bool> propertyInfo13 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = null,
			Setter = null,
			IgnoreCondition = JsonIgnoreCondition.Always,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "HeadphonesMoment",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("HeadphonesMoment", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[12] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo13);
		JsonPropertyInfoValues<bool> propertyInfo14 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).Levels,
			Setter = delegate(object obj, bool value)
			{
				((MeloraSettings)obj).Levels = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Levels",
			JsonPropertyName = "levelsInIsland",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("Levels", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[13] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo14);
		JsonPropertyInfoValues<bool> propertyInfo15 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).Focus,
			Setter = delegate(object obj, bool value)
			{
				((MeloraSettings)obj).Focus = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Focus",
			JsonPropertyName = "focusInIsland",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("Focus", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[14] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo15);
		JsonPropertyInfoValues<bool> propertyInfo16 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).Charging,
			Setter = delegate(object obj, bool value)
			{
				((MeloraSettings)obj).Charging = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Charging",
			JsonPropertyName = "chargingInIsland",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("Charging", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[15] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo16);
		JsonPropertyInfoValues<string> propertyInfo17 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).IslandLook,
			Setter = delegate(object obj, string? value)
			{
				((MeloraSettings)obj).IslandLook = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "IslandLook",
			JsonPropertyName = "islandLook",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("IslandLook", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[16] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo17);
		array[16].IsGetNullable = false;
		array[16].IsSetNullable = false;
		JsonPropertyInfoValues<string> propertyInfo18 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).IslandShape,
			Setter = delegate(object obj, string? value)
			{
				((MeloraSettings)obj).IslandShape = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "IslandShape",
			JsonPropertyName = "islandShape",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("IslandShape", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[17] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo18);
		array[17].IsGetNullable = false;
		array[17].IsSetNullable = false;
		JsonPropertyInfoValues<bool> propertyInfo19 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).TimerPage,
			Setter = delegate(object obj, bool value)
			{
				((MeloraSettings)obj).TimerPage = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "TimerPage",
			JsonPropertyName = "islandTimerPage",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("TimerPage", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[18] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo19);
		JsonPropertyInfoValues<bool> propertyInfo20 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).NotesPage,
			Setter = delegate(object obj, bool value)
			{
				((MeloraSettings)obj).NotesPage = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "NotesPage",
			JsonPropertyName = "islandNotesPage",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("NotesPage", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[19] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo20);
		JsonPropertyInfoValues<bool> propertyInfo21 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).BeatGlow,
			Setter = delegate(object obj, bool value)
			{
				((MeloraSettings)obj).BeatGlow = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "BeatGlow",
			JsonPropertyName = "beatGlow",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("BeatGlow", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[20] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo21);
		JsonPropertyInfoValues<bool> propertyInfo22 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).Weather,
			Setter = delegate(object obj, bool value)
			{
				((MeloraSettings)obj).Weather = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Weather",
			JsonPropertyName = "islandWeather",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("Weather", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[21] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo22);
		JsonPropertyInfoValues<bool> propertyInfo23 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).IdleWeather,
			Setter = delegate(object obj, bool value)
			{
				((MeloraSettings)obj).IdleWeather = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "IdleWeather",
			JsonPropertyName = "idleWeather",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("IdleWeather", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[22] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo23);
		JsonPropertyInfoValues<double> propertyInfo24 = new JsonPropertyInfoValues<double>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).GlassTint,
			Setter = delegate(object obj, double value)
			{
				((MeloraSettings)obj).GlassTint = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "GlassTint",
			JsonPropertyName = "glassTint",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("GlassTint", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(double), Array.Empty<Type>(), null)
		};
		array[23] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo24);
		JsonPropertyInfoValues<string> propertyInfo25 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).LockGlass,
			Setter = delegate(object obj, string? value)
			{
				((MeloraSettings)obj).LockGlass = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "LockGlass",
			JsonPropertyName = "lockGlass",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("LockGlass", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[24] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo25);
		array[24].IsGetNullable = false;
		array[24].IsSetNullable = false;
		JsonPropertyInfoValues<bool> propertyInfo26 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).TurningHeadphones,
			Setter = delegate(object obj, bool value)
			{
				((MeloraSettings)obj).TurningHeadphones = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "TurningHeadphones",
			JsonPropertyName = "turningHeadphones",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("TurningHeadphones", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[25] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo26);
		JsonPropertyInfoValues<bool> propertyInfo27 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).LockRecord,
			Setter = delegate(object obj, bool value)
			{
				((MeloraSettings)obj).LockRecord = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "LockRecord",
			JsonPropertyName = "lockRecord",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("LockRecord", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[26] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo27);
		JsonPropertyInfoValues<bool> propertyInfo28 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).LockSounds,
			Setter = delegate(object obj, bool value)
			{
				((MeloraSettings)obj).LockSounds = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "LockSounds",
			JsonPropertyName = "lockSounds",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("LockSounds", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[27] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo28);
		JsonPropertyInfoValues<bool> propertyInfo29 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).UnlockSound,
			Setter = delegate(object obj, bool value)
			{
				((MeloraSettings)obj).UnlockSound = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "UnlockSound",
			JsonPropertyName = "unlockSound",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("UnlockSound", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[28] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo29);
		JsonPropertyInfoValues<string> propertyInfo30 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).MiniTheme,
			Setter = delegate(object obj, string? value)
			{
				((MeloraSettings)obj).MiniTheme = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "MiniTheme",
			JsonPropertyName = "miniTheme",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("MiniTheme", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[29] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo30);
		array[29].IsGetNullable = false;
		array[29].IsSetNullable = false;
		JsonPropertyInfoValues<bool> propertyInfo31 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).BrowserVideos,
			Setter = delegate(object obj, bool value)
			{
				((MeloraSettings)obj).BrowserVideos = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "BrowserVideos",
			JsonPropertyName = "browserVideos",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("BrowserVideos", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[30] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo31);
		JsonPropertyInfoValues<string> propertyInfo32 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).BeatGlowStyle,
			Setter = delegate(object obj, string? value)
			{
				((MeloraSettings)obj).BeatGlowStyle = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "BeatGlowStyle",
			JsonPropertyName = "beatGlowStyle",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("BeatGlowStyle", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[31] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo32);
		array[31].IsGetNullable = false;
		array[31].IsSetNullable = false;
		JsonPropertyInfoValues<double> propertyInfo33 = new JsonPropertyInfoValues<double>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).GlowThickness,
			Setter = delegate(object obj, double value)
			{
				((MeloraSettings)obj).GlowThickness = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "GlowThickness",
			JsonPropertyName = "glowThickness",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("GlowThickness", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(double), Array.Empty<Type>(), null)
		};
		array[32] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo33);
		JsonPropertyInfoValues<double> propertyInfo34 = new JsonPropertyInfoValues<double>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).GlowBrightness,
			Setter = delegate(object obj, double value)
			{
				((MeloraSettings)obj).GlowBrightness = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "GlowBrightness",
			JsonPropertyName = "glowBrightness",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("GlowBrightness", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(double), Array.Empty<Type>(), null)
		};
		array[33] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo34);
		JsonPropertyInfoValues<string> propertyInfo35 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).GlowMotion,
			Setter = delegate(object obj, string? value)
			{
				((MeloraSettings)obj).GlowMotion = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "GlowMotion",
			JsonPropertyName = "glowMotion",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("GlowMotion", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[34] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo35);
		array[34].IsGetNullable = false;
		array[34].IsSetNullable = false;
		JsonPropertyInfoValues<bool> propertyInfo36 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).GlowOwnColors,
			Setter = delegate(object obj, bool value)
			{
				((MeloraSettings)obj).GlowOwnColors = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "GlowOwnColors",
			JsonPropertyName = "glowOwnColors",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("GlowOwnColors", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[35] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo36);
		JsonPropertyInfoValues<bool> propertyInfo37 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).GlowOnLock,
			Setter = delegate(object obj, bool value)
			{
				((MeloraSettings)obj).GlowOnLock = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "GlowOnLock",
			JsonPropertyName = "glowOnLock",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("GlowOnLock", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[36] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo37);
		JsonPropertyInfoValues<int> propertyInfo38 = new JsonPropertyInfoValues<int>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).GlowFirst,
			Setter = delegate(object obj, int value)
			{
				((MeloraSettings)obj).GlowFirst = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "GlowFirst",
			JsonPropertyName = "glowFirst",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("GlowFirst", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(int), Array.Empty<Type>(), null)
		};
		array[37] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo38);
		JsonPropertyInfoValues<int> propertyInfo39 = new JsonPropertyInfoValues<int>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).GlowSecond,
			Setter = delegate(object obj, int value)
			{
				((MeloraSettings)obj).GlowSecond = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "GlowSecond",
			JsonPropertyName = "glowSecond",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("GlowSecond", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(int), Array.Empty<Type>(), null)
		};
		array[38] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo39);
		JsonPropertyInfoValues<bool> propertyInfo40 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).DesktopTurntable,
			Setter = delegate(object obj, bool value)
			{
				((MeloraSettings)obj).DesktopTurntable = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "DesktopTurntable",
			JsonPropertyName = "desktopTurntable",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("DesktopTurntable", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[39] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo40);
		JsonPropertyInfoValues<string> propertyInfo41 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).DesktopStyle,
			Setter = delegate(object obj, string? value)
			{
				((MeloraSettings)obj).DesktopStyle = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "DesktopStyle",
			JsonPropertyName = "desktopStyle",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("DesktopStyle", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[40] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo41);
		array[40].IsGetNullable = false;
		array[40].IsSetNullable = false;
		JsonPropertyInfoValues<bool> propertyInfo42 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).IslandBig,
			Setter = delegate(object obj, bool value)
			{
				((MeloraSettings)obj).IslandBig = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "IslandBig",
			JsonPropertyName = "islandBig",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("IslandBig", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[41] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo42);
		JsonPropertyInfoValues<bool> propertyInfo43 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).IslandBigVinyl,
			Setter = delegate(object obj, bool value)
			{
				((MeloraSettings)obj).IslandBigVinyl = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "IslandBigVinyl",
			JsonPropertyName = "islandBigVinyl",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("IslandBigVinyl", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[42] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo43);
		JsonPropertyInfoValues<double> propertyInfo44 = new JsonPropertyInfoValues<double>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).IslandScale,
			Setter = delegate(object obj, double value)
			{
				((MeloraSettings)obj).IslandScale = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "IslandScale",
			JsonPropertyName = "islandScale",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("IslandScale", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(double), Array.Empty<Type>(), null)
		};
		array[43] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo44);
		JsonPropertyInfoValues<double> propertyInfo45 = new JsonPropertyInfoValues<double>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = null,
			Setter = null,
			IgnoreCondition = JsonIgnoreCondition.Always,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "IslandScaleClamped",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("IslandScaleClamped", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(double), Array.Empty<Type>(), null)
		};
		array[44] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo45);
		JsonPropertyInfoValues<string> propertyInfo46 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).IslandWidget,
			Setter = delegate(object obj, string? value)
			{
				((MeloraSettings)obj).IslandWidget = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "IslandWidget",
			JsonPropertyName = "islandWidget",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("IslandWidget", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[45] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo46);
		array[45].IsGetNullable = false;
		array[45].IsSetNullable = false;
		JsonPropertyInfoValues<string> propertyInfo47 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).LyricsStyle,
			Setter = delegate(object obj, string? value)
			{
				((MeloraSettings)obj).LyricsStyle = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "LyricsStyle",
			JsonPropertyName = "lyricsStyle",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("LyricsStyle", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[46] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo47);
		array[46].IsGetNullable = false;
		array[46].IsSetNullable = false;
		JsonPropertyInfoValues<string> propertyInfo48 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).LyricsBackdrop,
			Setter = delegate(object obj, string? value)
			{
				((MeloraSettings)obj).LyricsBackdrop = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "LyricsBackdrop",
			JsonPropertyName = "lyricsBackdrop",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("LyricsBackdrop", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[47] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo48);
		array[47].IsGetNullable = false;
		array[47].IsSetNullable = false;
		JsonPropertyInfoValues<int> propertyInfo49 = new JsonPropertyInfoValues<int>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).LyricsInk,
			Setter = delegate(object obj, int value)
			{
				((MeloraSettings)obj).LyricsInk = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "LyricsInk",
			JsonPropertyName = "lyricsInk",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("LyricsInk", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(int), Array.Empty<Type>(), null)
		};
		array[48] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo49);
		JsonPropertyInfoValues<bool> propertyInfo50 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).LyricsPictures,
			Setter = delegate(object obj, bool value)
			{
				((MeloraSettings)obj).LyricsPictures = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "LyricsPictures",
			JsonPropertyName = "lyricsPictures",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("LyricsPictures", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[49] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo50);
		JsonPropertyInfoValues<bool> propertyInfo51 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).LyricsOpenOnLock,
			Setter = delegate(object obj, bool value)
			{
				((MeloraSettings)obj).LyricsOpenOnLock = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "LyricsOpenOnLock",
			JsonPropertyName = "lyricsOpenOnLock",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("LyricsOpenOnLock", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[50] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo51);
		JsonPropertyInfoValues<bool> propertyInfo52 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).LyricsKeepScreenOn,
			Setter = delegate(object obj, bool value)
			{
				((MeloraSettings)obj).LyricsKeepScreenOn = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "LyricsKeepScreenOn",
			JsonPropertyName = "lyricsKeepScreenOn",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("LyricsKeepScreenOn", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[51] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo52);
		JsonPropertyInfoValues<double> propertyInfo53 = new JsonPropertyInfoValues<double>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).LyricsScatter,
			Setter = delegate(object obj, double value)
			{
				((MeloraSettings)obj).LyricsScatter = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "LyricsScatter",
			JsonPropertyName = "lyricsScatter",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("LyricsScatter", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(double), Array.Empty<Type>(), null)
		};
		array[52] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo53);
		JsonPropertyInfoValues<double> propertyInfo54 = new JsonPropertyInfoValues<double>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).LyricsTilt,
			Setter = delegate(object obj, double value)
			{
				((MeloraSettings)obj).LyricsTilt = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "LyricsTilt",
			JsonPropertyName = "lyricsTilt",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("LyricsTilt", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(double), Array.Empty<Type>(), null)
		};
		array[53] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo54);
		JsonPropertyInfoValues<double> propertyInfo55 = new JsonPropertyInfoValues<double>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).LyricsBulge,
			Setter = delegate(object obj, double value)
			{
				((MeloraSettings)obj).LyricsBulge = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "LyricsBulge",
			JsonPropertyName = "lyricsBulge",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("LyricsBulge", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(double), Array.Empty<Type>(), null)
		};
		array[54] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo55);
		JsonPropertyInfoValues<bool> propertyInfo56 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).LyricsCoverInWords,
			Setter = delegate(object obj, bool value)
			{
				((MeloraSettings)obj).LyricsCoverInWords = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "LyricsCoverInWords",
			JsonPropertyName = "lyricsCoverInWords",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("LyricsCoverInWords", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[55] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo56);
		JsonPropertyInfoValues<string> propertyInfo57 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).IslandMonitor,
			Setter = delegate(object obj, string? value)
			{
				((MeloraSettings)obj).IslandMonitor = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "IslandMonitor",
			JsonPropertyName = "islandMonitor",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("IslandMonitor", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[56] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo57);
		array[56].IsGetNullable = false;
		array[56].IsSetNullable = false;
		JsonPropertyInfoValues<bool> propertyInfo58 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).HideInFullScreen,
			Setter = delegate(object obj, bool value)
			{
				((MeloraSettings)obj).HideInFullScreen = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "HideInFullScreen",
			JsonPropertyName = "hideInFullScreen",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("HideInFullScreen", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[57] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo58);
		JsonPropertyInfoValues<bool> propertyInfo59 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).HideSystemVolume,
			Setter = delegate(object obj, bool value)
			{
				((MeloraSettings)obj).HideSystemVolume = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "HideSystemVolume",
			JsonPropertyName = "hideSystemVolume",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("HideSystemVolume", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[58] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo59);
		JsonPropertyInfoValues<string> propertyInfo60 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).MixerHotkey,
			Setter = delegate(object obj, string? value)
			{
				((MeloraSettings)obj).MixerHotkey = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "MixerHotkey",
			JsonPropertyName = "mixerHotkey",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("MixerHotkey", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[59] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo60);
		array[59].IsGetNullable = false;
		array[59].IsSetNullable = false;
		JsonPropertyInfoValues<TaskbarSettings> propertyInfo61 = new JsonPropertyInfoValues<TaskbarSettings>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).Taskbar,
			Setter = delegate(object obj, TaskbarSettings? value)
			{
				((MeloraSettings)obj).Taskbar = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Taskbar",
			JsonPropertyName = "taskbar",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("Taskbar", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(TaskbarSettings), Array.Empty<Type>(), null)
		};
		array[60] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo61);
		array[60].IsGetNullable = false;
		array[60].IsSetNullable = false;
		JsonPropertyInfoValues<string> propertyInfo62 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).LockClockFont,
			Setter = delegate(object obj, string? value)
			{
				((MeloraSettings)obj).LockClockFont = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "LockClockFont",
			JsonPropertyName = "lockClockFont",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("LockClockFont", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[61] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo62);
		array[61].IsGetNullable = false;
		array[61].IsSetNullable = false;
		JsonPropertyInfoValues<bool> propertyInfo63 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).LockClockGlass,
			Setter = delegate(object obj, bool value)
			{
				((MeloraSettings)obj).LockClockGlass = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "LockClockGlass",
			JsonPropertyName = "lockClockGlass",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("LockClockGlass", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[62] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo63);
		JsonPropertyInfoValues<bool> propertyInfo64 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).LockCoverHintSeen,
			Setter = delegate(object obj, bool value)
			{
				((MeloraSettings)obj).LockCoverHintSeen = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "LockCoverHintSeen",
			JsonPropertyName = "lockCoverHintSeen",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("LockCoverHintSeen", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[63] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo64);
		JsonPropertyInfoValues<bool> propertyInfo65 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).LockLyricsHintSeen,
			Setter = delegate(object obj, bool value)
			{
				((MeloraSettings)obj).LockLyricsHintSeen = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "LockLyricsHintSeen",
			JsonPropertyName = "lockLyricsHintSeen",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("LockLyricsHintSeen", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[64] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo65);
		JsonPropertyInfoValues<string> propertyInfo66 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).meloraLockHotkey,
			Setter = delegate(object obj, string? value)
			{
				((MeloraSettings)obj).meloraLockHotkey = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "meloraLockHotkey",
			JsonPropertyName = "meloraLockHotkey",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("meloraLockHotkey", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[65] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo66);
		array[65].IsGetNullable = false;
		array[65].IsSetNullable = false;
		JsonPropertyInfoValues<int> propertyInfo67 = new JsonPropertyInfoValues<int>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).meloraLockIdle,
			Setter = delegate(object obj, int value)
			{
				((MeloraSettings)obj).meloraLockIdle = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "meloraLockIdle",
			JsonPropertyName = "meloraLockIdle",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("meloraLockIdle", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(int), Array.Empty<Type>(), null)
		};
		array[66] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo67);
		JsonPropertyInfoValues<bool> propertyInfo68 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).LockScreenCover,
			Setter = delegate(object obj, bool value)
			{
				((MeloraSettings)obj).LockScreenCover = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "LockScreenCover",
			JsonPropertyName = "lockScreenCover",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("LockScreenCover", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[67] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo68);
		JsonPropertyInfoValues<Dictionary<string, JsonElement>> propertyInfo69 = new JsonPropertyInfoValues<Dictionary<string, JsonElement>>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).Other,
			Setter = delegate(object obj, Dictionary<string, JsonElement>? value)
			{
				((MeloraSettings)obj).Other = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = true,
			NumberHandling = null,
			PropertyName = "Other",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("Other", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(Dictionary<string, JsonElement>), Array.Empty<Type>(), null)
		};
		array[68] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo69);
		JsonPropertyInfoValues<double?> propertyInfo70 = new JsonPropertyInfoValues<double?>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).DesktopClockX,
			Setter = delegate(object obj, double? value)
			{
				((MeloraSettings)obj).DesktopClockX = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "DesktopClockX",
			JsonPropertyName = "desktopClockX",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("DesktopClockX", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(double?), Array.Empty<Type>(), null)
		};
		array[69] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo70);
		JsonPropertyInfoValues<double?> propertyInfo71 = new JsonPropertyInfoValues<double?>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).DesktopClockY,
			Setter = delegate(object obj, double? value)
			{
				((MeloraSettings)obj).DesktopClockY = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "DesktopClockY",
			JsonPropertyName = "desktopClockY",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("DesktopClockY", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(double?), Array.Empty<Type>(), null)
		};
		array[70] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo71);
		JsonPropertyInfoValues<double?> propertyInfo72 = new JsonPropertyInfoValues<double?>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).DesktopPlayerX,
			Setter = delegate(object obj, double? value)
			{
				((MeloraSettings)obj).DesktopPlayerX = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "DesktopPlayerX",
			JsonPropertyName = "desktopPlayerX",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("DesktopPlayerX", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(double?), Array.Empty<Type>(), null)
		};
		array[71] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo72);
		JsonPropertyInfoValues<double?> propertyInfo73 = new JsonPropertyInfoValues<double?>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).DesktopPlayerY,
			Setter = delegate(object obj, double? value)
			{
				((MeloraSettings)obj).DesktopPlayerY = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "DesktopPlayerY",
			JsonPropertyName = "desktopPlayerY",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("DesktopPlayerY", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(double?), Array.Empty<Type>(), null)
		};
		array[72] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo73);
		JsonPropertyInfoValues<bool> propertyInfo74 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).DesktopPlayerUnderClock,
			Setter = delegate(object obj, bool value)
			{
				((MeloraSettings)obj).DesktopPlayerUnderClock = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "DesktopPlayerUnderClock",
			JsonPropertyName = "desktopPlayerUnderClock",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("DesktopPlayerUnderClock", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[73] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo74);
		JsonPropertyInfoValues<string> propertyInfo75 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).DesktopMonitor,
			Setter = delegate(object obj, string? value)
			{
				((MeloraSettings)obj).DesktopMonitor = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "DesktopMonitor",
			JsonPropertyName = "desktopMonitor",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("DesktopMonitor", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[74] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo75);
		array[74].IsGetNullable = false;
		array[74].IsSetNullable = false;
		JsonPropertyInfoValues<string> propertyInfo76 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).GlowMonitor,
			Setter = delegate(object obj, string? value)
			{
				((MeloraSettings)obj).GlowMonitor = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "GlowMonitor",
			JsonPropertyName = "glowMonitor",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("GlowMonitor", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[75] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo76);
		array[75].IsGetNullable = false;
		array[75].IsSetNullable = false;
		JsonPropertyInfoValues<string> propertyInfo77 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).IslandCircle,
			Setter = delegate(object obj, string? value)
			{
				((MeloraSettings)obj).IslandCircle = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "IslandCircle",
			JsonPropertyName = "islandCircle",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("IslandCircle", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[76] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo77);
		array[76].IsGetNullable = false;
		array[76].IsSetNullable = false;
		JsonPropertyInfoValues<string> propertyInfo78 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).IslandReadout,
			Setter = delegate(object obj, string? value)
			{
				((MeloraSettings)obj).IslandReadout = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "IslandReadout",
			JsonPropertyName = "islandReadout",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("IslandReadout", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[77] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo78);
		array[77].IsGetNullable = false;
		array[77].IsSetNullable = false;
		JsonPropertyInfoValues<string> propertyInfo79 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).LiveScene,
			Setter = delegate(object obj, string? value)
			{
				((MeloraSettings)obj).LiveScene = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "LiveScene",
			JsonPropertyName = "liveScene",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("LiveScene", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[78] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo79);
		array[78].IsGetNullable = false;
		array[78].IsSetNullable = false;
		JsonPropertyInfoValues<double> propertyInfo80 = new JsonPropertyInfoValues<double>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).LiveReaction,
			Setter = delegate(object obj, double value)
			{
				((MeloraSettings)obj).LiveReaction = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "LiveReaction",
			JsonPropertyName = "liveReaction",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("LiveReaction", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(double), Array.Empty<Type>(), null)
		};
		array[79] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo80);
		JsonPropertyInfoValues<double> propertyInfo81 = new JsonPropertyInfoValues<double>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).LiveSpeed,
			Setter = delegate(object obj, double value)
			{
				((MeloraSettings)obj).LiveSpeed = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "LiveSpeed",
			JsonPropertyName = "liveSpeed",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("LiveSpeed", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(double), Array.Empty<Type>(), null)
		};
		array[80] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo81);
		JsonPropertyInfoValues<double> propertyInfo82 = new JsonPropertyInfoValues<double>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).LockClockSize,
			Setter = delegate(object obj, double value)
			{
				((MeloraSettings)obj).LockClockSize = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "LockClockSize",
			JsonPropertyName = "lockClockSize",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("LockClockSize", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(double), Array.Empty<Type>(), null)
		};
		array[81] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo82);
		JsonPropertyInfoValues<string> propertyInfo83 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).LockBackground,
			Setter = delegate(object obj, string? value)
			{
				((MeloraSettings)obj).LockBackground = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "LockBackground",
			JsonPropertyName = "lockBackground",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("LockBackground", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[82] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo83);
		array[82].IsGetNullable = false;
		array[82].IsSetNullable = false;
		JsonPropertyInfoValues<double> propertyInfo84 = new JsonPropertyInfoValues<double>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).LockBlur,
			Setter = delegate(object obj, double value)
			{
				((MeloraSettings)obj).LockBlur = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "LockBlur",
			JsonPropertyName = "lockBlur",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("LockBlur", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(double), Array.Empty<Type>(), null)
		};
		array[83] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo84);
		JsonPropertyInfoValues<string> propertyInfo85 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).LockWallpaper,
			Setter = delegate(object obj, string? value)
			{
				((MeloraSettings)obj).LockWallpaper = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "LockWallpaper",
			JsonPropertyName = "lockWallpaper",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("LockWallpaper", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[84] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo85);
		JsonPropertyInfoValues<string> propertyInfo86 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).LockLiveScene,
			Setter = delegate(object obj, string? value)
			{
				((MeloraSettings)obj).LockLiveScene = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "LockLiveScene",
			JsonPropertyName = "lockLiveScene",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("LockLiveScene", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[85] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo86);
		array[85].IsGetNullable = false;
		array[85].IsSetNullable = false;
		JsonPropertyInfoValues<double> propertyInfo87 = new JsonPropertyInfoValues<double>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).LockPlayerOpacity,
			Setter = delegate(object obj, double value)
			{
				((MeloraSettings)obj).LockPlayerOpacity = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "LockPlayerOpacity",
			JsonPropertyName = "lockPlayerOpacity",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("LockPlayerOpacity", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(double), Array.Empty<Type>(), null)
		};
		array[86] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo87);
		JsonPropertyInfoValues<double> propertyInfo88 = new JsonPropertyInfoValues<double>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).LockPlayerSize,
			Setter = delegate(object obj, double value)
			{
				((MeloraSettings)obj).LockPlayerSize = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "LockPlayerSize",
			JsonPropertyName = "lockPlayerSize",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("LockPlayerSize", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(double), Array.Empty<Type>(), null)
		};
		array[87] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo88);
		JsonPropertyInfoValues<bool> propertyInfo89 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).DesktopPlayer,
			Setter = delegate(object obj, bool value)
			{
				((MeloraSettings)obj).DesktopPlayer = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "DesktopPlayer",
			JsonPropertyName = "desktopPlayer",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("DesktopPlayer", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[88] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo89);
		JsonPropertyInfoValues<double> propertyInfo90 = new JsonPropertyInfoValues<double>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).DesktopPlayerOpacity,
			Setter = delegate(object obj, double value)
			{
				((MeloraSettings)obj).DesktopPlayerOpacity = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "DesktopPlayerOpacity",
			JsonPropertyName = "desktopPlayerOpacity",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("DesktopPlayerOpacity", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(double), Array.Empty<Type>(), null)
		};
		array[89] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo90);
		JsonPropertyInfoValues<double> propertyInfo91 = new JsonPropertyInfoValues<double>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).DesktopPlayerSize,
			Setter = delegate(object obj, double value)
			{
				((MeloraSettings)obj).DesktopPlayerSize = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "DesktopPlayerSize",
			JsonPropertyName = "desktopPlayerSize",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("DesktopPlayerSize", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(double), Array.Empty<Type>(), null)
		};
		array[90] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo91);
		JsonPropertyInfoValues<string> propertyInfo92 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).DesktopPlayerPosition,
			Setter = delegate(object obj, string? value)
			{
				((MeloraSettings)obj).DesktopPlayerPosition = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "DesktopPlayerPosition",
			JsonPropertyName = "desktopPlayerPosition",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("DesktopPlayerPosition", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[91] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo92);
		array[91].IsGetNullable = false;
		array[91].IsSetNullable = false;
		JsonPropertyInfoValues<string> propertyInfo93 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).DesktopPlayerMonitor,
			Setter = delegate(object obj, string? value)
			{
				((MeloraSettings)obj).DesktopPlayerMonitor = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "DesktopPlayerMonitor",
			JsonPropertyName = "desktopPlayerMonitor",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("DesktopPlayerMonitor", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[92] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo93);
		JsonPropertyInfoValues<bool> propertyInfo94 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).WallpaperParallax,
			Setter = delegate(object obj, bool value)
			{
				((MeloraSettings)obj).WallpaperParallax = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "WallpaperParallax",
			JsonPropertyName = "wallpaperParallax",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("WallpaperParallax", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[93] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo94);
		JsonPropertyInfoValues<double> propertyInfo95 = new JsonPropertyInfoValues<double>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).WallpaperParallaxAmount,
			Setter = delegate(object obj, double value)
			{
				((MeloraSettings)obj).WallpaperParallaxAmount = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "WallpaperParallaxAmount",
			JsonPropertyName = "wallpaperParallaxAmount",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("WallpaperParallaxAmount", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(double), Array.Empty<Type>(), null)
		};
		array[94] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo95);
		JsonPropertyInfoValues<bool> propertyInfo96 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).WallpaperWeather,
			Setter = delegate(object obj, bool value)
			{
				((MeloraSettings)obj).WallpaperWeather = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "WallpaperWeather",
			JsonPropertyName = "wallpaperWeather",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("WallpaperWeather", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[95] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo96);
		JsonPropertyInfoValues<bool> propertyInfo97 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).WallpaperSpan,
			Setter = delegate(object obj, bool value)
			{
				((MeloraSettings)obj).WallpaperSpan = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "WallpaperSpan",
			JsonPropertyName = "wallpaperSpan",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("WallpaperSpan", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[96] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo97);
		JsonPropertyInfoValues<string> propertyInfo98 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).WallpaperFxMonitor,
			Setter = delegate(object obj, string? value)
			{
				((MeloraSettings)obj).WallpaperFxMonitor = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "WallpaperFxMonitor",
			JsonPropertyName = "wallpaperFxMonitor",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("WallpaperFxMonitor", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[97] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo98);
		JsonPropertyInfoValues<bool> propertyInfo99 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).KeySounds,
			Setter = delegate(object obj, bool value)
			{
				((MeloraSettings)obj).KeySounds = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "KeySounds",
			JsonPropertyName = "keySounds",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("KeySounds", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[98] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo99);
		JsonPropertyInfoValues<string> propertyInfo100 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).KeyProfile,
			Setter = delegate(object obj, string? value)
			{
				((MeloraSettings)obj).KeyProfile = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "KeyProfile",
			JsonPropertyName = "keyProfile",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("KeyProfile", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[99] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo100);
		array[99].IsGetNullable = false;
		array[99].IsSetNullable = false;
		JsonPropertyInfoValues<double> propertyInfo101 = new JsonPropertyInfoValues<double>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).KeyVolume,
			Setter = delegate(object obj, double value)
			{
				((MeloraSettings)obj).KeyVolume = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "KeyVolume",
			JsonPropertyName = "keyVolume",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("KeyVolume", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(double), Array.Empty<Type>(), null)
		};
		array[100] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo101);
		JsonPropertyInfoValues<bool> propertyInfo102 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).KeyRelease,
			Setter = delegate(object obj, bool value)
			{
				((MeloraSettings)obj).KeyRelease = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "KeyRelease",
			JsonPropertyName = "keyRelease",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("KeyRelease", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[101] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo102);
		JsonPropertyInfoValues<bool> propertyInfo103 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).SpeedShown,
			Setter = delegate(object obj, bool value)
			{
				((MeloraSettings)obj).SpeedShown = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "SpeedShown",
			JsonPropertyName = "speedShown",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("SpeedShown", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[102] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo103);
		JsonPropertyInfoValues<string> propertyInfo104 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).SpeedColor,
			Setter = delegate(object obj, string? value)
			{
				((MeloraSettings)obj).SpeedColor = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "SpeedColor",
			JsonPropertyName = "speedColor",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("SpeedColor", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[103] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo104);
		array[103].IsGetNullable = false;
		array[103].IsSetNullable = false;
		JsonPropertyInfoValues<int> propertyInfo105 = new JsonPropertyInfoValues<int>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).SpeedBest,
			Setter = delegate(object obj, int value)
			{
				((MeloraSettings)obj).SpeedBest = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "SpeedBest",
			JsonPropertyName = "speedBest",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("SpeedBest", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(int), Array.Empty<Type>(), null)
		};
		array[104] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo105);
		JsonPropertyInfoValues<double[]> propertyInfo106 = new JsonPropertyInfoValues<double[]>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).BuddyOrigin,
			Setter = delegate(object obj, double[]? value)
			{
				((MeloraSettings)obj).BuddyOrigin = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "BuddyOrigin",
			JsonPropertyName = "buddyOrigin",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("BuddyOrigin", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(double[]), Array.Empty<Type>(), null)
		};
		array[105] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo106);
		JsonPropertyInfoValues<string> propertyInfo107 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).WeatherCity,
			Setter = delegate(object obj, string? value)
			{
				((MeloraSettings)obj).WeatherCity = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "WeatherCity",
			JsonPropertyName = "weatherCity",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("WeatherCity", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[106] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo107);
		array[106].IsGetNullable = false;
		array[106].IsSetNullable = false;
		JsonPropertyInfoValues<double> propertyInfo108 = new JsonPropertyInfoValues<double>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).IslandTimer,
			Setter = delegate(object obj, double value)
			{
				((MeloraSettings)obj).IslandTimer = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "IslandTimer",
			JsonPropertyName = "islandTimer",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("IslandTimer", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(double), Array.Empty<Type>(), null)
		};
		array[107] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo108);
		JsonPropertyInfoValues<string> propertyInfo109 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).IslandNotes,
			Setter = delegate(object obj, string? value)
			{
				((MeloraSettings)obj).IslandNotes = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "IslandNotes",
			JsonPropertyName = "islandNotes",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("IslandNotes", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[108] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo109);
		array[108].IsGetNullable = false;
		array[108].IsSetNullable = false;
		JsonPropertyInfoValues<List<IslandTaskItem>> propertyInfo110 = new JsonPropertyInfoValues<List<IslandTaskItem>>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).IslandTasks,
			Setter = delegate(object obj, List<IslandTaskItem>? value)
			{
				((MeloraSettings)obj).IslandTasks = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "IslandTasks",
			JsonPropertyName = "islandTasks",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("IslandTasks", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(List<IslandTaskItem>), Array.Empty<Type>(), null)
		};
		array[109] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo110);
		array[109].IsGetNullable = false;
		array[109].IsSetNullable = false;
		JsonPropertyInfoValues<string> propertyInfo111 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).TimerSound,
			Setter = delegate(object obj, string? value)
			{
				((MeloraSettings)obj).TimerSound = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "TimerSound",
			JsonPropertyName = "timerSound",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("TimerSound", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[110] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo111);
		array[110].IsGetNullable = false;
		array[110].IsSetNullable = false;
		JsonPropertyInfoValues<double> propertyInfo112 = new JsonPropertyInfoValues<double>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).TimerVolume,
			Setter = delegate(object obj, double value)
			{
				((MeloraSettings)obj).TimerVolume = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "TimerVolume",
			JsonPropertyName = "timerVolume",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("TimerVolume", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(double), Array.Empty<Type>(), null)
		};
		array[111] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo112);
		JsonPropertyInfoValues<string> propertyInfo113 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).Performance,
			Setter = delegate(object obj, string? value)
			{
				((MeloraSettings)obj).Performance = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Performance",
			JsonPropertyName = "performance",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("Performance", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[112] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo113);
		array[112].IsGetNullable = false;
		array[112].IsSetNullable = false;
		JsonPropertyInfoValues<bool> propertyInfo114 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).ScreenSaver,
			Setter = delegate(object obj, bool value)
			{
				((MeloraSettings)obj).ScreenSaver = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "ScreenSaver",
			JsonPropertyName = "screenSaver",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("ScreenSaver", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[113] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo114);
		JsonPropertyInfoValues<int> propertyInfo115 = new JsonPropertyInfoValues<int>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).ScreenSaverMinutes,
			Setter = delegate(object obj, int value)
			{
				((MeloraSettings)obj).ScreenSaverMinutes = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "ScreenSaverMinutes",
			JsonPropertyName = "screenSaverMinutes",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("ScreenSaverMinutes", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(int), Array.Empty<Type>(), null)
		};
		array[114] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo115);
		JsonPropertyInfoValues<bool> propertyInfo116 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).ScreenSaverPassword,
			Setter = delegate(object obj, bool value)
			{
				((MeloraSettings)obj).ScreenSaverPassword = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "ScreenSaverPassword",
			JsonPropertyName = "screenSaverPassword",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("ScreenSaverPassword", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[115] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo116);
		JsonPropertyInfoValues<object> propertyInfo117 = new JsonPropertyInfoValues<object>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = null,
			Setter = null,
			IgnoreCondition = JsonIgnoreCondition.Always,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "TrialNoticeDismissed",
			JsonPropertyName = null,
			AttributeProviderFactory = () => (ICustomAttributeProvider)null
		};
		array[116] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo117);
		JsonPropertyInfoValues<bool> propertyInfo118 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraSettings),
			Converter = null,
			Getter = (object obj) => ((MeloraSettings)obj).LiveAlways,
			Setter = delegate(object obj, bool value)
			{
				((MeloraSettings)obj).LiveAlways = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "LiveAlways",
			JsonPropertyName = "liveAlways",
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("LiveAlways", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[117] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo118);
		return array;
	}

	private JsonTypeInfo<TaskbarLookSetting> Create_TaskbarLookSetting(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<TaskbarLookSetting> jsonTypeInfo))
		{
			JsonObjectInfoValues<TaskbarLookSetting> objectInfo = new JsonObjectInfoValues<TaskbarLookSetting>
			{
				ObjectCreator = () => new TaskbarLookSetting(),
				ObjectWithParameterizedConstructorCreator = null,
				PropertyMetadataInitializer = (JsonSerializerContext _) => TaskbarLookSettingPropInit(options),
				ConstructorParameterMetadataInitializer = null,
				ConstructorAttributeProviderFactory = () => typeof(TaskbarLookSetting).GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Array.Empty<Type>(), null),
				SerializeHandler = TaskbarLookSettingSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] TaskbarLookSettingPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[3];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(TaskbarLookSetting),
			Converter = null,
			Getter = (object obj) => ((TaskbarLookSetting)obj).Mode,
			Setter = delegate(object obj, string? value)
			{
				((TaskbarLookSetting)obj).Mode = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Mode",
			JsonPropertyName = "mode",
			AttributeProviderFactory = () => typeof(TaskbarLookSetting).GetProperty("Mode", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		array[0].IsGetNullable = false;
		array[0].IsSetNullable = false;
		JsonPropertyInfoValues<string> propertyInfo2 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(TaskbarLookSetting),
			Converter = null,
			Getter = (object obj) => ((TaskbarLookSetting)obj).Color,
			Setter = delegate(object obj, string? value)
			{
				((TaskbarLookSetting)obj).Color = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Color",
			JsonPropertyName = "color",
			AttributeProviderFactory = () => typeof(TaskbarLookSetting).GetProperty("Color", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		array[1].IsGetNullable = false;
		array[1].IsSetNullable = false;
		JsonPropertyInfoValues<bool> propertyInfo3 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(TaskbarLookSetting),
			Converter = null,
			Getter = (object obj) => ((TaskbarLookSetting)obj).Enabled,
			Setter = delegate(object obj, bool value)
			{
				((TaskbarLookSetting)obj).Enabled = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Enabled",
			JsonPropertyName = "enabled",
			AttributeProviderFactory = () => typeof(TaskbarLookSetting).GetProperty("Enabled", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		return array;
	}

	private void TaskbarLookSettingSerializeHandler(Utf8JsonWriter writer, TaskbarLookSetting? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteString(PropName_mode, value.Mode);
		writer.WriteString(PropName_color, value.Color);
		writer.WriteBoolean(PropName_enabled, value.Enabled);
		writer.WriteEndObject();
	}

	private JsonTypeInfo<TaskbarSettings> Create_TaskbarSettings(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<TaskbarSettings> jsonTypeInfo))
		{
			JsonObjectInfoValues<TaskbarSettings> objectInfo = new JsonObjectInfoValues<TaskbarSettings>
			{
				ObjectCreator = () => new TaskbarSettings(),
				ObjectWithParameterizedConstructorCreator = null,
				PropertyMetadataInitializer = (JsonSerializerContext _) => TaskbarSettingsPropInit(options),
				ConstructorParameterMetadataInitializer = null,
				ConstructorAttributeProviderFactory = () => typeof(TaskbarSettings).GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Array.Empty<Type>(), null),
				SerializeHandler = TaskbarSettingsSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] TaskbarSettingsPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[11];
		JsonPropertyInfoValues<bool> propertyInfo = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(TaskbarSettings),
			Converter = null,
			Getter = (object obj) => ((TaskbarSettings)obj).Enabled,
			Setter = delegate(object obj, bool value)
			{
				((TaskbarSettings)obj).Enabled = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Enabled",
			JsonPropertyName = "enabled",
			AttributeProviderFactory = () => typeof(TaskbarSettings).GetProperty("Enabled", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<string> propertyInfo2 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(TaskbarSettings),
			Converter = null,
			Getter = (object obj) => ((TaskbarSettings)obj).Mode,
			Setter = delegate(object obj, string? value)
			{
				((TaskbarSettings)obj).Mode = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Mode",
			JsonPropertyName = "mode",
			AttributeProviderFactory = () => typeof(TaskbarSettings).GetProperty("Mode", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		array[1].IsGetNullable = false;
		array[1].IsSetNullable = false;
		JsonPropertyInfoValues<string> propertyInfo3 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(TaskbarSettings),
			Converter = null,
			Getter = (object obj) => ((TaskbarSettings)obj).Color,
			Setter = delegate(object obj, string? value)
			{
				((TaskbarSettings)obj).Color = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Color",
			JsonPropertyName = "color",
			AttributeProviderFactory = () => typeof(TaskbarSettings).GetProperty("Color", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		array[2].IsGetNullable = false;
		array[2].IsSetNullable = false;
		JsonPropertyInfoValues<bool> propertyInfo4 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(TaskbarSettings),
			Converter = null,
			Getter = (object obj) => ((TaskbarSettings)obj).HideLine,
			Setter = delegate(object obj, bool value)
			{
				((TaskbarSettings)obj).HideLine = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "HideLine",
			JsonPropertyName = "hideLine",
			AttributeProviderFactory = () => typeof(TaskbarSettings).GetProperty("HideLine", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[3] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo4);
		JsonPropertyInfoValues<bool> propertyInfo5 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(TaskbarSettings),
			Converter = null,
			Getter = (object obj) => ((TaskbarSettings)obj).AllowWithMods,
			Setter = delegate(object obj, bool value)
			{
				((TaskbarSettings)obj).AllowWithMods = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "AllowWithMods",
			JsonPropertyName = "allowWithMods",
			AttributeProviderFactory = () => typeof(TaskbarSettings).GetProperty("AllowWithMods", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[4] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo5);
		JsonPropertyInfoValues<TaskbarLookSetting> propertyInfo6 = new JsonPropertyInfoValues<TaskbarLookSetting>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(TaskbarSettings),
			Converter = null,
			Getter = (object obj) => ((TaskbarSettings)obj).VisibleWindow,
			Setter = delegate(object obj, TaskbarLookSetting? value)
			{
				((TaskbarSettings)obj).VisibleWindow = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "VisibleWindow",
			JsonPropertyName = "visibleWindow",
			AttributeProviderFactory = () => typeof(TaskbarSettings).GetProperty("VisibleWindow", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(TaskbarLookSetting), Array.Empty<Type>(), null)
		};
		array[5] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo6);
		array[5].IsGetNullable = false;
		array[5].IsSetNullable = false;
		JsonPropertyInfoValues<TaskbarLookSetting> propertyInfo7 = new JsonPropertyInfoValues<TaskbarLookSetting>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(TaskbarSettings),
			Converter = null,
			Getter = (object obj) => ((TaskbarSettings)obj).MaximisedWindow,
			Setter = delegate(object obj, TaskbarLookSetting? value)
			{
				((TaskbarSettings)obj).MaximisedWindow = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "MaximisedWindow",
			JsonPropertyName = "maximisedWindow",
			AttributeProviderFactory = () => typeof(TaskbarSettings).GetProperty("MaximisedWindow", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(TaskbarLookSetting), Array.Empty<Type>(), null)
		};
		array[6] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo7);
		array[6].IsGetNullable = false;
		array[6].IsSetNullable = false;
		JsonPropertyInfoValues<TaskbarLookSetting> propertyInfo8 = new JsonPropertyInfoValues<TaskbarLookSetting>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(TaskbarSettings),
			Converter = null,
			Getter = (object obj) => ((TaskbarSettings)obj).Start,
			Setter = delegate(object obj, TaskbarLookSetting? value)
			{
				((TaskbarSettings)obj).Start = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Start",
			JsonPropertyName = "start",
			AttributeProviderFactory = () => typeof(TaskbarSettings).GetProperty("Start", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(TaskbarLookSetting), Array.Empty<Type>(), null)
		};
		array[7] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo8);
		array[7].IsGetNullable = false;
		array[7].IsSetNullable = false;
		JsonPropertyInfoValues<TaskbarLookSetting> propertyInfo9 = new JsonPropertyInfoValues<TaskbarLookSetting>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(TaskbarSettings),
			Converter = null,
			Getter = (object obj) => ((TaskbarSettings)obj).Search,
			Setter = delegate(object obj, TaskbarLookSetting? value)
			{
				((TaskbarSettings)obj).Search = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Search",
			JsonPropertyName = "search",
			AttributeProviderFactory = () => typeof(TaskbarSettings).GetProperty("Search", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(TaskbarLookSetting), Array.Empty<Type>(), null)
		};
		array[8] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo9);
		array[8].IsGetNullable = false;
		array[8].IsSetNullable = false;
		JsonPropertyInfoValues<TaskbarLookSetting> propertyInfo10 = new JsonPropertyInfoValues<TaskbarLookSetting>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(TaskbarSettings),
			Converter = null,
			Getter = (object obj) => ((TaskbarSettings)obj).TaskView,
			Setter = delegate(object obj, TaskbarLookSetting? value)
			{
				((TaskbarSettings)obj).TaskView = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "TaskView",
			JsonPropertyName = "taskView",
			AttributeProviderFactory = () => typeof(TaskbarSettings).GetProperty("TaskView", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(TaskbarLookSetting), Array.Empty<Type>(), null)
		};
		array[9] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo10);
		array[9].IsGetNullable = false;
		array[9].IsSetNullable = false;
		JsonPropertyInfoValues<object> propertyInfo11 = new JsonPropertyInfoValues<object>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(TaskbarSettings),
			Converter = null,
			Getter = null,
			Setter = null,
			IgnoreCondition = JsonIgnoreCondition.Always,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "States",
			JsonPropertyName = null,
			AttributeProviderFactory = () => (ICustomAttributeProvider)null
		};
		array[10] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo11);
		array[10].IsGetNullable = false;
		return array;
	}

	private void TaskbarSettingsSerializeHandler(Utf8JsonWriter writer, TaskbarSettings? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteBoolean(PropName_enabled, value.Enabled);
		writer.WriteString(PropName_mode, value.Mode);
		writer.WriteString(PropName_color, value.Color);
		writer.WriteBoolean(PropName_hideLine, value.HideLine);
		writer.WriteBoolean(PropName_allowWithMods, value.AllowWithMods);
		writer.WritePropertyName(PropName_visibleWindow);
		TaskbarLookSettingSerializeHandler(writer, value.VisibleWindow);
		writer.WritePropertyName(PropName_maximisedWindow);
		TaskbarLookSettingSerializeHandler(writer, value.MaximisedWindow);
		writer.WritePropertyName(PropName_start);
		TaskbarLookSettingSerializeHandler(writer, value.Start);
		writer.WritePropertyName(PropName_search);
		TaskbarLookSettingSerializeHandler(writer, value.Search);
		writer.WritePropertyName(PropName_taskView);
		TaskbarLookSettingSerializeHandler(writer, value.TaskView);
		writer.WriteEndObject();
	}

	private JsonTypeInfo<Dictionary<string, JsonElement>> Create_DictionaryStringJsonElement(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<Dictionary<string, JsonElement>> jsonTypeInfo))
		{
			JsonCollectionInfoValues<Dictionary<string, JsonElement>> collectionInfo = new JsonCollectionInfoValues<Dictionary<string, JsonElement>>
			{
				ObjectCreator = () => new Dictionary<string, JsonElement>(),
				SerializeHandler = DictionaryStringJsonElementSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateDictionaryInfo<Dictionary<string, JsonElement>, string, JsonElement>(options, collectionInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private void DictionaryStringJsonElementSerializeHandler(Utf8JsonWriter writer, Dictionary<string, JsonElement>? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		foreach (KeyValuePair<string, JsonElement> item in value)
		{
			writer.WritePropertyName(item.Key);
			JsonSerializer.Serialize(writer, item.Value, JsonElement);
		}
		writer.WriteEndObject();
	}

	private JsonTypeInfo<List<IslandTaskItem>> Create_ListIslandTaskItem(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<List<IslandTaskItem>> jsonTypeInfo))
		{
			JsonCollectionInfoValues<List<IslandTaskItem>> collectionInfo = new JsonCollectionInfoValues<List<IslandTaskItem>>
			{
				ObjectCreator = () => new List<IslandTaskItem>(),
				SerializeHandler = ListIslandTaskItemSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateListInfo<List<IslandTaskItem>, IslandTaskItem>(options, collectionInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private void ListIslandTaskItemSerializeHandler(Utf8JsonWriter writer, List<IslandTaskItem>? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartArray();
		for (int i = 0; i < value.Count; i++)
		{
			IslandTaskItemSerializeHandler(writer, value[i]);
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

	private JsonTypeInfo<DateTimeOffset?> Create_NullableDateTimeOffset(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<DateTimeOffset?> jsonTypeInfo))
		{
			JsonConverter nullableConverter = JsonMetadataServices.GetNullableConverter<DateTimeOffset>(options);
			jsonTypeInfo = JsonMetadataServices.CreateValueInfo<DateTimeOffset?>(options, nullableConverter);
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private JsonTypeInfo<JsonElement> Create_JsonElement(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<JsonElement> jsonTypeInfo))
		{
			jsonTypeInfo = JsonMetadataServices.CreateValueInfo<JsonElement>(options, JsonMetadataServices.JsonElementConverter);
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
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

	public SettingsJson()
		: base(null)
	{
	}

	public SettingsJson(JsonSerializerOptions options)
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
		if (type == typeof(double?))
		{
			return Create_NullableDouble(options);
		}
		if (type == typeof(double[]))
		{
			return Create_DoubleArray(options);
		}
		if (type == typeof(IslandTaskItem))
		{
			return Create_IslandTaskItem(options);
		}
		if (type == typeof(MeloraSettings))
		{
			return Create_MeloraSettings(options);
		}
		if (type == typeof(TaskbarLookSetting))
		{
			return Create_TaskbarLookSetting(options);
		}
		if (type == typeof(TaskbarSettings))
		{
			return Create_TaskbarSettings(options);
		}
		if (type == typeof(Dictionary<string, JsonElement>))
		{
			return Create_DictionaryStringJsonElement(options);
		}
		if (type == typeof(List<IslandTaskItem>))
		{
			return Create_ListIslandTaskItem(options);
		}
		if (type == typeof(DateTimeOffset))
		{
			return Create_DateTimeOffset(options);
		}
		if (type == typeof(DateTimeOffset?))
		{
			return Create_NullableDateTimeOffset(options);
		}
		if (type == typeof(JsonElement))
		{
			return Create_JsonElement(options);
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
