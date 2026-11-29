using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Melora.Audio;
using Melora.Displays;
using Melora.Media;
using Melora.Settings;
using Melora.Taskbar;
using Melora.Updates;
using Melora.Wallpapers;

namespace Melora.Ipc;

[JsonSourceGenerationOptions(DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(UiMessage))]
[GeneratedCode("System.Text.Json.SourceGeneration", "10.0.15.3008")]
internal sealed class UiJson : JsonSerializerContext, IJsonTypeInfoResolver
{
	private JsonTypeInfo<bool>? _Boolean;

	private JsonTypeInfo<bool?>? _NullableBoolean;

	private JsonTypeInfo<byte[]>? _ByteArray;

	private JsonTypeInfo<double>? _Double;

	private JsonTypeInfo<double?>? _NullableDouble;

	private JsonTypeInfo<double[]>? _DoubleArray;

	private JsonTypeInfo<AppAudio>? _AppAudio;

	private JsonTypeInfo<MixerState>? _MixerState;

	private JsonTypeInfo<OutputDevice>? _OutputDevice;

	private JsonTypeInfo<OutputKind>? _OutputKind;

	private JsonTypeInfo<DisplayInfo>? _DisplayInfo;

	private JsonTypeInfo<LicenceState>? _LicenceState;

	private JsonTypeInfo<PreviewMessage>? _PreviewMessage;

	private JsonTypeInfo<TrackState>? _TrackState;

	private JsonTypeInfo<UiMessage>? _UiMessage;

	private JsonTypeInfo<UpdateState>? _UpdateState;

	private JsonTypeInfo<Track>? _Track;

	private JsonTypeInfo<IslandTaskItem>? _IslandTaskItem;

	private JsonTypeInfo<MeloraSettings>? _MeloraSettings;

	private JsonTypeInfo<TaskbarLookSetting>? _TaskbarLookSetting;

	private JsonTypeInfo<TaskbarSettings>? _TaskbarSettings;

	private JsonTypeInfo<MeloraRelease>? _MeloraRelease;

	private JsonTypeInfo<MeloraRelease.Highlight>? _Highlight;

	private JsonTypeInfo<OwnWallpaperSet>? _OwnWallpaperSet;

	private JsonTypeInfo<Dictionary<string, double>>? _DictionaryStringDouble;

	private JsonTypeInfo<Dictionary<string, JsonElement>>? _DictionaryStringJsonElement;

	private JsonTypeInfo<Dictionary<string, string>>? _DictionaryStringString;

	private JsonTypeInfo<IReadOnlyList<AppAudio>>? _IReadOnlyListAppAudio;

	private JsonTypeInfo<IReadOnlyList<OutputDevice>>? _IReadOnlyListOutputDevice;

	private JsonTypeInfo<List<DisplayInfo>>? _ListDisplayInfo;

	private JsonTypeInfo<List<IslandTaskItem>>? _ListIslandTaskItem;

	private JsonTypeInfo<List<MeloraRelease.Highlight>>? _ListHighlight;

	private JsonTypeInfo<List<string>>? _ListString;

	private JsonTypeInfo<DateTimeOffset>? _DateTimeOffset;

	private JsonTypeInfo<DateTimeOffset?>? _NullableDateTimeOffset;

	private JsonTypeInfo<JsonElement>? _JsonElement;

	private JsonTypeInfo<int>? _Int32;

	private JsonTypeInfo<int[]>? _Int32Array;

	private JsonTypeInfo<long>? _Int64;

	private JsonTypeInfo<long?>? _NullableInt64;

	private JsonTypeInfo<string>? _String;

	private JsonTypeInfo<string[]>? _StringArray;

	private JsonTypeInfo<uint>? _UInt32;

	private JsonTypeInfo<uint?>? _NullableUInt32;

	private static readonly JsonSerializerOptions s_defaultOptions = new JsonSerializerOptions
	{
		DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
	};

	private const BindingFlags InstanceMemberBindingFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

	private static readonly JsonEncodedText PropName_key = JsonEncodedText.Encode("key");

	private static readonly JsonEncodedText PropName_name = JsonEncodedText.Encode("name");

	private static readonly JsonEncodedText PropName_icon = JsonEncodedText.Encode("icon");

	private static readonly JsonEncodedText PropName_volume = JsonEncodedText.Encode("volume");

	private static readonly JsonEncodedText PropName_muted = JsonEncodedText.Encode("muted");

	private static readonly JsonEncodedText PropName_output = JsonEncodedText.Encode("output");

	private static readonly JsonEncodedText PropName_active = JsonEncodedText.Encode("active");

	private static readonly JsonEncodedText PropName_outputs = JsonEncodedText.Encode("outputs");

	private static readonly JsonEncodedText PropName_default = JsonEncodedText.Encode("default");

	private static readonly JsonEncodedText PropName_apps = JsonEncodedText.Encode("apps");

	private static readonly JsonEncodedText PropName_perAppOutput = JsonEncodedText.Encode("perAppOutput");

	private static readonly JsonEncodedText PropName_brightness = JsonEncodedText.Encode("brightness");

	private static readonly JsonEncodedText PropName_id = JsonEncodedText.Encode("id");

	private static readonly JsonEncodedText PropName_kind = JsonEncodedText.Encode("kind");

	private static readonly JsonEncodedText PropName_Id = JsonEncodedText.Encode("Id");

	private static readonly JsonEncodedText PropName_Name = JsonEncodedText.Encode("Name");

	private static readonly JsonEncodedText PropName_Left = JsonEncodedText.Encode("Left");

	private static readonly JsonEncodedText PropName_Top = JsonEncodedText.Encode("Top");

	private static readonly JsonEncodedText PropName_Width = JsonEncodedText.Encode("Width");

	private static readonly JsonEncodedText PropName_Height = JsonEncodedText.Encode("Height");

	private static readonly JsonEncodedText PropName_Scale = JsonEncodedText.Encode("Scale");

	private static readonly JsonEncodedText PropName_Main = JsonEncodedText.Encode("Main");

	private static readonly JsonEncodedText PropName_BuiltIn = JsonEncodedText.Encode("BuiltIn");

	private static readonly JsonEncodedText PropName_Key = JsonEncodedText.Encode("Key");

	private static readonly JsonEncodedText PropName_Status = JsonEncodedText.Encode("Status");

	private static readonly JsonEncodedText PropName_DaysLeft = JsonEncodedText.Encode("DaysLeft");

	private static readonly JsonEncodedText PropName_Code = JsonEncodedText.Encode("Code");

	private static readonly JsonEncodedText PropName_Problem = JsonEncodedText.Encode("Problem");

	private static readonly JsonEncodedText PropName_Working = JsonEncodedText.Encode("Working");

	private static readonly JsonEncodedText PropName_TrialEndsMs = JsonEncodedText.Encode("TrialEndsMs");

	private static readonly JsonEncodedText PropName_number = JsonEncodedText.Encode("number");

	private static readonly JsonEncodedText PropName_part = JsonEncodedText.Encode("part");

	private static readonly JsonEncodedText PropName_width = JsonEncodedText.Encode("width");

	private static readonly JsonEncodedText PropName_height = JsonEncodedText.Encode("height");

	private static readonly JsonEncodedText PropName_path = JsonEncodedText.Encode("path");

	private static readonly JsonEncodedText PropName_problem = JsonEncodedText.Encode("problem");

	private static readonly JsonEncodedText PropName_Track = JsonEncodedText.Encode("Track");

	private static readonly JsonEncodedText PropName_Position = JsonEncodedText.Encode("Position");

	private static readonly JsonEncodedText PropName_AtUnixMs = JsonEncodedText.Encode("AtUnixMs");

	private static readonly JsonEncodedText PropName_ArtworkKey = JsonEncodedText.Encode("ArtworkKey");

	private static readonly JsonEncodedText PropName_type = JsonEncodedText.Encode("type");

	private static readonly JsonEncodedText PropName_arg = JsonEncodedText.Encode("arg");

	private static readonly JsonEncodedText PropName_text = JsonEncodedText.Encode("text");

	private static readonly JsonEncodedText PropName_anchor = JsonEncodedText.Encode("anchor");

	private static readonly JsonEncodedText PropName_settings = JsonEncodedText.Encode("settings");

	private static readonly JsonEncodedText PropName_track = JsonEncodedText.Encode("track");

	private static readonly JsonEncodedText PropName_islandMusic = JsonEncodedText.Encode("islandMusic");

	private static readonly JsonEncodedText PropName_artwork = JsonEncodedText.Encode("artwork");

	private static readonly JsonEncodedText PropName_tint = JsonEncodedText.Encode("tint");

	private static readonly JsonEncodedText PropName_update = JsonEncodedText.Encode("update");

	private static readonly JsonEncodedText PropName_licence = JsonEncodedText.Encode("licence");

	private static readonly JsonEncodedText PropName_seq = JsonEncodedText.Encode("seq");

	private static readonly JsonEncodedText PropName_mixer = JsonEncodedText.Encode("mixer");

	private static readonly JsonEncodedText PropName_peaks = JsonEncodedText.Encode("peaks");

	private static readonly JsonEncodedText PropName_target = JsonEncodedText.Encode("target");

	private static readonly JsonEncodedText PropName_login = JsonEncodedText.Encode("login");

	private static readonly JsonEncodedText PropName_glowDeaf = JsonEncodedText.Encode("glowDeaf");

	private static readonly JsonEncodedText PropName_hotkeysTaken = JsonEncodedText.Encode("hotkeysTaken");

	private static readonly JsonEncodedText PropName_hotkeysTyping = JsonEncodedText.Encode("hotkeysTyping");

	private static readonly JsonEncodedText PropName_weather = JsonEncodedText.Encode("weather");

	private static readonly JsonEncodedText PropName_displays = JsonEncodedText.Encode("displays");

	private static readonly JsonEncodedText PropName_screenSaverBlocked = JsonEncodedText.Encode("screenSaverBlocked");

	private static readonly JsonEncodedText PropName_liveTrouble = JsonEncodedText.Encode("liveTrouble");

	private static readonly JsonEncodedText PropName_wallpaper = JsonEncodedText.Encode("wallpaper");

	private static readonly JsonEncodedText PropName_wallpaperSet = JsonEncodedText.Encode("wallpaperSet");

	private static readonly JsonEncodedText PropName_wallpaperTarget = JsonEncodedText.Encode("wallpaperTarget");

	private static readonly JsonEncodedText PropName_ms = JsonEncodedText.Encode("ms");

	private static readonly JsonEncodedText PropName_preview = JsonEncodedText.Encode("preview");

	private static readonly JsonEncodedText PropName_Phase = JsonEncodedText.Encode("Phase");

	private static readonly JsonEncodedText PropName_Current = JsonEncodedText.Encode("Current");

	private static readonly JsonEncodedText PropName_Release = JsonEncodedText.Encode("Release");

	private static readonly JsonEncodedText PropName_Received = JsonEncodedText.Encode("Received");

	private static readonly JsonEncodedText PropName_Total = JsonEncodedText.Encode("Total");

	private static readonly JsonEncodedText PropName_LastCheckedMs = JsonEncodedText.Encode("LastCheckedMs");

	private static readonly JsonEncodedText PropName_AutoCheck = JsonEncodedText.Encode("AutoCheck");

	private static readonly JsonEncodedText PropName_App = JsonEncodedText.Encode("App");

	private static readonly JsonEncodedText PropName_Title = JsonEncodedText.Encode("Title");

	private static readonly JsonEncodedText PropName_Artist = JsonEncodedText.Encode("Artist");

	private static readonly JsonEncodedText PropName_Playing = JsonEncodedText.Encode("Playing");

	private static readonly JsonEncodedText PropName_Duration = JsonEncodedText.Encode("Duration");

	private static readonly JsonEncodedText PropName_Album = JsonEncodedText.Encode("Album");

	private static readonly JsonEncodedText PropName_AlbumArtist = JsonEncodedText.Encode("AlbumArtist");

	private static readonly JsonEncodedText PropName_Video = JsonEncodedText.Encode("Video");

	private static readonly JsonEncodedText PropName_Site = JsonEncodedText.Encode("Site");

	private static readonly JsonEncodedText PropName_Controls = JsonEncodedText.Encode("Controls");

	private static readonly JsonEncodedText PropName_Shuffle = JsonEncodedText.Encode("Shuffle");

	private static readonly JsonEncodedText PropName_NotMusic = JsonEncodedText.Encode("NotMusic");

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

	private static readonly JsonEncodedText PropName_version = JsonEncodedText.Encode("version");

	private static readonly JsonEncodedText PropName_build = JsonEncodedText.Encode("build");

	private static readonly JsonEncodedText PropName_date = JsonEncodedText.Encode("date");

	private static readonly JsonEncodedText PropName_url = JsonEncodedText.Encode("url");

	private static readonly JsonEncodedText PropName_size = JsonEncodedText.Encode("size");

	private static readonly JsonEncodedText PropName_sha256 = JsonEncodedText.Encode("sha256");

	private static readonly JsonEncodedText PropName_minimumSystem = JsonEncodedText.Encode("minimumSystem");

	private static readonly JsonEncodedText PropName_highlights = JsonEncodedText.Encode("highlights");

	private static readonly JsonEncodedText PropName_added = JsonEncodedText.Encode("added");

	private static readonly JsonEncodedText PropName_fixed = JsonEncodedText.Encode("fixed");

	private static readonly JsonEncodedText PropName_symbol = JsonEncodedText.Encode("symbol");

	private static readonly JsonEncodedText PropName_Path = JsonEncodedText.Encode("Path");

	private static readonly JsonEncodedText PropName_Monitor = JsonEncodedText.Encode("Monitor");

	private static readonly JsonEncodedText PropName_Before = JsonEncodedText.Encode("Before");

	private static readonly JsonEncodedText PropName_AtMs = JsonEncodedText.Encode("AtMs");

	public JsonTypeInfo<bool> Boolean => _Boolean ?? (_Boolean = (JsonTypeInfo<bool>)base.Options.GetTypeInfo(typeof(bool)));

	public JsonTypeInfo<bool?> NullableBoolean => _NullableBoolean ?? (_NullableBoolean = (JsonTypeInfo<bool?>)base.Options.GetTypeInfo(typeof(bool?)));

	public JsonTypeInfo<byte[]> ByteArray => _ByteArray ?? (_ByteArray = (JsonTypeInfo<byte[]>)base.Options.GetTypeInfo(typeof(byte[])));

	public JsonTypeInfo<double> Double => _Double ?? (_Double = (JsonTypeInfo<double>)base.Options.GetTypeInfo(typeof(double)));

	public JsonTypeInfo<double?> NullableDouble => _NullableDouble ?? (_NullableDouble = (JsonTypeInfo<double?>)base.Options.GetTypeInfo(typeof(double?)));

	public JsonTypeInfo<double[]> DoubleArray => _DoubleArray ?? (_DoubleArray = (JsonTypeInfo<double[]>)base.Options.GetTypeInfo(typeof(double[])));

	public JsonTypeInfo<AppAudio> AppAudio => _AppAudio ?? (_AppAudio = (JsonTypeInfo<AppAudio>)base.Options.GetTypeInfo(typeof(AppAudio)));

	public JsonTypeInfo<MixerState> MixerState => _MixerState ?? (_MixerState = (JsonTypeInfo<MixerState>)base.Options.GetTypeInfo(typeof(MixerState)));

	public JsonTypeInfo<OutputDevice> OutputDevice => _OutputDevice ?? (_OutputDevice = (JsonTypeInfo<OutputDevice>)base.Options.GetTypeInfo(typeof(OutputDevice)));

	public JsonTypeInfo<OutputKind> OutputKind => _OutputKind ?? (_OutputKind = (JsonTypeInfo<OutputKind>)base.Options.GetTypeInfo(typeof(OutputKind)));

	public JsonTypeInfo<DisplayInfo> DisplayInfo => _DisplayInfo ?? (_DisplayInfo = (JsonTypeInfo<DisplayInfo>)base.Options.GetTypeInfo(typeof(DisplayInfo)));

	public JsonTypeInfo<LicenceState> LicenceState => _LicenceState ?? (_LicenceState = (JsonTypeInfo<LicenceState>)base.Options.GetTypeInfo(typeof(LicenceState)));

	public JsonTypeInfo<PreviewMessage> PreviewMessage => _PreviewMessage ?? (_PreviewMessage = (JsonTypeInfo<PreviewMessage>)base.Options.GetTypeInfo(typeof(PreviewMessage)));

	public JsonTypeInfo<TrackState> TrackState => _TrackState ?? (_TrackState = (JsonTypeInfo<TrackState>)base.Options.GetTypeInfo(typeof(TrackState)));

	public JsonTypeInfo<UiMessage> UiMessage => _UiMessage ?? (_UiMessage = (JsonTypeInfo<UiMessage>)base.Options.GetTypeInfo(typeof(UiMessage)));

	public JsonTypeInfo<UpdateState> UpdateState => _UpdateState ?? (_UpdateState = (JsonTypeInfo<UpdateState>)base.Options.GetTypeInfo(typeof(UpdateState)));

	public JsonTypeInfo<Track> Track => _Track ?? (_Track = (JsonTypeInfo<Track>)base.Options.GetTypeInfo(typeof(Track)));

	public JsonTypeInfo<IslandTaskItem> IslandTaskItem => _IslandTaskItem ?? (_IslandTaskItem = (JsonTypeInfo<IslandTaskItem>)base.Options.GetTypeInfo(typeof(IslandTaskItem)));

	public JsonTypeInfo<MeloraSettings> MeloraSettings => _MeloraSettings ?? (_MeloraSettings = (JsonTypeInfo<MeloraSettings>)base.Options.GetTypeInfo(typeof(MeloraSettings)));

	public JsonTypeInfo<TaskbarLookSetting> TaskbarLookSetting => _TaskbarLookSetting ?? (_TaskbarLookSetting = (JsonTypeInfo<TaskbarLookSetting>)base.Options.GetTypeInfo(typeof(TaskbarLookSetting)));

	public JsonTypeInfo<TaskbarSettings> TaskbarSettings => _TaskbarSettings ?? (_TaskbarSettings = (JsonTypeInfo<TaskbarSettings>)base.Options.GetTypeInfo(typeof(TaskbarSettings)));

	public JsonTypeInfo<MeloraRelease> MeloraRelease => _MeloraRelease ?? (_MeloraRelease = (JsonTypeInfo<MeloraRelease>)base.Options.GetTypeInfo(typeof(MeloraRelease)));

	public JsonTypeInfo<MeloraRelease.Highlight> Highlight => _Highlight ?? (_Highlight = (JsonTypeInfo<MeloraRelease.Highlight>)base.Options.GetTypeInfo(typeof(MeloraRelease.Highlight)));

	public JsonTypeInfo<OwnWallpaperSet> OwnWallpaperSet => _OwnWallpaperSet ?? (_OwnWallpaperSet = (JsonTypeInfo<OwnWallpaperSet>)base.Options.GetTypeInfo(typeof(OwnWallpaperSet)));

	public JsonTypeInfo<Dictionary<string, double>> DictionaryStringDouble => _DictionaryStringDouble ?? (_DictionaryStringDouble = (JsonTypeInfo<Dictionary<string, double>>)base.Options.GetTypeInfo(typeof(Dictionary<string, double>)));

	public JsonTypeInfo<Dictionary<string, JsonElement>> DictionaryStringJsonElement => _DictionaryStringJsonElement ?? (_DictionaryStringJsonElement = (JsonTypeInfo<Dictionary<string, JsonElement>>)base.Options.GetTypeInfo(typeof(Dictionary<string, JsonElement>)));

	public JsonTypeInfo<Dictionary<string, string>> DictionaryStringString => _DictionaryStringString ?? (_DictionaryStringString = (JsonTypeInfo<Dictionary<string, string>>)base.Options.GetTypeInfo(typeof(Dictionary<string, string>)));

	public JsonTypeInfo<IReadOnlyList<AppAudio>> IReadOnlyListAppAudio => _IReadOnlyListAppAudio ?? (_IReadOnlyListAppAudio = (JsonTypeInfo<IReadOnlyList<AppAudio>>)base.Options.GetTypeInfo(typeof(IReadOnlyList<AppAudio>)));

	public JsonTypeInfo<IReadOnlyList<OutputDevice>> IReadOnlyListOutputDevice => _IReadOnlyListOutputDevice ?? (_IReadOnlyListOutputDevice = (JsonTypeInfo<IReadOnlyList<OutputDevice>>)base.Options.GetTypeInfo(typeof(IReadOnlyList<OutputDevice>)));

	public JsonTypeInfo<List<DisplayInfo>> ListDisplayInfo => _ListDisplayInfo ?? (_ListDisplayInfo = (JsonTypeInfo<List<DisplayInfo>>)base.Options.GetTypeInfo(typeof(List<DisplayInfo>)));

	public JsonTypeInfo<List<IslandTaskItem>> ListIslandTaskItem => _ListIslandTaskItem ?? (_ListIslandTaskItem = (JsonTypeInfo<List<IslandTaskItem>>)base.Options.GetTypeInfo(typeof(List<IslandTaskItem>)));

	public JsonTypeInfo<List<MeloraRelease.Highlight>> ListHighlight => _ListHighlight ?? (_ListHighlight = (JsonTypeInfo<List<MeloraRelease.Highlight>>)base.Options.GetTypeInfo(typeof(List<MeloraRelease.Highlight>)));

	public JsonTypeInfo<List<string>> ListString => _ListString ?? (_ListString = (JsonTypeInfo<List<string>>)base.Options.GetTypeInfo(typeof(List<string>)));

	public JsonTypeInfo<DateTimeOffset> DateTimeOffset => _DateTimeOffset ?? (_DateTimeOffset = (JsonTypeInfo<DateTimeOffset>)base.Options.GetTypeInfo(typeof(DateTimeOffset)));

	public JsonTypeInfo<DateTimeOffset?> NullableDateTimeOffset => _NullableDateTimeOffset ?? (_NullableDateTimeOffset = (JsonTypeInfo<DateTimeOffset?>)base.Options.GetTypeInfo(typeof(DateTimeOffset?)));

	public JsonTypeInfo<JsonElement> JsonElement => _JsonElement ?? (_JsonElement = (JsonTypeInfo<JsonElement>)base.Options.GetTypeInfo(typeof(JsonElement)));

	public JsonTypeInfo<int> Int32 => _Int32 ?? (_Int32 = (JsonTypeInfo<int>)base.Options.GetTypeInfo(typeof(int)));

	public JsonTypeInfo<int[]> Int32Array => _Int32Array ?? (_Int32Array = (JsonTypeInfo<int[]>)base.Options.GetTypeInfo(typeof(int[])));

	public JsonTypeInfo<long> Int64 => _Int64 ?? (_Int64 = (JsonTypeInfo<long>)base.Options.GetTypeInfo(typeof(long)));

	public JsonTypeInfo<long?> NullableInt64 => _NullableInt64 ?? (_NullableInt64 = (JsonTypeInfo<long?>)base.Options.GetTypeInfo(typeof(long?)));

	public JsonTypeInfo<string> String => _String ?? (_String = (JsonTypeInfo<string>)base.Options.GetTypeInfo(typeof(string)));

	public JsonTypeInfo<string[]> StringArray => _StringArray ?? (_StringArray = (JsonTypeInfo<string[]>)base.Options.GetTypeInfo(typeof(string[])));

	public JsonTypeInfo<uint> UInt32 => _UInt32 ?? (_UInt32 = (JsonTypeInfo<uint>)base.Options.GetTypeInfo(typeof(uint)));

	public JsonTypeInfo<uint?> NullableUInt32 => _NullableUInt32 ?? (_NullableUInt32 = (JsonTypeInfo<uint?>)base.Options.GetTypeInfo(typeof(uint?)));

	public static UiJson Default { get; } = new UiJson(new JsonSerializerOptions(s_defaultOptions));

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

	private JsonTypeInfo<bool?> Create_NullableBoolean(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<bool?> jsonTypeInfo))
		{
			JsonConverter nullableConverter = JsonMetadataServices.GetNullableConverter<bool>(options);
			jsonTypeInfo = JsonMetadataServices.CreateValueInfo<bool?>(options, nullableConverter);
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private JsonTypeInfo<byte[]> Create_ByteArray(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<byte[]> jsonTypeInfo))
		{
			jsonTypeInfo = JsonMetadataServices.CreateValueInfo<byte[]>(options, JsonMetadataServices.ByteArrayConverter);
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

	private JsonTypeInfo<AppAudio> Create_AppAudio(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<AppAudio> jsonTypeInfo))
		{
			JsonObjectInfoValues<AppAudio> objectInfo = new JsonObjectInfoValues<AppAudio>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new AppAudio((string)args[0], (string)args[1], (string)args[2], (double)args[3], (bool)args[4], (string)args[5], (bool)args[6]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => AppAudioPropInit(options),
				ConstructorParameterMetadataInitializer = AppAudioCtorParamInit,
				ConstructorAttributeProviderFactory = () => typeof(AppAudio).GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[7]
				{
					typeof(string),
					typeof(string),
					typeof(string),
					typeof(double),
					typeof(bool),
					typeof(string),
					typeof(bool)
				}, null),
				SerializeHandler = AppAudioSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] AppAudioPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[7];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(AppAudio),
			Converter = null,
			Getter = (object obj) => ((AppAudio)obj).Key,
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
			AttributeProviderFactory = () => typeof(AppAudio).GetProperty("Key", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		array[0].IsGetNullable = false;
		array[0].IsSetNullable = false;
		JsonPropertyInfoValues<string> propertyInfo2 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(AppAudio),
			Converter = null,
			Getter = (object obj) => ((AppAudio)obj).Name,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Name",
			JsonPropertyName = "name",
			AttributeProviderFactory = () => typeof(AppAudio).GetProperty("Name", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		array[1].IsGetNullable = false;
		array[1].IsSetNullable = false;
		JsonPropertyInfoValues<string> propertyInfo3 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(AppAudio),
			Converter = null,
			Getter = (object obj) => ((AppAudio)obj).IconPath,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "IconPath",
			JsonPropertyName = "icon",
			AttributeProviderFactory = () => typeof(AppAudio).GetProperty("IconPath", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		JsonPropertyInfoValues<double> propertyInfo4 = new JsonPropertyInfoValues<double>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(AppAudio),
			Converter = null,
			Getter = (object obj) => ((AppAudio)obj).Volume,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Volume",
			JsonPropertyName = "volume",
			AttributeProviderFactory = () => typeof(AppAudio).GetProperty("Volume", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(double), Array.Empty<Type>(), null)
		};
		array[3] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo4);
		JsonPropertyInfoValues<bool> propertyInfo5 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(AppAudio),
			Converter = null,
			Getter = (object obj) => ((AppAudio)obj).Muted,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Muted",
			JsonPropertyName = "muted",
			AttributeProviderFactory = () => typeof(AppAudio).GetProperty("Muted", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[4] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo5);
		JsonPropertyInfoValues<string> propertyInfo6 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(AppAudio),
			Converter = null,
			Getter = (object obj) => ((AppAudio)obj).OutputId,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "OutputId",
			JsonPropertyName = "output",
			AttributeProviderFactory = () => typeof(AppAudio).GetProperty("OutputId", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[5] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo6);
		JsonPropertyInfoValues<bool> propertyInfo7 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(AppAudio),
			Converter = null,
			Getter = (object obj) => ((AppAudio)obj).Active,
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
			AttributeProviderFactory = () => typeof(AppAudio).GetProperty("Active", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[6] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo7);
		return array;
	}

	private void AppAudioSerializeHandler(Utf8JsonWriter writer, AppAudio? value)
	{
		if ((object)value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		string key = value.Key;
		if (key != null)
		{
			writer.WriteString(PropName_key, key);
		}
		string name = value.Name;
		if (name != null)
		{
			writer.WriteString(PropName_name, name);
		}
		string iconPath = value.IconPath;
		if (iconPath != null)
		{
			writer.WriteString(PropName_icon, iconPath);
		}
		writer.WriteNumber(PropName_volume, value.Volume);
		writer.WriteBoolean(PropName_muted, value.Muted);
		string outputId = value.OutputId;
		if (outputId != null)
		{
			writer.WriteString(PropName_output, outputId);
		}
		writer.WriteBoolean(PropName_active, value.Active);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] AppAudioCtorParamInit()
	{
		return new JsonParameterInfoValues[7]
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
				Name = "Name",
				ParameterType = typeof(string),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "IconPath",
				ParameterType = typeof(string),
				Position = 2,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = true
			},
			new JsonParameterInfoValues
			{
				Name = "Volume",
				ParameterType = typeof(double),
				Position = 3,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "Muted",
				ParameterType = typeof(bool),
				Position = 4,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "OutputId",
				ParameterType = typeof(string),
				Position = 5,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = true
			},
			new JsonParameterInfoValues
			{
				Name = "Active",
				ParameterType = typeof(bool),
				Position = 6,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			}
		};
	}

	private JsonTypeInfo<MixerState> Create_MixerState(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<MixerState> jsonTypeInfo))
		{
			JsonObjectInfoValues<MixerState> objectInfo = new JsonObjectInfoValues<MixerState>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new MixerState((IReadOnlyList<OutputDevice>)args[0], (string)args[1], (double)args[2], (bool)args[3], (IReadOnlyList<AppAudio>)args[4], (bool)args[5], (double?)args[6]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => MixerStatePropInit(options),
				ConstructorParameterMetadataInitializer = MixerStateCtorParamInit,
				ConstructorAttributeProviderFactory = () => typeof(MixerState).GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[7]
				{
					typeof(IReadOnlyList<OutputDevice>),
					typeof(string),
					typeof(double),
					typeof(bool),
					typeof(IReadOnlyList<AppAudio>),
					typeof(bool),
					typeof(double?)
				}, null),
				SerializeHandler = MixerStateSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] MixerStatePropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[7];
		JsonPropertyInfoValues<IReadOnlyList<OutputDevice>> propertyInfo = new JsonPropertyInfoValues<IReadOnlyList<OutputDevice>>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MixerState),
			Converter = null,
			Getter = (object obj) => ((MixerState)obj).Outputs,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Outputs",
			JsonPropertyName = "outputs",
			AttributeProviderFactory = () => typeof(MixerState).GetProperty("Outputs", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(IReadOnlyList<OutputDevice>), Array.Empty<Type>(), null)
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		array[0].IsGetNullable = false;
		array[0].IsSetNullable = false;
		JsonPropertyInfoValues<string> propertyInfo2 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MixerState),
			Converter = null,
			Getter = (object obj) => ((MixerState)obj).DefaultId,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "DefaultId",
			JsonPropertyName = "default",
			AttributeProviderFactory = () => typeof(MixerState).GetProperty("DefaultId", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		JsonPropertyInfoValues<double> propertyInfo3 = new JsonPropertyInfoValues<double>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MixerState),
			Converter = null,
			Getter = (object obj) => ((MixerState)obj).Volume,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Volume",
			JsonPropertyName = "volume",
			AttributeProviderFactory = () => typeof(MixerState).GetProperty("Volume", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(double), Array.Empty<Type>(), null)
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		JsonPropertyInfoValues<bool> propertyInfo4 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MixerState),
			Converter = null,
			Getter = (object obj) => ((MixerState)obj).Muted,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Muted",
			JsonPropertyName = "muted",
			AttributeProviderFactory = () => typeof(MixerState).GetProperty("Muted", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[3] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo4);
		JsonPropertyInfoValues<IReadOnlyList<AppAudio>> propertyInfo5 = new JsonPropertyInfoValues<IReadOnlyList<AppAudio>>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MixerState),
			Converter = null,
			Getter = (object obj) => ((MixerState)obj).Apps,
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
			AttributeProviderFactory = () => typeof(MixerState).GetProperty("Apps", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(IReadOnlyList<AppAudio>), Array.Empty<Type>(), null)
		};
		array[4] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo5);
		array[4].IsGetNullable = false;
		array[4].IsSetNullable = false;
		JsonPropertyInfoValues<bool> propertyInfo6 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MixerState),
			Converter = null,
			Getter = (object obj) => ((MixerState)obj).PerAppOutput,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "PerAppOutput",
			JsonPropertyName = "perAppOutput",
			AttributeProviderFactory = () => typeof(MixerState).GetProperty("PerAppOutput", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[5] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo6);
		JsonPropertyInfoValues<double?> propertyInfo7 = new JsonPropertyInfoValues<double?>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MixerState),
			Converter = null,
			Getter = (object obj) => ((MixerState)obj).Brightness,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Brightness",
			JsonPropertyName = "brightness",
			AttributeProviderFactory = () => typeof(MixerState).GetProperty("Brightness", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(double?), Array.Empty<Type>(), null)
		};
		array[6] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo7);
		return array;
	}

	private void MixerStateSerializeHandler(Utf8JsonWriter writer, MixerState? value)
	{
		if ((object)value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		IReadOnlyList<OutputDevice> outputs = value.Outputs;
		if (outputs != null)
		{
			writer.WritePropertyName(PropName_outputs);
			IReadOnlyListOutputDeviceSerializeHandler(writer, outputs);
		}
		string defaultId = value.DefaultId;
		if (defaultId != null)
		{
			writer.WriteString(PropName_default, defaultId);
		}
		writer.WriteNumber(PropName_volume, value.Volume);
		writer.WriteBoolean(PropName_muted, value.Muted);
		IReadOnlyList<AppAudio> apps = value.Apps;
		if (apps != null)
		{
			writer.WritePropertyName(PropName_apps);
			IReadOnlyListAppAudioSerializeHandler(writer, apps);
		}
		writer.WriteBoolean(PropName_perAppOutput, value.PerAppOutput);
		double? brightness = value.Brightness;
		if (brightness.HasValue)
		{
			writer.WritePropertyName(PropName_brightness);
			JsonSerializer.Serialize(writer, brightness, NullableDouble);
		}
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] MixerStateCtorParamInit()
	{
		return new JsonParameterInfoValues[7]
		{
			new JsonParameterInfoValues
			{
				Name = "Outputs",
				ParameterType = typeof(IReadOnlyList<OutputDevice>),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "DefaultId",
				ParameterType = typeof(string),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = true
			},
			new JsonParameterInfoValues
			{
				Name = "Volume",
				ParameterType = typeof(double),
				Position = 2,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "Muted",
				ParameterType = typeof(bool),
				Position = 3,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "Apps",
				ParameterType = typeof(IReadOnlyList<AppAudio>),
				Position = 4,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "PerAppOutput",
				ParameterType = typeof(bool),
				Position = 5,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "Brightness",
				ParameterType = typeof(double?),
				Position = 6,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = true
			}
		};
	}

	private JsonTypeInfo<OutputDevice> Create_OutputDevice(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<OutputDevice> jsonTypeInfo))
		{
			JsonObjectInfoValues<OutputDevice> objectInfo = new JsonObjectInfoValues<OutputDevice>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new OutputDevice((string)args[0], (string)args[1], (OutputKind)args[2]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => OutputDevicePropInit(options),
				ConstructorParameterMetadataInitializer = OutputDeviceCtorParamInit,
				ConstructorAttributeProviderFactory = () => typeof(OutputDevice).GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[3]
				{
					typeof(string),
					typeof(string),
					typeof(OutputKind)
				}, null),
				SerializeHandler = OutputDeviceSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] OutputDevicePropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[3];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(OutputDevice),
			Converter = null,
			Getter = (object obj) => ((OutputDevice)obj).Id,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Id",
			JsonPropertyName = "id",
			AttributeProviderFactory = () => typeof(OutputDevice).GetProperty("Id", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		array[0].IsGetNullable = false;
		array[0].IsSetNullable = false;
		JsonPropertyInfoValues<string> propertyInfo2 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(OutputDevice),
			Converter = null,
			Getter = (object obj) => ((OutputDevice)obj).Name,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Name",
			JsonPropertyName = "name",
			AttributeProviderFactory = () => typeof(OutputDevice).GetProperty("Name", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		array[1].IsGetNullable = false;
		array[1].IsSetNullable = false;
		JsonPropertyInfoValues<OutputKind> propertyInfo3 = new JsonPropertyInfoValues<OutputKind>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(OutputDevice),
			Converter = null,
			Getter = (object obj) => ((OutputDevice)obj).Kind,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Kind",
			JsonPropertyName = "kind",
			AttributeProviderFactory = () => typeof(OutputDevice).GetProperty("Kind", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(OutputKind), Array.Empty<Type>(), null)
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		return array;
	}

	private void OutputDeviceSerializeHandler(Utf8JsonWriter writer, OutputDevice? value)
	{
		if ((object)value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		string id = value.Id;
		if (id != null)
		{
			writer.WriteString(PropName_id, id);
		}
		string name = value.Name;
		if (name != null)
		{
			writer.WriteString(PropName_name, name);
		}
		writer.WritePropertyName(PropName_kind);
		JsonSerializer.Serialize(writer, value.Kind, OutputKind);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] OutputDeviceCtorParamInit()
	{
		return new JsonParameterInfoValues[3]
		{
			new JsonParameterInfoValues
			{
				Name = "Id",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "Name",
				ParameterType = typeof(string),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "Kind",
				ParameterType = typeof(OutputKind),
				Position = 2,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			}
		};
	}

	private JsonTypeInfo<OutputKind> Create_OutputKind(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<OutputKind> jsonTypeInfo))
		{
			jsonTypeInfo = JsonMetadataServices.CreateValueInfo<OutputKind>(options, JsonMetadataServices.GetEnumConverter<OutputKind>(options));
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private JsonTypeInfo<DisplayInfo> Create_DisplayInfo(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<DisplayInfo> jsonTypeInfo))
		{
			JsonObjectInfoValues<DisplayInfo> objectInfo = new JsonObjectInfoValues<DisplayInfo>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new DisplayInfo((string)args[0], (string)args[1], (int)args[2], (int)args[3], (int)args[4], (int)args[5], (double)args[6], (bool)args[7], (bool)args[8], (string)args[9]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => DisplayInfoPropInit(options),
				ConstructorParameterMetadataInitializer = DisplayInfoCtorParamInit,
				ConstructorAttributeProviderFactory = () => typeof(DisplayInfo).GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[10]
				{
					typeof(string),
					typeof(string),
					typeof(int),
					typeof(int),
					typeof(int),
					typeof(int),
					typeof(double),
					typeof(bool),
					typeof(bool),
					typeof(string)
				}, null),
				SerializeHandler = DisplayInfoSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] DisplayInfoPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[10];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(DisplayInfo),
			Converter = null,
			Getter = (object obj) => ((DisplayInfo)obj).Id,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Id",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(DisplayInfo).GetProperty("Id", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		array[0].IsGetNullable = false;
		array[0].IsSetNullable = false;
		JsonPropertyInfoValues<string> propertyInfo2 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(DisplayInfo),
			Converter = null,
			Getter = (object obj) => ((DisplayInfo)obj).Name,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Name",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(DisplayInfo).GetProperty("Name", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		array[1].IsGetNullable = false;
		array[1].IsSetNullable = false;
		JsonPropertyInfoValues<int> propertyInfo3 = new JsonPropertyInfoValues<int>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(DisplayInfo),
			Converter = null,
			Getter = (object obj) => ((DisplayInfo)obj).Left,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Left",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(DisplayInfo).GetProperty("Left", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(int), Array.Empty<Type>(), null)
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		JsonPropertyInfoValues<int> propertyInfo4 = new JsonPropertyInfoValues<int>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(DisplayInfo),
			Converter = null,
			Getter = (object obj) => ((DisplayInfo)obj).Top,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Top",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(DisplayInfo).GetProperty("Top", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(int), Array.Empty<Type>(), null)
		};
		array[3] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo4);
		JsonPropertyInfoValues<int> propertyInfo5 = new JsonPropertyInfoValues<int>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(DisplayInfo),
			Converter = null,
			Getter = (object obj) => ((DisplayInfo)obj).Width,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Width",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(DisplayInfo).GetProperty("Width", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(int), Array.Empty<Type>(), null)
		};
		array[4] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo5);
		JsonPropertyInfoValues<int> propertyInfo6 = new JsonPropertyInfoValues<int>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(DisplayInfo),
			Converter = null,
			Getter = (object obj) => ((DisplayInfo)obj).Height,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Height",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(DisplayInfo).GetProperty("Height", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(int), Array.Empty<Type>(), null)
		};
		array[5] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo6);
		JsonPropertyInfoValues<double> propertyInfo7 = new JsonPropertyInfoValues<double>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(DisplayInfo),
			Converter = null,
			Getter = (object obj) => ((DisplayInfo)obj).Scale,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Scale",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(DisplayInfo).GetProperty("Scale", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(double), Array.Empty<Type>(), null)
		};
		array[6] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo7);
		JsonPropertyInfoValues<bool> propertyInfo8 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(DisplayInfo),
			Converter = null,
			Getter = (object obj) => ((DisplayInfo)obj).Main,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Main",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(DisplayInfo).GetProperty("Main", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[7] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo8);
		JsonPropertyInfoValues<bool> propertyInfo9 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(DisplayInfo),
			Converter = null,
			Getter = (object obj) => ((DisplayInfo)obj).BuiltIn,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "BuiltIn",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(DisplayInfo).GetProperty("BuiltIn", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[8] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo9);
		JsonPropertyInfoValues<string> propertyInfo10 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(DisplayInfo),
			Converter = null,
			Getter = (object obj) => ((DisplayInfo)obj).Key,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Key",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(DisplayInfo).GetProperty("Key", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[9] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo10);
		array[9].IsGetNullable = false;
		array[9].IsSetNullable = false;
		return array;
	}

	private void DisplayInfoSerializeHandler(Utf8JsonWriter writer, DisplayInfo? value)
	{
		if ((object)value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		string id = value.Id;
		if (id != null)
		{
			writer.WriteString(PropName_Id, id);
		}
		string name = value.Name;
		if (name != null)
		{
			writer.WriteString(PropName_Name, name);
		}
		writer.WriteNumber(PropName_Left, value.Left);
		writer.WriteNumber(PropName_Top, value.Top);
		writer.WriteNumber(PropName_Width, value.Width);
		writer.WriteNumber(PropName_Height, value.Height);
		writer.WriteNumber(PropName_Scale, value.Scale);
		writer.WriteBoolean(PropName_Main, value.Main);
		writer.WriteBoolean(PropName_BuiltIn, value.BuiltIn);
		string key = value.Key;
		if (key != null)
		{
			writer.WriteString(PropName_Key, key);
		}
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] DisplayInfoCtorParamInit()
	{
		return new JsonParameterInfoValues[10]
		{
			new JsonParameterInfoValues
			{
				Name = "Id",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "Name",
				ParameterType = typeof(string),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "Left",
				ParameterType = typeof(int),
				Position = 2,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "Top",
				ParameterType = typeof(int),
				Position = 3,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "Width",
				ParameterType = typeof(int),
				Position = 4,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "Height",
				ParameterType = typeof(int),
				Position = 5,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "Scale",
				ParameterType = typeof(double),
				Position = 6,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "Main",
				ParameterType = typeof(bool),
				Position = 7,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "BuiltIn",
				ParameterType = typeof(bool),
				Position = 8,
				HasDefaultValue = true,
				DefaultValue = false,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "Key",
				ParameterType = typeof(string),
				Position = 9,
				HasDefaultValue = true,
				DefaultValue = "",
				IsNullable = false
			}
		};
	}

	private JsonTypeInfo<LicenceState> Create_LicenceState(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<LicenceState> jsonTypeInfo))
		{
			JsonObjectInfoValues<LicenceState> objectInfo = new JsonObjectInfoValues<LicenceState>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new LicenceState((string)args[0], (int)args[1], (string)args[2], (string)args[3], (bool)args[4], (long?)args[5]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => LicenceStatePropInit(options),
				ConstructorParameterMetadataInitializer = LicenceStateCtorParamInit,
				ConstructorAttributeProviderFactory = () => typeof(LicenceState).GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[6]
				{
					typeof(string),
					typeof(int),
					typeof(string),
					typeof(string),
					typeof(bool),
					typeof(long?)
				}, null),
				SerializeHandler = LicenceStateSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] LicenceStatePropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[6];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(LicenceState),
			Converter = null,
			Getter = (object obj) => ((LicenceState)obj).Status,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Status",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(LicenceState).GetProperty("Status", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		array[0].IsGetNullable = false;
		array[0].IsSetNullable = false;
		JsonPropertyInfoValues<int> propertyInfo2 = new JsonPropertyInfoValues<int>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(LicenceState),
			Converter = null,
			Getter = (object obj) => ((LicenceState)obj).DaysLeft,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "DaysLeft",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(LicenceState).GetProperty("DaysLeft", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(int), Array.Empty<Type>(), null)
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		JsonPropertyInfoValues<string> propertyInfo3 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(LicenceState),
			Converter = null,
			Getter = (object obj) => ((LicenceState)obj).Code,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Code",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(LicenceState).GetProperty("Code", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		JsonPropertyInfoValues<string> propertyInfo4 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(LicenceState),
			Converter = null,
			Getter = (object obj) => ((LicenceState)obj).Problem,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Problem",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(LicenceState).GetProperty("Problem", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[3] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo4);
		JsonPropertyInfoValues<bool> propertyInfo5 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(LicenceState),
			Converter = null,
			Getter = (object obj) => ((LicenceState)obj).Working,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Working",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(LicenceState).GetProperty("Working", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[4] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo5);
		JsonPropertyInfoValues<long?> propertyInfo6 = new JsonPropertyInfoValues<long?>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(LicenceState),
			Converter = null,
			Getter = (object obj) => ((LicenceState)obj).TrialEndsMs,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "TrialEndsMs",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(LicenceState).GetProperty("TrialEndsMs", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(long?), Array.Empty<Type>(), null)
		};
		array[5] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo6);
		return array;
	}

	private void LicenceStateSerializeHandler(Utf8JsonWriter writer, LicenceState? value)
	{
		if ((object)value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		string status = value.Status;
		if (status != null)
		{
			writer.WriteString(PropName_Status, status);
		}
		writer.WriteNumber(PropName_DaysLeft, value.DaysLeft);
		string code = value.Code;
		if (code != null)
		{
			writer.WriteString(PropName_Code, code);
		}
		string problem = value.Problem;
		if (problem != null)
		{
			writer.WriteString(PropName_Problem, problem);
		}
		writer.WriteBoolean(PropName_Working, value.Working);
		long? trialEndsMs = value.TrialEndsMs;
		if (trialEndsMs.HasValue)
		{
			writer.WritePropertyName(PropName_TrialEndsMs);
			JsonSerializer.Serialize(writer, trialEndsMs, NullableInt64);
		}
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] LicenceStateCtorParamInit()
	{
		return new JsonParameterInfoValues[6]
		{
			new JsonParameterInfoValues
			{
				Name = "Status",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "DaysLeft",
				ParameterType = typeof(int),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "Code",
				ParameterType = typeof(string),
				Position = 2,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = true
			},
			new JsonParameterInfoValues
			{
				Name = "Problem",
				ParameterType = typeof(string),
				Position = 3,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = true
			},
			new JsonParameterInfoValues
			{
				Name = "Working",
				ParameterType = typeof(bool),
				Position = 4,
				HasDefaultValue = true,
				DefaultValue = false,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "TrialEndsMs",
				ParameterType = typeof(long?),
				Position = 5,
				HasDefaultValue = true,
				DefaultValue = null,
				IsNullable = true
			}
		};
	}

	private JsonTypeInfo<PreviewMessage> Create_PreviewMessage(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<PreviewMessage> jsonTypeInfo))
		{
			JsonObjectInfoValues<PreviewMessage> objectInfo = new JsonObjectInfoValues<PreviewMessage>
			{
				ObjectCreator = () => new PreviewMessage(),
				ObjectWithParameterizedConstructorCreator = null,
				PropertyMetadataInitializer = (JsonSerializerContext _) => PreviewMessagePropInit(options),
				ConstructorParameterMetadataInitializer = null,
				ConstructorAttributeProviderFactory = () => typeof(PreviewMessage).GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Array.Empty<Type>(), null),
				SerializeHandler = PreviewMessageSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] PreviewMessagePropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[7];
		JsonPropertyInfoValues<long> propertyInfo = new JsonPropertyInfoValues<long>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PreviewMessage),
			Converter = null,
			Getter = (object obj) => ((PreviewMessage)obj).Number,
			Setter = delegate(object obj, long value)
			{
				((PreviewMessage)obj).Number = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Number",
			JsonPropertyName = "number",
			AttributeProviderFactory = () => typeof(PreviewMessage).GetProperty("Number", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(long), Array.Empty<Type>(), null)
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<string> propertyInfo2 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PreviewMessage),
			Converter = null,
			Getter = (object obj) => ((PreviewMessage)obj).Kind,
			Setter = delegate(object obj, string? value)
			{
				((PreviewMessage)obj).Kind = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Kind",
			JsonPropertyName = "kind",
			AttributeProviderFactory = () => typeof(PreviewMessage).GetProperty("Kind", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		array[1].IsGetNullable = false;
		array[1].IsSetNullable = false;
		JsonPropertyInfoValues<string> propertyInfo3 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PreviewMessage),
			Converter = null,
			Getter = (object obj) => ((PreviewMessage)obj).Part,
			Setter = delegate(object obj, string? value)
			{
				((PreviewMessage)obj).Part = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Part",
			JsonPropertyName = "part",
			AttributeProviderFactory = () => typeof(PreviewMessage).GetProperty("Part", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		JsonPropertyInfoValues<int> propertyInfo4 = new JsonPropertyInfoValues<int>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PreviewMessage),
			Converter = null,
			Getter = (object obj) => ((PreviewMessage)obj).Width,
			Setter = delegate(object obj, int value)
			{
				((PreviewMessage)obj).Width = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Width",
			JsonPropertyName = "width",
			AttributeProviderFactory = () => typeof(PreviewMessage).GetProperty("Width", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(int), Array.Empty<Type>(), null)
		};
		array[3] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo4);
		JsonPropertyInfoValues<int> propertyInfo5 = new JsonPropertyInfoValues<int>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PreviewMessage),
			Converter = null,
			Getter = (object obj) => ((PreviewMessage)obj).Height,
			Setter = delegate(object obj, int value)
			{
				((PreviewMessage)obj).Height = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Height",
			JsonPropertyName = "height",
			AttributeProviderFactory = () => typeof(PreviewMessage).GetProperty("Height", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(int), Array.Empty<Type>(), null)
		};
		array[4] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo5);
		JsonPropertyInfoValues<string> propertyInfo6 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PreviewMessage),
			Converter = null,
			Getter = (object obj) => ((PreviewMessage)obj).Path,
			Setter = delegate(object obj, string? value)
			{
				((PreviewMessage)obj).Path = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Path",
			JsonPropertyName = "path",
			AttributeProviderFactory = () => typeof(PreviewMessage).GetProperty("Path", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[5] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo6);
		JsonPropertyInfoValues<string> propertyInfo7 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PreviewMessage),
			Converter = null,
			Getter = (object obj) => ((PreviewMessage)obj).Problem,
			Setter = delegate(object obj, string? value)
			{
				((PreviewMessage)obj).Problem = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Problem",
			JsonPropertyName = "problem",
			AttributeProviderFactory = () => typeof(PreviewMessage).GetProperty("Problem", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[6] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo7);
		return array;
	}

	private void PreviewMessageSerializeHandler(Utf8JsonWriter writer, PreviewMessage? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteNumber(PropName_number, value.Number);
		string kind = value.Kind;
		if (kind != null)
		{
			writer.WriteString(PropName_kind, kind);
		}
		string part = value.Part;
		if (part != null)
		{
			writer.WriteString(PropName_part, part);
		}
		writer.WriteNumber(PropName_width, value.Width);
		writer.WriteNumber(PropName_height, value.Height);
		string path = value.Path;
		if (path != null)
		{
			writer.WriteString(PropName_path, path);
		}
		string problem = value.Problem;
		if (problem != null)
		{
			writer.WriteString(PropName_problem, problem);
		}
		writer.WriteEndObject();
	}

	private JsonTypeInfo<TrackState> Create_TrackState(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<TrackState> jsonTypeInfo))
		{
			JsonObjectInfoValues<TrackState> objectInfo = new JsonObjectInfoValues<TrackState>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new TrackState((Track)args[0], (double)args[1], (long)args[2], (string)args[3]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => TrackStatePropInit(options),
				ConstructorParameterMetadataInitializer = TrackStateCtorParamInit,
				ConstructorAttributeProviderFactory = () => typeof(TrackState).GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[4]
				{
					typeof(Track),
					typeof(double),
					typeof(long),
					typeof(string)
				}, null),
				SerializeHandler = TrackStateSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] TrackStatePropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[4];
		JsonPropertyInfoValues<Track> propertyInfo = new JsonPropertyInfoValues<Track>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(TrackState),
			Converter = null,
			Getter = (object obj) => ((TrackState)obj).Track,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Track",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(TrackState).GetProperty("Track", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(Track), Array.Empty<Type>(), null)
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		array[0].IsGetNullable = false;
		array[0].IsSetNullable = false;
		JsonPropertyInfoValues<double> propertyInfo2 = new JsonPropertyInfoValues<double>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(TrackState),
			Converter = null,
			Getter = (object obj) => ((TrackState)obj).Position,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Position",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(TrackState).GetProperty("Position", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(double), Array.Empty<Type>(), null)
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		JsonPropertyInfoValues<long> propertyInfo3 = new JsonPropertyInfoValues<long>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(TrackState),
			Converter = null,
			Getter = (object obj) => ((TrackState)obj).AtUnixMs,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "AtUnixMs",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(TrackState).GetProperty("AtUnixMs", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(long), Array.Empty<Type>(), null)
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		JsonPropertyInfoValues<string> propertyInfo4 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(TrackState),
			Converter = null,
			Getter = (object obj) => ((TrackState)obj).ArtworkKey,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "ArtworkKey",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(TrackState).GetProperty("ArtworkKey", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[3] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo4);
		array[3].IsGetNullable = false;
		array[3].IsSetNullable = false;
		return array;
	}

	private void TrackStateSerializeHandler(Utf8JsonWriter writer, TrackState? value)
	{
		if ((object)value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		Track track = value.Track;
		if ((object)track != null)
		{
			writer.WritePropertyName(PropName_Track);
			TrackSerializeHandler(writer, track);
		}
		writer.WriteNumber(PropName_Position, value.Position);
		writer.WriteNumber(PropName_AtUnixMs, value.AtUnixMs);
		string artworkKey = value.ArtworkKey;
		if (artworkKey != null)
		{
			writer.WriteString(PropName_ArtworkKey, artworkKey);
		}
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] TrackStateCtorParamInit()
	{
		return new JsonParameterInfoValues[4]
		{
			new JsonParameterInfoValues
			{
				Name = "Track",
				ParameterType = typeof(Track),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "Position",
				ParameterType = typeof(double),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "AtUnixMs",
				ParameterType = typeof(long),
				Position = 2,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "ArtworkKey",
				ParameterType = typeof(string),
				Position = 3,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			}
		};
	}

	private JsonTypeInfo<UiMessage> Create_UiMessage(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<UiMessage> jsonTypeInfo))
		{
			JsonObjectInfoValues<UiMessage> objectInfo = new JsonObjectInfoValues<UiMessage>
			{
				ObjectCreator = () => new UiMessage(),
				ObjectWithParameterizedConstructorCreator = null,
				PropertyMetadataInitializer = (JsonSerializerContext _) => UiMessagePropInit(options),
				ConstructorParameterMetadataInitializer = null,
				ConstructorAttributeProviderFactory = () => typeof(UiMessage).GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Array.Empty<Type>(), null),
				SerializeHandler = UiMessageSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] UiMessagePropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[29];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(UiMessage),
			Converter = null,
			Getter = (object obj) => ((UiMessage)obj).Type,
			Setter = delegate(object obj, string? value)
			{
				((UiMessage)obj).Type = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Type",
			JsonPropertyName = "type",
			AttributeProviderFactory = () => typeof(UiMessage).GetProperty("Type", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		array[0].IsGetNullable = false;
		array[0].IsSetNullable = false;
		JsonPropertyInfoValues<string> propertyInfo2 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(UiMessage),
			Converter = null,
			Getter = (object obj) => ((UiMessage)obj).Name,
			Setter = delegate(object obj, string? value)
			{
				((UiMessage)obj).Name = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Name",
			JsonPropertyName = "name",
			AttributeProviderFactory = () => typeof(UiMessage).GetProperty("Name", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		JsonPropertyInfoValues<double?> propertyInfo3 = new JsonPropertyInfoValues<double?>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(UiMessage),
			Converter = null,
			Getter = (object obj) => ((UiMessage)obj).Arg,
			Setter = delegate(object obj, double? value)
			{
				((UiMessage)obj).Arg = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Arg",
			JsonPropertyName = "arg",
			AttributeProviderFactory = () => typeof(UiMessage).GetProperty("Arg", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(double?), Array.Empty<Type>(), null)
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		JsonPropertyInfoValues<string> propertyInfo4 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(UiMessage),
			Converter = null,
			Getter = (object obj) => ((UiMessage)obj).Text,
			Setter = delegate(object obj, string? value)
			{
				((UiMessage)obj).Text = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Text",
			JsonPropertyName = "text",
			AttributeProviderFactory = () => typeof(UiMessage).GetProperty("Text", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[3] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo4);
		JsonPropertyInfoValues<int[]> propertyInfo5 = new JsonPropertyInfoValues<int[]>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(UiMessage),
			Converter = null,
			Getter = (object obj) => ((UiMessage)obj).Anchor,
			Setter = delegate(object obj, int[]? value)
			{
				((UiMessage)obj).Anchor = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Anchor",
			JsonPropertyName = "anchor",
			AttributeProviderFactory = () => typeof(UiMessage).GetProperty("Anchor", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(int[]), Array.Empty<Type>(), null)
		};
		array[4] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo5);
		JsonPropertyInfoValues<MeloraSettings> propertyInfo6 = new JsonPropertyInfoValues<MeloraSettings>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(UiMessage),
			Converter = null,
			Getter = (object obj) => ((UiMessage)obj).Settings,
			Setter = delegate(object obj, MeloraSettings? value)
			{
				((UiMessage)obj).Settings = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Settings",
			JsonPropertyName = "settings",
			AttributeProviderFactory = () => typeof(UiMessage).GetProperty("Settings", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(MeloraSettings), Array.Empty<Type>(), null)
		};
		array[5] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo6);
		JsonPropertyInfoValues<TrackState> propertyInfo7 = new JsonPropertyInfoValues<TrackState>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(UiMessage),
			Converter = null,
			Getter = (object obj) => ((UiMessage)obj).Track,
			Setter = delegate(object obj, TrackState? value)
			{
				((UiMessage)obj).Track = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Track",
			JsonPropertyName = "track",
			AttributeProviderFactory = () => typeof(UiMessage).GetProperty("Track", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(TrackState), Array.Empty<Type>(), null)
		};
		array[6] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo7);
		JsonPropertyInfoValues<bool?> propertyInfo8 = new JsonPropertyInfoValues<bool?>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(UiMessage),
			Converter = null,
			Getter = (object obj) => ((UiMessage)obj).IslandMusic,
			Setter = delegate(object obj, bool? value)
			{
				((UiMessage)obj).IslandMusic = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "IslandMusic",
			JsonPropertyName = "islandMusic",
			AttributeProviderFactory = () => typeof(UiMessage).GetProperty("IslandMusic", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool?), Array.Empty<Type>(), null)
		};
		array[7] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo8);
		JsonPropertyInfoValues<byte[]> propertyInfo9 = new JsonPropertyInfoValues<byte[]>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(UiMessage),
			Converter = null,
			Getter = (object obj) => ((UiMessage)obj).Artwork,
			Setter = delegate(object obj, byte[]? value)
			{
				((UiMessage)obj).Artwork = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Artwork",
			JsonPropertyName = "artwork",
			AttributeProviderFactory = () => typeof(UiMessage).GetProperty("Artwork", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(byte[]), Array.Empty<Type>(), null)
		};
		array[8] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo9);
		JsonPropertyInfoValues<uint?> propertyInfo10 = new JsonPropertyInfoValues<uint?>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(UiMessage),
			Converter = null,
			Getter = (object obj) => ((UiMessage)obj).Tint,
			Setter = delegate(object obj, uint? value)
			{
				((UiMessage)obj).Tint = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Tint",
			JsonPropertyName = "tint",
			AttributeProviderFactory = () => typeof(UiMessage).GetProperty("Tint", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(uint?), Array.Empty<Type>(), null)
		};
		array[9] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo10);
		JsonPropertyInfoValues<UpdateState> propertyInfo11 = new JsonPropertyInfoValues<UpdateState>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(UiMessage),
			Converter = null,
			Getter = (object obj) => ((UiMessage)obj).Update,
			Setter = delegate(object obj, UpdateState? value)
			{
				((UiMessage)obj).Update = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Update",
			JsonPropertyName = "update",
			AttributeProviderFactory = () => typeof(UiMessage).GetProperty("Update", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(UpdateState), Array.Empty<Type>(), null)
		};
		array[10] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo11);
		JsonPropertyInfoValues<LicenceState> propertyInfo12 = new JsonPropertyInfoValues<LicenceState>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(UiMessage),
			Converter = null,
			Getter = (object obj) => ((UiMessage)obj).Licence,
			Setter = delegate(object obj, LicenceState? value)
			{
				((UiMessage)obj).Licence = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Licence",
			JsonPropertyName = "licence",
			AttributeProviderFactory = () => typeof(UiMessage).GetProperty("Licence", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(LicenceState), Array.Empty<Type>(), null)
		};
		array[11] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo12);
		JsonPropertyInfoValues<long?> propertyInfo13 = new JsonPropertyInfoValues<long?>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(UiMessage),
			Converter = null,
			Getter = (object obj) => ((UiMessage)obj).Seq,
			Setter = delegate(object obj, long? value)
			{
				((UiMessage)obj).Seq = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Seq",
			JsonPropertyName = "seq",
			AttributeProviderFactory = () => typeof(UiMessage).GetProperty("Seq", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(long?), Array.Empty<Type>(), null)
		};
		array[12] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo13);
		JsonPropertyInfoValues<MixerState> propertyInfo14 = new JsonPropertyInfoValues<MixerState>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(UiMessage),
			Converter = null,
			Getter = (object obj) => ((UiMessage)obj).Mixer,
			Setter = delegate(object obj, MixerState? value)
			{
				((UiMessage)obj).Mixer = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Mixer",
			JsonPropertyName = "mixer",
			AttributeProviderFactory = () => typeof(UiMessage).GetProperty("Mixer", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(MixerState), Array.Empty<Type>(), null)
		};
		array[13] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo14);
		JsonPropertyInfoValues<Dictionary<string, double>> propertyInfo15 = new JsonPropertyInfoValues<Dictionary<string, double>>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(UiMessage),
			Converter = null,
			Getter = (object obj) => ((UiMessage)obj).Peaks,
			Setter = delegate(object obj, Dictionary<string, double>? value)
			{
				((UiMessage)obj).Peaks = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Peaks",
			JsonPropertyName = "peaks",
			AttributeProviderFactory = () => typeof(UiMessage).GetProperty("Peaks", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(Dictionary<string, double>), Array.Empty<Type>(), null)
		};
		array[14] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo15);
		JsonPropertyInfoValues<string> propertyInfo16 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(UiMessage),
			Converter = null,
			Getter = (object obj) => ((UiMessage)obj).Target,
			Setter = delegate(object obj, string? value)
			{
				((UiMessage)obj).Target = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Target",
			JsonPropertyName = "target",
			AttributeProviderFactory = () => typeof(UiMessage).GetProperty("Target", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[15] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo16);
		JsonPropertyInfoValues<bool?> propertyInfo17 = new JsonPropertyInfoValues<bool?>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(UiMessage),
			Converter = null,
			Getter = (object obj) => ((UiMessage)obj).Login,
			Setter = delegate(object obj, bool? value)
			{
				((UiMessage)obj).Login = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Login",
			JsonPropertyName = "login",
			AttributeProviderFactory = () => typeof(UiMessage).GetProperty("Login", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool?), Array.Empty<Type>(), null)
		};
		array[16] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo17);
		JsonPropertyInfoValues<bool?> propertyInfo18 = new JsonPropertyInfoValues<bool?>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(UiMessage),
			Converter = null,
			Getter = (object obj) => ((UiMessage)obj).GlowDeaf,
			Setter = delegate(object obj, bool? value)
			{
				((UiMessage)obj).GlowDeaf = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "GlowDeaf",
			JsonPropertyName = "glowDeaf",
			AttributeProviderFactory = () => typeof(UiMessage).GetProperty("GlowDeaf", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool?), Array.Empty<Type>(), null)
		};
		array[17] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo18);
		JsonPropertyInfoValues<string[]> propertyInfo19 = new JsonPropertyInfoValues<string[]>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(UiMessage),
			Converter = null,
			Getter = (object obj) => ((UiMessage)obj).HotkeysTaken,
			Setter = delegate(object obj, string[]? value)
			{
				((UiMessage)obj).HotkeysTaken = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "HotkeysTaken",
			JsonPropertyName = "hotkeysTaken",
			AttributeProviderFactory = () => typeof(UiMessage).GetProperty("HotkeysTaken", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string[]), Array.Empty<Type>(), null)
		};
		array[18] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo19);
		JsonPropertyInfoValues<Dictionary<string, string>> propertyInfo20 = new JsonPropertyInfoValues<Dictionary<string, string>>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(UiMessage),
			Converter = null,
			Getter = (object obj) => ((UiMessage)obj).HotkeysTyping,
			Setter = delegate(object obj, Dictionary<string, string>? value)
			{
				((UiMessage)obj).HotkeysTyping = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "HotkeysTyping",
			JsonPropertyName = "hotkeysTyping",
			AttributeProviderFactory = () => typeof(UiMessage).GetProperty("HotkeysTyping", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(Dictionary<string, string>), Array.Empty<Type>(), null)
		};
		array[19] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo20);
		JsonPropertyInfoValues<string> propertyInfo21 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(UiMessage),
			Converter = null,
			Getter = (object obj) => ((UiMessage)obj).Weather,
			Setter = delegate(object obj, string? value)
			{
				((UiMessage)obj).Weather = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Weather",
			JsonPropertyName = "weather",
			AttributeProviderFactory = () => typeof(UiMessage).GetProperty("Weather", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[20] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo21);
		JsonPropertyInfoValues<List<DisplayInfo>> propertyInfo22 = new JsonPropertyInfoValues<List<DisplayInfo>>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(UiMessage),
			Converter = null,
			Getter = (object obj) => ((UiMessage)obj).Displays,
			Setter = delegate(object obj, List<DisplayInfo>? value)
			{
				((UiMessage)obj).Displays = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Displays",
			JsonPropertyName = "displays",
			AttributeProviderFactory = () => typeof(UiMessage).GetProperty("Displays", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(List<DisplayInfo>), Array.Empty<Type>(), null)
		};
		array[21] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo22);
		JsonPropertyInfoValues<string> propertyInfo23 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(UiMessage),
			Converter = null,
			Getter = (object obj) => ((UiMessage)obj).ScreenSaverBlocked,
			Setter = delegate(object obj, string? value)
			{
				((UiMessage)obj).ScreenSaverBlocked = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "ScreenSaverBlocked",
			JsonPropertyName = "screenSaverBlocked",
			AttributeProviderFactory = () => typeof(UiMessage).GetProperty("ScreenSaverBlocked", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[22] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo23);
		JsonPropertyInfoValues<string> propertyInfo24 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(UiMessage),
			Converter = null,
			Getter = (object obj) => ((UiMessage)obj).LiveTrouble,
			Setter = delegate(object obj, string? value)
			{
				((UiMessage)obj).LiveTrouble = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "LiveTrouble",
			JsonPropertyName = "liveTrouble",
			AttributeProviderFactory = () => typeof(UiMessage).GetProperty("LiveTrouble", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[23] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo24);
		JsonPropertyInfoValues<long?> propertyInfo25 = new JsonPropertyInfoValues<long?>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(UiMessage),
			Converter = null,
			Getter = (object obj) => ((UiMessage)obj).Wallpaper,
			Setter = delegate(object obj, long? value)
			{
				((UiMessage)obj).Wallpaper = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Wallpaper",
			JsonPropertyName = "wallpaper",
			AttributeProviderFactory = () => typeof(UiMessage).GetProperty("Wallpaper", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(long?), Array.Empty<Type>(), null)
		};
		array[24] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo25);
		JsonPropertyInfoValues<OwnWallpaperSet> propertyInfo26 = new JsonPropertyInfoValues<OwnWallpaperSet>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(UiMessage),
			Converter = null,
			Getter = (object obj) => ((UiMessage)obj).WallpaperSet,
			Setter = delegate(object obj, OwnWallpaperSet? value)
			{
				((UiMessage)obj).WallpaperSet = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "WallpaperSet",
			JsonPropertyName = "wallpaperSet",
			AttributeProviderFactory = () => typeof(UiMessage).GetProperty("WallpaperSet", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(OwnWallpaperSet), Array.Empty<Type>(), null)
		};
		array[25] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo26);
		JsonPropertyInfoValues<string> propertyInfo27 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(UiMessage),
			Converter = null,
			Getter = (object obj) => ((UiMessage)obj).WallpaperTarget,
			Setter = delegate(object obj, string? value)
			{
				((UiMessage)obj).WallpaperTarget = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "WallpaperTarget",
			JsonPropertyName = "wallpaperTarget",
			AttributeProviderFactory = () => typeof(UiMessage).GetProperty("WallpaperTarget", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[26] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo27);
		JsonPropertyInfoValues<double?> propertyInfo28 = new JsonPropertyInfoValues<double?>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(UiMessage),
			Converter = null,
			Getter = (object obj) => ((UiMessage)obj).Ms,
			Setter = delegate(object obj, double? value)
			{
				((UiMessage)obj).Ms = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Ms",
			JsonPropertyName = "ms",
			AttributeProviderFactory = () => typeof(UiMessage).GetProperty("Ms", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(double?), Array.Empty<Type>(), null)
		};
		array[27] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo28);
		JsonPropertyInfoValues<PreviewMessage> propertyInfo29 = new JsonPropertyInfoValues<PreviewMessage>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(UiMessage),
			Converter = null,
			Getter = (object obj) => ((UiMessage)obj).Preview,
			Setter = delegate(object obj, PreviewMessage? value)
			{
				((UiMessage)obj).Preview = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Preview",
			JsonPropertyName = "preview",
			AttributeProviderFactory = () => typeof(UiMessage).GetProperty("Preview", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(PreviewMessage), Array.Empty<Type>(), null)
		};
		array[28] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo29);
		return array;
	}

	private void UiMessageSerializeHandler(Utf8JsonWriter writer, UiMessage? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		string type = value.Type;
		if (type != null)
		{
			writer.WriteString(PropName_type, type);
		}
		string name = value.Name;
		if (name != null)
		{
			writer.WriteString(PropName_name, name);
		}
		double? arg = value.Arg;
		if (arg.HasValue)
		{
			writer.WritePropertyName(PropName_arg);
			JsonSerializer.Serialize(writer, arg, NullableDouble);
		}
		string text = value.Text;
		if (text != null)
		{
			writer.WriteString(PropName_text, text);
		}
		int[] anchor = value.Anchor;
		if (anchor != null)
		{
			writer.WritePropertyName(PropName_anchor);
			Int32ArraySerializeHandler(writer, anchor);
		}
		MeloraSettings settings = value.Settings;
		if (settings != null)
		{
			writer.WritePropertyName(PropName_settings);
			JsonSerializer.Serialize(writer, settings, MeloraSettings);
		}
		TrackState track = value.Track;
		if ((object)track != null)
		{
			writer.WritePropertyName(PropName_track);
			TrackStateSerializeHandler(writer, track);
		}
		bool? islandMusic = value.IslandMusic;
		if (islandMusic.HasValue)
		{
			writer.WritePropertyName(PropName_islandMusic);
			JsonSerializer.Serialize(writer, islandMusic, NullableBoolean);
		}
		byte[] artwork = value.Artwork;
		if (artwork != null)
		{
			writer.WriteBase64String(PropName_artwork, artwork);
		}
		uint? tint = value.Tint;
		if (tint.HasValue)
		{
			writer.WritePropertyName(PropName_tint);
			JsonSerializer.Serialize(writer, tint, NullableUInt32);
		}
		UpdateState update = value.Update;
		if ((object)update != null)
		{
			writer.WritePropertyName(PropName_update);
			UpdateStateSerializeHandler(writer, update);
		}
		LicenceState licence = value.Licence;
		if ((object)licence != null)
		{
			writer.WritePropertyName(PropName_licence);
			LicenceStateSerializeHandler(writer, licence);
		}
		long? seq = value.Seq;
		if (seq.HasValue)
		{
			writer.WritePropertyName(PropName_seq);
			JsonSerializer.Serialize(writer, seq, NullableInt64);
		}
		MixerState mixer = value.Mixer;
		if ((object)mixer != null)
		{
			writer.WritePropertyName(PropName_mixer);
			MixerStateSerializeHandler(writer, mixer);
		}
		Dictionary<string, double> peaks = value.Peaks;
		if (peaks != null)
		{
			writer.WritePropertyName(PropName_peaks);
			DictionaryStringDoubleSerializeHandler(writer, peaks);
		}
		string target = value.Target;
		if (target != null)
		{
			writer.WriteString(PropName_target, target);
		}
		bool? login = value.Login;
		if (login.HasValue)
		{
			writer.WritePropertyName(PropName_login);
			JsonSerializer.Serialize(writer, login, NullableBoolean);
		}
		bool? glowDeaf = value.GlowDeaf;
		if (glowDeaf.HasValue)
		{
			writer.WritePropertyName(PropName_glowDeaf);
			JsonSerializer.Serialize(writer, glowDeaf, NullableBoolean);
		}
		string[] hotkeysTaken = value.HotkeysTaken;
		if (hotkeysTaken != null)
		{
			writer.WritePropertyName(PropName_hotkeysTaken);
			StringArraySerializeHandler(writer, hotkeysTaken);
		}
		Dictionary<string, string> hotkeysTyping = value.HotkeysTyping;
		if (hotkeysTyping != null)
		{
			writer.WritePropertyName(PropName_hotkeysTyping);
			DictionaryStringStringSerializeHandler(writer, hotkeysTyping);
		}
		string weather = value.Weather;
		if (weather != null)
		{
			writer.WriteString(PropName_weather, weather);
		}
		List<DisplayInfo> displays = value.Displays;
		if (displays != null)
		{
			writer.WritePropertyName(PropName_displays);
			ListDisplayInfoSerializeHandler(writer, displays);
		}
		string screenSaverBlocked = value.ScreenSaverBlocked;
		if (screenSaverBlocked != null)
		{
			writer.WriteString(PropName_screenSaverBlocked, screenSaverBlocked);
		}
		string liveTrouble = value.LiveTrouble;
		if (liveTrouble != null)
		{
			writer.WriteString(PropName_liveTrouble, liveTrouble);
		}
		long? wallpaper = value.Wallpaper;
		if (wallpaper.HasValue)
		{
			writer.WritePropertyName(PropName_wallpaper);
			JsonSerializer.Serialize(writer, wallpaper, NullableInt64);
		}
		OwnWallpaperSet wallpaperSet = value.WallpaperSet;
		if ((object)wallpaperSet != null)
		{
			writer.WritePropertyName(PropName_wallpaperSet);
			OwnWallpaperSetSerializeHandler(writer, wallpaperSet);
		}
		string wallpaperTarget = value.WallpaperTarget;
		if (wallpaperTarget != null)
		{
			writer.WriteString(PropName_wallpaperTarget, wallpaperTarget);
		}
		double? ms = value.Ms;
		if (ms.HasValue)
		{
			writer.WritePropertyName(PropName_ms);
			JsonSerializer.Serialize(writer, ms, NullableDouble);
		}
		PreviewMessage preview = value.Preview;
		if (preview != null)
		{
			writer.WritePropertyName(PropName_preview);
			PreviewMessageSerializeHandler(writer, preview);
		}
		writer.WriteEndObject();
	}

	private JsonTypeInfo<UpdateState> Create_UpdateState(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<UpdateState> jsonTypeInfo))
		{
			JsonObjectInfoValues<UpdateState> objectInfo = new JsonObjectInfoValues<UpdateState>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new UpdateState((string)args[0], (string)args[1], (MeloraRelease)args[2], (long)args[3], (long)args[4], (string)args[5], (long?)args[6], (bool)args[7]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => UpdateStatePropInit(options),
				ConstructorParameterMetadataInitializer = UpdateStateCtorParamInit,
				ConstructorAttributeProviderFactory = () => typeof(UpdateState).GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[8]
				{
					typeof(string),
					typeof(string),
					typeof(MeloraRelease),
					typeof(long),
					typeof(long),
					typeof(string),
					typeof(long?),
					typeof(bool)
				}, null),
				SerializeHandler = UpdateStateSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] UpdateStatePropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[8];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(UpdateState),
			Converter = null,
			Getter = (object obj) => ((UpdateState)obj).Phase,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Phase",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(UpdateState).GetProperty("Phase", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		array[0].IsGetNullable = false;
		array[0].IsSetNullable = false;
		JsonPropertyInfoValues<string> propertyInfo2 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(UpdateState),
			Converter = null,
			Getter = (object obj) => ((UpdateState)obj).Current,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Current",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(UpdateState).GetProperty("Current", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		array[1].IsGetNullable = false;
		array[1].IsSetNullable = false;
		JsonPropertyInfoValues<MeloraRelease> propertyInfo3 = new JsonPropertyInfoValues<MeloraRelease>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(UpdateState),
			Converter = null,
			Getter = (object obj) => ((UpdateState)obj).Release,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Release",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(UpdateState).GetProperty("Release", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(MeloraRelease), Array.Empty<Type>(), null)
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		JsonPropertyInfoValues<long> propertyInfo4 = new JsonPropertyInfoValues<long>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(UpdateState),
			Converter = null,
			Getter = (object obj) => ((UpdateState)obj).Received,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Received",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(UpdateState).GetProperty("Received", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(long), Array.Empty<Type>(), null)
		};
		array[3] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo4);
		JsonPropertyInfoValues<long> propertyInfo5 = new JsonPropertyInfoValues<long>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(UpdateState),
			Converter = null,
			Getter = (object obj) => ((UpdateState)obj).Total,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Total",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(UpdateState).GetProperty("Total", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(long), Array.Empty<Type>(), null)
		};
		array[4] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo5);
		JsonPropertyInfoValues<string> propertyInfo6 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(UpdateState),
			Converter = null,
			Getter = (object obj) => ((UpdateState)obj).Problem,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Problem",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(UpdateState).GetProperty("Problem", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[5] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo6);
		JsonPropertyInfoValues<long?> propertyInfo7 = new JsonPropertyInfoValues<long?>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(UpdateState),
			Converter = null,
			Getter = (object obj) => ((UpdateState)obj).LastCheckedMs,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "LastCheckedMs",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(UpdateState).GetProperty("LastCheckedMs", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(long?), Array.Empty<Type>(), null)
		};
		array[6] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo7);
		JsonPropertyInfoValues<bool> propertyInfo8 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(UpdateState),
			Converter = null,
			Getter = (object obj) => ((UpdateState)obj).AutoCheck,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "AutoCheck",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(UpdateState).GetProperty("AutoCheck", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[7] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo8);
		return array;
	}

	private void UpdateStateSerializeHandler(Utf8JsonWriter writer, UpdateState? value)
	{
		if ((object)value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		string phase = value.Phase;
		if (phase != null)
		{
			writer.WriteString(PropName_Phase, phase);
		}
		string current = value.Current;
		if (current != null)
		{
			writer.WriteString(PropName_Current, current);
		}
		MeloraRelease release = value.Release;
		if ((object)release != null)
		{
			writer.WritePropertyName(PropName_Release);
			MeloraReleaseSerializeHandler(writer, release);
		}
		writer.WriteNumber(PropName_Received, value.Received);
		writer.WriteNumber(PropName_Total, value.Total);
		string problem = value.Problem;
		if (problem != null)
		{
			writer.WriteString(PropName_Problem, problem);
		}
		long? lastCheckedMs = value.LastCheckedMs;
		if (lastCheckedMs.HasValue)
		{
			writer.WritePropertyName(PropName_LastCheckedMs);
			JsonSerializer.Serialize(writer, lastCheckedMs, NullableInt64);
		}
		writer.WriteBoolean(PropName_AutoCheck, value.AutoCheck);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] UpdateStateCtorParamInit()
	{
		return new JsonParameterInfoValues[8]
		{
			new JsonParameterInfoValues
			{
				Name = "Phase",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "Current",
				ParameterType = typeof(string),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "Release",
				ParameterType = typeof(MeloraRelease),
				Position = 2,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = true
			},
			new JsonParameterInfoValues
			{
				Name = "Received",
				ParameterType = typeof(long),
				Position = 3,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "Total",
				ParameterType = typeof(long),
				Position = 4,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "Problem",
				ParameterType = typeof(string),
				Position = 5,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = true
			},
			new JsonParameterInfoValues
			{
				Name = "LastCheckedMs",
				ParameterType = typeof(long?),
				Position = 6,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = true
			},
			new JsonParameterInfoValues
			{
				Name = "AutoCheck",
				ParameterType = typeof(bool),
				Position = 7,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			}
		};
	}

	private JsonTypeInfo<Track> Create_Track(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<Track> jsonTypeInfo))
		{
			JsonObjectInfoValues<Track> objectInfo = new JsonObjectInfoValues<Track>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new Track((string)args[0], (string)args[1], (string)args[2], (bool)args[3], (double)args[4], (double)args[5], (string)args[6], (string)args[7], (string)args[8], (bool)args[9], (string)args[10], (bool)args[11], (bool?)args[12], (bool)args[13]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => TrackPropInit(options),
				ConstructorParameterMetadataInitializer = TrackCtorParamInit,
				ConstructorAttributeProviderFactory = () => typeof(Track).GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[14]
				{
					typeof(string),
					typeof(string),
					typeof(string),
					typeof(bool),
					typeof(double),
					typeof(double),
					typeof(string),
					typeof(string),
					typeof(string),
					typeof(bool),
					typeof(string),
					typeof(bool),
					typeof(bool?),
					typeof(bool)
				}, null),
				SerializeHandler = TrackSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] TrackPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[14];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(Track),
			Converter = null,
			Getter = (object obj) => ((Track)obj).App,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "App",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(Track).GetProperty("App", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		array[0].IsGetNullable = false;
		array[0].IsSetNullable = false;
		JsonPropertyInfoValues<string> propertyInfo2 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(Track),
			Converter = null,
			Getter = (object obj) => ((Track)obj).Title,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Title",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(Track).GetProperty("Title", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		array[1].IsGetNullable = false;
		array[1].IsSetNullable = false;
		JsonPropertyInfoValues<string> propertyInfo3 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(Track),
			Converter = null,
			Getter = (object obj) => ((Track)obj).Artist,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Artist",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(Track).GetProperty("Artist", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		array[2].IsGetNullable = false;
		array[2].IsSetNullable = false;
		JsonPropertyInfoValues<bool> propertyInfo4 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(Track),
			Converter = null,
			Getter = (object obj) => ((Track)obj).Playing,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Playing",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(Track).GetProperty("Playing", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[3] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo4);
		JsonPropertyInfoValues<double> propertyInfo5 = new JsonPropertyInfoValues<double>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(Track),
			Converter = null,
			Getter = (object obj) => ((Track)obj).Position,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Position",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(Track).GetProperty("Position", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(double), Array.Empty<Type>(), null)
		};
		array[4] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo5);
		JsonPropertyInfoValues<double> propertyInfo6 = new JsonPropertyInfoValues<double>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(Track),
			Converter = null,
			Getter = (object obj) => ((Track)obj).Duration,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Duration",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(Track).GetProperty("Duration", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(double), Array.Empty<Type>(), null)
		};
		array[5] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo6);
		JsonPropertyInfoValues<string> propertyInfo7 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(Track),
			Converter = null,
			Getter = (object obj) => ((Track)obj).ArtworkKey,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "ArtworkKey",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(Track).GetProperty("ArtworkKey", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[6] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo7);
		array[6].IsGetNullable = false;
		array[6].IsSetNullable = false;
		JsonPropertyInfoValues<string> propertyInfo8 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(Track),
			Converter = null,
			Getter = (object obj) => ((Track)obj).Album,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Album",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(Track).GetProperty("Album", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[7] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo8);
		array[7].IsGetNullable = false;
		array[7].IsSetNullable = false;
		JsonPropertyInfoValues<string> propertyInfo9 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(Track),
			Converter = null,
			Getter = (object obj) => ((Track)obj).AlbumArtist,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "AlbumArtist",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(Track).GetProperty("AlbumArtist", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[8] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo9);
		array[8].IsGetNullable = false;
		array[8].IsSetNullable = false;
		JsonPropertyInfoValues<bool> propertyInfo10 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(Track),
			Converter = null,
			Getter = (object obj) => ((Track)obj).Video,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Video",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(Track).GetProperty("Video", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[9] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo10);
		JsonPropertyInfoValues<string> propertyInfo11 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(Track),
			Converter = null,
			Getter = (object obj) => ((Track)obj).Site,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Site",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(Track).GetProperty("Site", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[10] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo11);
		array[10].IsGetNullable = false;
		array[10].IsSetNullable = false;
		JsonPropertyInfoValues<bool> propertyInfo12 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(Track),
			Converter = null,
			Getter = (object obj) => ((Track)obj).Controls,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Controls",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(Track).GetProperty("Controls", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[11] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo12);
		JsonPropertyInfoValues<bool?> propertyInfo13 = new JsonPropertyInfoValues<bool?>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(Track),
			Converter = null,
			Getter = (object obj) => ((Track)obj).Shuffle,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Shuffle",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(Track).GetProperty("Shuffle", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool?), Array.Empty<Type>(), null)
		};
		array[12] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo13);
		JsonPropertyInfoValues<bool> propertyInfo14 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(Track),
			Converter = null,
			Getter = (object obj) => ((Track)obj).NotMusic,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "NotMusic",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(Track).GetProperty("NotMusic", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(bool), Array.Empty<Type>(), null)
		};
		array[13] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo14);
		return array;
	}

	private void TrackSerializeHandler(Utf8JsonWriter writer, Track? value)
	{
		if ((object)value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		string app = value.App;
		if (app != null)
		{
			writer.WriteString(PropName_App, app);
		}
		string title = value.Title;
		if (title != null)
		{
			writer.WriteString(PropName_Title, title);
		}
		string artist = value.Artist;
		if (artist != null)
		{
			writer.WriteString(PropName_Artist, artist);
		}
		writer.WriteBoolean(PropName_Playing, value.Playing);
		writer.WriteNumber(PropName_Position, value.Position);
		writer.WriteNumber(PropName_Duration, value.Duration);
		string artworkKey = value.ArtworkKey;
		if (artworkKey != null)
		{
			writer.WriteString(PropName_ArtworkKey, artworkKey);
		}
		string album = value.Album;
		if (album != null)
		{
			writer.WriteString(PropName_Album, album);
		}
		string albumArtist = value.AlbumArtist;
		if (albumArtist != null)
		{
			writer.WriteString(PropName_AlbumArtist, albumArtist);
		}
		writer.WriteBoolean(PropName_Video, value.Video);
		string site = value.Site;
		if (site != null)
		{
			writer.WriteString(PropName_Site, site);
		}
		writer.WriteBoolean(PropName_Controls, value.Controls);
		bool? shuffle = value.Shuffle;
		if (shuffle.HasValue)
		{
			writer.WritePropertyName(PropName_Shuffle);
			JsonSerializer.Serialize(writer, shuffle, NullableBoolean);
		}
		writer.WriteBoolean(PropName_NotMusic, value.NotMusic);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] TrackCtorParamInit()
	{
		return new JsonParameterInfoValues[14]
		{
			new JsonParameterInfoValues
			{
				Name = "App",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "Title",
				ParameterType = typeof(string),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "Artist",
				ParameterType = typeof(string),
				Position = 2,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "Playing",
				ParameterType = typeof(bool),
				Position = 3,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "Position",
				ParameterType = typeof(double),
				Position = 4,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "Duration",
				ParameterType = typeof(double),
				Position = 5,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "ArtworkKey",
				ParameterType = typeof(string),
				Position = 6,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "Album",
				ParameterType = typeof(string),
				Position = 7,
				HasDefaultValue = true,
				DefaultValue = "",
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "AlbumArtist",
				ParameterType = typeof(string),
				Position = 8,
				HasDefaultValue = true,
				DefaultValue = "",
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "Video",
				ParameterType = typeof(bool),
				Position = 9,
				HasDefaultValue = true,
				DefaultValue = false,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "Site",
				ParameterType = typeof(string),
				Position = 10,
				HasDefaultValue = true,
				DefaultValue = "",
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "Controls",
				ParameterType = typeof(bool),
				Position = 11,
				HasDefaultValue = true,
				DefaultValue = true,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "Shuffle",
				ParameterType = typeof(bool?),
				Position = 12,
				HasDefaultValue = true,
				DefaultValue = null,
				IsNullable = true
			},
			new JsonParameterInfoValues
			{
				Name = "NotMusic",
				ParameterType = typeof(bool),
				Position = 13,
				HasDefaultValue = true,
				DefaultValue = false,
				IsNullable = false
			}
		};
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
		string id = value.Id;
		if (id != null)
		{
			writer.WriteString(PropName_id, id);
		}
		string title = value.Title;
		if (title != null)
		{
			writer.WriteString(PropName_title, title);
		}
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
				PropertyMetadataInitializer = (JsonSerializerContext _) => MeloraSettingsPropInit(options),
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

	private static JsonPropertyInfo[] MeloraSettingsPropInit(JsonSerializerOptions options)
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
		JsonPropertyInfoValues<long?> propertyInfo117 = new JsonPropertyInfoValues<long?>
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
			AttributeProviderFactory = () => typeof(MeloraSettings).GetProperty("TrialNoticeDismissed", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(long?), Array.Empty<Type>(), null)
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
		string mode = value.Mode;
		if (mode != null)
		{
			writer.WriteString(PropName_mode, mode);
		}
		string color = value.Color;
		if (color != null)
		{
			writer.WriteString(PropName_color, color);
		}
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
		string mode = value.Mode;
		if (mode != null)
		{
			writer.WriteString(PropName_mode, mode);
		}
		string color = value.Color;
		if (color != null)
		{
			writer.WriteString(PropName_color, color);
		}
		writer.WriteBoolean(PropName_hideLine, value.HideLine);
		writer.WriteBoolean(PropName_allowWithMods, value.AllowWithMods);
		TaskbarLookSetting visibleWindow = value.VisibleWindow;
		if (visibleWindow != null)
		{
			writer.WritePropertyName(PropName_visibleWindow);
			TaskbarLookSettingSerializeHandler(writer, visibleWindow);
		}
		TaskbarLookSetting maximisedWindow = value.MaximisedWindow;
		if (maximisedWindow != null)
		{
			writer.WritePropertyName(PropName_maximisedWindow);
			TaskbarLookSettingSerializeHandler(writer, maximisedWindow);
		}
		TaskbarLookSetting start = value.Start;
		if (start != null)
		{
			writer.WritePropertyName(PropName_start);
			TaskbarLookSettingSerializeHandler(writer, start);
		}
		TaskbarLookSetting search = value.Search;
		if (search != null)
		{
			writer.WritePropertyName(PropName_search);
			TaskbarLookSettingSerializeHandler(writer, search);
		}
		TaskbarLookSetting taskView = value.TaskView;
		if (taskView != null)
		{
			writer.WritePropertyName(PropName_taskView);
			TaskbarLookSettingSerializeHandler(writer, taskView);
		}
		writer.WriteEndObject();
	}

	private JsonTypeInfo<MeloraRelease> Create_MeloraRelease(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<MeloraRelease> jsonTypeInfo))
		{
			JsonObjectInfoValues<MeloraRelease> objectInfo = new JsonObjectInfoValues<MeloraRelease>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new MeloraRelease
				{
					Version = (string)args[0],
					Build = (int)args[1],
					Date = (string)args[2],
					Url = (string)args[3],
					Size = (long?)args[4],
					Sha256 = (string)args[5],
					MinimumSystem = (string)args[6],
					Highlights = (List<MeloraRelease.Highlight>)args[7],
					Added = (List<string>)args[8],
					Fixed = (List<string>)args[9]
				},
				PropertyMetadataInitializer = (JsonSerializerContext _) => MeloraReleasePropInit(options),
				ConstructorParameterMetadataInitializer = MeloraReleaseCtorParamInit,
				ConstructorAttributeProviderFactory = () => typeof(MeloraRelease).GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Array.Empty<Type>(), null),
				SerializeHandler = MeloraReleaseSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] MeloraReleasePropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[11];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraRelease),
			Converter = null,
			Getter = (object obj) => ((MeloraRelease)obj).Version,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Version",
			JsonPropertyName = "version",
			AttributeProviderFactory = () => typeof(MeloraRelease).GetProperty("Version", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		array[0].IsGetNullable = false;
		array[0].IsSetNullable = false;
		JsonPropertyInfoValues<int> propertyInfo2 = new JsonPropertyInfoValues<int>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraRelease),
			Converter = null,
			Getter = (object obj) => ((MeloraRelease)obj).Build,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Build",
			JsonPropertyName = "build",
			AttributeProviderFactory = () => typeof(MeloraRelease).GetProperty("Build", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(int), Array.Empty<Type>(), null)
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		JsonPropertyInfoValues<string> propertyInfo3 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraRelease),
			Converter = null,
			Getter = (object obj) => ((MeloraRelease)obj).Date,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Date",
			JsonPropertyName = "date",
			AttributeProviderFactory = () => typeof(MeloraRelease).GetProperty("Date", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		JsonPropertyInfoValues<string> propertyInfo4 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraRelease),
			Converter = null,
			Getter = (object obj) => ((MeloraRelease)obj).Url,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Url",
			JsonPropertyName = "url",
			AttributeProviderFactory = () => typeof(MeloraRelease).GetProperty("Url", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[3] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo4);
		JsonPropertyInfoValues<long?> propertyInfo5 = new JsonPropertyInfoValues<long?>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraRelease),
			Converter = null,
			Getter = (object obj) => ((MeloraRelease)obj).Size,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Size",
			JsonPropertyName = "size",
			AttributeProviderFactory = () => typeof(MeloraRelease).GetProperty("Size", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(long?), Array.Empty<Type>(), null)
		};
		array[4] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo5);
		JsonPropertyInfoValues<string> propertyInfo6 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraRelease),
			Converter = null,
			Getter = (object obj) => ((MeloraRelease)obj).Sha256,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Sha256",
			JsonPropertyName = "sha256",
			AttributeProviderFactory = () => typeof(MeloraRelease).GetProperty("Sha256", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[5] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo6);
		JsonPropertyInfoValues<string> propertyInfo7 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraRelease),
			Converter = null,
			Getter = (object obj) => ((MeloraRelease)obj).MinimumSystem,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "MinimumSystem",
			JsonPropertyName = "minimumSystem",
			AttributeProviderFactory = () => typeof(MeloraRelease).GetProperty("MinimumSystem", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[6] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo7);
		JsonPropertyInfoValues<List<MeloraRelease.Highlight>> propertyInfo8 = new JsonPropertyInfoValues<List<MeloraRelease.Highlight>>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraRelease),
			Converter = null,
			Getter = (object obj) => ((MeloraRelease)obj).Highlights,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Highlights",
			JsonPropertyName = "highlights",
			AttributeProviderFactory = () => typeof(MeloraRelease).GetProperty("Highlights", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(List<MeloraRelease.Highlight>), Array.Empty<Type>(), null)
		};
		array[7] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo8);
		array[7].IsGetNullable = false;
		array[7].IsSetNullable = false;
		JsonPropertyInfoValues<List<string>> propertyInfo9 = new JsonPropertyInfoValues<List<string>>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraRelease),
			Converter = null,
			Getter = (object obj) => ((MeloraRelease)obj).Added,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Added",
			JsonPropertyName = "added",
			AttributeProviderFactory = () => typeof(MeloraRelease).GetProperty("Added", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(List<string>), Array.Empty<Type>(), null)
		};
		array[8] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo9);
		array[8].IsGetNullable = false;
		array[8].IsSetNullable = false;
		JsonPropertyInfoValues<List<string>> propertyInfo10 = new JsonPropertyInfoValues<List<string>>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraRelease),
			Converter = null,
			Getter = (object obj) => ((MeloraRelease)obj).Fixed,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Fixed",
			JsonPropertyName = "fixed",
			AttributeProviderFactory = () => typeof(MeloraRelease).GetProperty("Fixed", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(List<string>), Array.Empty<Type>(), null)
		};
		array[9] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo10);
		JsonPropertyInfoValues<object> propertyInfo11 = new JsonPropertyInfoValues<object>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraRelease),
			Converter = null,
			Getter = null,
			Setter = null,
			IgnoreCondition = JsonIgnoreCondition.Always,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Changes",
			JsonPropertyName = null,
			AttributeProviderFactory = () => (ICustomAttributeProvider)null
		};
		array[10] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo11);
		array[10].IsGetNullable = false;
		return array;
	}

	private void MeloraReleaseSerializeHandler(Utf8JsonWriter writer, MeloraRelease? value)
	{
		if ((object)value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		string version = value.Version;
		if (version != null)
		{
			writer.WriteString(PropName_version, version);
		}
		writer.WriteNumber(PropName_build, value.Build);
		string date = value.Date;
		if (date != null)
		{
			writer.WriteString(PropName_date, date);
		}
		string url = value.Url;
		if (url != null)
		{
			writer.WriteString(PropName_url, url);
		}
		long? size = value.Size;
		if (size.HasValue)
		{
			writer.WritePropertyName(PropName_size);
			JsonSerializer.Serialize(writer, size, NullableInt64);
		}
		string sha = value.Sha256;
		if (sha != null)
		{
			writer.WriteString(PropName_sha256, sha);
		}
		string minimumSystem = value.MinimumSystem;
		if (minimumSystem != null)
		{
			writer.WriteString(PropName_minimumSystem, minimumSystem);
		}
		List<MeloraRelease.Highlight> highlights = value.Highlights;
		if (highlights != null)
		{
			writer.WritePropertyName(PropName_highlights);
			ListHighlightSerializeHandler(writer, highlights);
		}
		List<string> added = value.Added;
		if (added != null)
		{
			writer.WritePropertyName(PropName_added);
			ListStringSerializeHandler(writer, added);
		}
		List<string> list = value.Fixed;
		if (list != null)
		{
			writer.WritePropertyName(PropName_fixed);
			ListStringSerializeHandler(writer, list);
		}
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] MeloraReleaseCtorParamInit()
	{
		return new JsonParameterInfoValues[10]
		{
			new JsonParameterInfoValues
			{
				Name = "Version",
				ParameterType = typeof(string),
				Position = 0,
				IsNullable = false,
				IsMemberInitializer = true
			},
			new JsonParameterInfoValues
			{
				Name = "Build",
				ParameterType = typeof(int),
				Position = 1,
				IsNullable = false,
				IsMemberInitializer = true
			},
			new JsonParameterInfoValues
			{
				Name = "Date",
				ParameterType = typeof(string),
				Position = 2,
				IsNullable = true,
				IsMemberInitializer = true
			},
			new JsonParameterInfoValues
			{
				Name = "Url",
				ParameterType = typeof(string),
				Position = 3,
				IsNullable = true,
				IsMemberInitializer = true
			},
			new JsonParameterInfoValues
			{
				Name = "Size",
				ParameterType = typeof(long?),
				Position = 4,
				IsNullable = true,
				IsMemberInitializer = true
			},
			new JsonParameterInfoValues
			{
				Name = "Sha256",
				ParameterType = typeof(string),
				Position = 5,
				IsNullable = true,
				IsMemberInitializer = true
			},
			new JsonParameterInfoValues
			{
				Name = "MinimumSystem",
				ParameterType = typeof(string),
				Position = 6,
				IsNullable = true,
				IsMemberInitializer = true
			},
			new JsonParameterInfoValues
			{
				Name = "Highlights",
				ParameterType = typeof(List<MeloraRelease.Highlight>),
				Position = 7,
				IsNullable = false,
				IsMemberInitializer = true
			},
			new JsonParameterInfoValues
			{
				Name = "Added",
				ParameterType = typeof(List<string>),
				Position = 8,
				IsNullable = false,
				IsMemberInitializer = true
			},
			new JsonParameterInfoValues
			{
				Name = "Fixed",
				ParameterType = typeof(List<string>),
				Position = 9,
				IsNullable = true,
				IsMemberInitializer = true
			}
		};
	}

	private JsonTypeInfo<MeloraRelease.Highlight> Create_Highlight(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<MeloraRelease.Highlight> jsonTypeInfo))
		{
			JsonObjectInfoValues<MeloraRelease.Highlight> objectInfo = new JsonObjectInfoValues<MeloraRelease.Highlight>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new MeloraRelease.Highlight((string)args[0], (string)args[1], (string)args[2]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => HighlightPropInit(options),
				ConstructorParameterMetadataInitializer = HighlightCtorParamInit,
				ConstructorAttributeProviderFactory = () => typeof(MeloraRelease.Highlight).GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[3]
				{
					typeof(string),
					typeof(string),
					typeof(string)
				}, null),
				SerializeHandler = HighlightSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] HighlightPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[3];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraRelease.Highlight),
			Converter = null,
			Getter = (object obj) => ((MeloraRelease.Highlight)obj).Symbol,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Symbol",
			JsonPropertyName = "symbol",
			AttributeProviderFactory = () => typeof(MeloraRelease.Highlight).GetProperty("Symbol", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		array[0].IsGetNullable = false;
		array[0].IsSetNullable = false;
		JsonPropertyInfoValues<string> propertyInfo2 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraRelease.Highlight),
			Converter = null,
			Getter = (object obj) => ((MeloraRelease.Highlight)obj).Title,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Title",
			JsonPropertyName = "title",
			AttributeProviderFactory = () => typeof(MeloraRelease.Highlight).GetProperty("Title", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		array[1].IsGetNullable = false;
		array[1].IsSetNullable = false;
		JsonPropertyInfoValues<string> propertyInfo3 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(MeloraRelease.Highlight),
			Converter = null,
			Getter = (object obj) => ((MeloraRelease.Highlight)obj).Text,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Text",
			JsonPropertyName = "text",
			AttributeProviderFactory = () => typeof(MeloraRelease.Highlight).GetProperty("Text", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		array[2].IsGetNullable = false;
		array[2].IsSetNullable = false;
		return array;
	}

	private void HighlightSerializeHandler(Utf8JsonWriter writer, MeloraRelease.Highlight? value)
	{
		if ((object)value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		string symbol = value.Symbol;
		if (symbol != null)
		{
			writer.WriteString(PropName_symbol, symbol);
		}
		string title = value.Title;
		if (title != null)
		{
			writer.WriteString(PropName_title, title);
		}
		string text = value.Text;
		if (text != null)
		{
			writer.WriteString(PropName_text, text);
		}
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] HighlightCtorParamInit()
	{
		return new JsonParameterInfoValues[3]
		{
			new JsonParameterInfoValues
			{
				Name = "Symbol",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "Title",
				ParameterType = typeof(string),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "Text",
				ParameterType = typeof(string),
				Position = 2,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			}
		};
	}

	private JsonTypeInfo<OwnWallpaperSet> Create_OwnWallpaperSet(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<OwnWallpaperSet> jsonTypeInfo))
		{
			JsonObjectInfoValues<OwnWallpaperSet> objectInfo = new JsonObjectInfoValues<OwnWallpaperSet>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new OwnWallpaperSet((string)args[0], (string)args[1], (string[])args[2], (long)args[3]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => OwnWallpaperSetPropInit(options),
				ConstructorParameterMetadataInitializer = OwnWallpaperSetCtorParamInit,
				ConstructorAttributeProviderFactory = () => typeof(OwnWallpaperSet).GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[4]
				{
					typeof(string),
					typeof(string),
					typeof(string[]),
					typeof(long)
				}, null),
				SerializeHandler = OwnWallpaperSetSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] OwnWallpaperSetPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[4];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(OwnWallpaperSet),
			Converter = null,
			Getter = (object obj) => ((OwnWallpaperSet)obj).Path,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Path",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(OwnWallpaperSet).GetProperty("Path", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		array[0].IsGetNullable = false;
		array[0].IsSetNullable = false;
		JsonPropertyInfoValues<string> propertyInfo2 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(OwnWallpaperSet),
			Converter = null,
			Getter = (object obj) => ((OwnWallpaperSet)obj).Monitor,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Monitor",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(OwnWallpaperSet).GetProperty("Monitor", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		JsonPropertyInfoValues<string[]> propertyInfo3 = new JsonPropertyInfoValues<string[]>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(OwnWallpaperSet),
			Converter = null,
			Getter = (object obj) => ((OwnWallpaperSet)obj).Before,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Before",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(OwnWallpaperSet).GetProperty("Before", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string[]), Array.Empty<Type>(), null)
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		array[2].IsGetNullable = false;
		array[2].IsSetNullable = false;
		JsonPropertyInfoValues<long> propertyInfo4 = new JsonPropertyInfoValues<long>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(OwnWallpaperSet),
			Converter = null,
			Getter = (object obj) => ((OwnWallpaperSet)obj).AtMs,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "AtMs",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(OwnWallpaperSet).GetProperty("AtMs", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(long), Array.Empty<Type>(), null)
		};
		array[3] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo4);
		return array;
	}

	private void OwnWallpaperSetSerializeHandler(Utf8JsonWriter writer, OwnWallpaperSet? value)
	{
		if ((object)value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		string path = value.Path;
		if (path != null)
		{
			writer.WriteString(PropName_Path, path);
		}
		string monitor = value.Monitor;
		if (monitor != null)
		{
			writer.WriteString(PropName_Monitor, monitor);
		}
		string[] before = value.Before;
		if (before != null)
		{
			writer.WritePropertyName(PropName_Before);
			StringArraySerializeHandler(writer, before);
		}
		writer.WriteNumber(PropName_AtMs, value.AtMs);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] OwnWallpaperSetCtorParamInit()
	{
		return new JsonParameterInfoValues[4]
		{
			new JsonParameterInfoValues
			{
				Name = "Path",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "Monitor",
				ParameterType = typeof(string),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = true
			},
			new JsonParameterInfoValues
			{
				Name = "Before",
				ParameterType = typeof(string[]),
				Position = 2,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			},
			new JsonParameterInfoValues
			{
				Name = "AtMs",
				ParameterType = typeof(long),
				Position = 3,
				HasDefaultValue = false,
				DefaultValue = null,
				IsNullable = false
			}
		};
	}

	private JsonTypeInfo<Dictionary<string, double>> Create_DictionaryStringDouble(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<Dictionary<string, double>> jsonTypeInfo))
		{
			JsonCollectionInfoValues<Dictionary<string, double>> collectionInfo = new JsonCollectionInfoValues<Dictionary<string, double>>
			{
				ObjectCreator = () => new Dictionary<string, double>(),
				SerializeHandler = DictionaryStringDoubleSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateDictionaryInfo<Dictionary<string, double>, string, double>(options, collectionInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private void DictionaryStringDoubleSerializeHandler(Utf8JsonWriter writer, Dictionary<string, double>? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		foreach (KeyValuePair<string, double> item in value)
		{
			writer.WriteNumber(item.Key, item.Value);
		}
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

	private JsonTypeInfo<Dictionary<string, string>> Create_DictionaryStringString(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<Dictionary<string, string>> jsonTypeInfo))
		{
			JsonCollectionInfoValues<Dictionary<string, string>> collectionInfo = new JsonCollectionInfoValues<Dictionary<string, string>>
			{
				ObjectCreator = () => new Dictionary<string, string>(),
				SerializeHandler = DictionaryStringStringSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateDictionaryInfo<Dictionary<string, string>, string, string>(options, collectionInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private void DictionaryStringStringSerializeHandler(Utf8JsonWriter writer, Dictionary<string, string>? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		foreach (KeyValuePair<string, string> item in value)
		{
			writer.WriteString(item.Key, item.Value);
		}
		writer.WriteEndObject();
	}

	private JsonTypeInfo<IReadOnlyList<AppAudio>> Create_IReadOnlyListAppAudio(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<IReadOnlyList<AppAudio>> jsonTypeInfo))
		{
			JsonCollectionInfoValues<IReadOnlyList<AppAudio>> collectionInfo = new JsonCollectionInfoValues<IReadOnlyList<AppAudio>>
			{
				ObjectCreator = null,
				SerializeHandler = IReadOnlyListAppAudioSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateIEnumerableInfo<IReadOnlyList<AppAudio>, AppAudio>(options, collectionInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private void IReadOnlyListAppAudioSerializeHandler(Utf8JsonWriter writer, IReadOnlyList<AppAudio>? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartArray();
		foreach (AppAudio item in value)
		{
			AppAudioSerializeHandler(writer, item);
		}
		writer.WriteEndArray();
	}

	private JsonTypeInfo<IReadOnlyList<OutputDevice>> Create_IReadOnlyListOutputDevice(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<IReadOnlyList<OutputDevice>> jsonTypeInfo))
		{
			JsonCollectionInfoValues<IReadOnlyList<OutputDevice>> collectionInfo = new JsonCollectionInfoValues<IReadOnlyList<OutputDevice>>
			{
				ObjectCreator = null,
				SerializeHandler = IReadOnlyListOutputDeviceSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateIEnumerableInfo<IReadOnlyList<OutputDevice>, OutputDevice>(options, collectionInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private void IReadOnlyListOutputDeviceSerializeHandler(Utf8JsonWriter writer, IReadOnlyList<OutputDevice>? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartArray();
		foreach (OutputDevice item in value)
		{
			OutputDeviceSerializeHandler(writer, item);
		}
		writer.WriteEndArray();
	}

	private JsonTypeInfo<List<DisplayInfo>> Create_ListDisplayInfo(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<List<DisplayInfo>> jsonTypeInfo))
		{
			JsonCollectionInfoValues<List<DisplayInfo>> collectionInfo = new JsonCollectionInfoValues<List<DisplayInfo>>
			{
				ObjectCreator = () => new List<DisplayInfo>(),
				SerializeHandler = ListDisplayInfoSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateListInfo<List<DisplayInfo>, DisplayInfo>(options, collectionInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private void ListDisplayInfoSerializeHandler(Utf8JsonWriter writer, List<DisplayInfo>? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartArray();
		for (int i = 0; i < value.Count; i++)
		{
			DisplayInfoSerializeHandler(writer, value[i]);
		}
		writer.WriteEndArray();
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

	private JsonTypeInfo<List<MeloraRelease.Highlight>> Create_ListHighlight(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<List<MeloraRelease.Highlight>> jsonTypeInfo))
		{
			JsonCollectionInfoValues<List<MeloraRelease.Highlight>> collectionInfo = new JsonCollectionInfoValues<List<MeloraRelease.Highlight>>
			{
				ObjectCreator = () => new List<MeloraRelease.Highlight>(),
				SerializeHandler = ListHighlightSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateListInfo<List<MeloraRelease.Highlight>, MeloraRelease.Highlight>(options, collectionInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private void ListHighlightSerializeHandler(Utf8JsonWriter writer, List<MeloraRelease.Highlight>? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartArray();
		for (int i = 0; i < value.Count; i++)
		{
			HighlightSerializeHandler(writer, value[i]);
		}
		writer.WriteEndArray();
	}

	private JsonTypeInfo<List<string>> Create_ListString(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<List<string>> jsonTypeInfo))
		{
			JsonCollectionInfoValues<List<string>> collectionInfo = new JsonCollectionInfoValues<List<string>>
			{
				ObjectCreator = () => new List<string>(),
				SerializeHandler = ListStringSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateListInfo<List<string>, string>(options, collectionInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private void ListStringSerializeHandler(Utf8JsonWriter writer, List<string>? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartArray();
		for (int i = 0; i < value.Count; i++)
		{
			writer.WriteStringValue(value[i]);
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

	private JsonTypeInfo<int[]> Create_Int32Array(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<int[]> jsonTypeInfo))
		{
			JsonCollectionInfoValues<int[]> collectionInfo = new JsonCollectionInfoValues<int[]>
			{
				ObjectCreator = null,
				SerializeHandler = Int32ArraySerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateArrayInfo(options, collectionInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private void Int32ArraySerializeHandler(Utf8JsonWriter writer, int[]? value)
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

	private JsonTypeInfo<long> Create_Int64(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<long> jsonTypeInfo))
		{
			jsonTypeInfo = JsonMetadataServices.CreateValueInfo<long>(options, JsonMetadataServices.Int64Converter);
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private JsonTypeInfo<long?> Create_NullableInt64(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<long?> jsonTypeInfo))
		{
			JsonConverter nullableConverter = JsonMetadataServices.GetNullableConverter<long>(options);
			jsonTypeInfo = JsonMetadataServices.CreateValueInfo<long?>(options, nullableConverter);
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

	private JsonTypeInfo<string[]> Create_StringArray(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<string[]> jsonTypeInfo))
		{
			JsonCollectionInfoValues<string[]> collectionInfo = new JsonCollectionInfoValues<string[]>
			{
				ObjectCreator = null,
				SerializeHandler = StringArraySerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateArrayInfo(options, collectionInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private void StringArraySerializeHandler(Utf8JsonWriter writer, string[]? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartArray();
		for (int i = 0; i < value.Length; i++)
		{
			writer.WriteStringValue(value[i]);
		}
		writer.WriteEndArray();
	}

	private JsonTypeInfo<uint> Create_UInt32(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<uint> jsonTypeInfo))
		{
			jsonTypeInfo = JsonMetadataServices.CreateValueInfo<uint>(options, JsonMetadataServices.UInt32Converter);
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private JsonTypeInfo<uint?> Create_NullableUInt32(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<uint?> jsonTypeInfo))
		{
			JsonConverter nullableConverter = JsonMetadataServices.GetNullableConverter<uint>(options);
			jsonTypeInfo = JsonMetadataServices.CreateValueInfo<uint?>(options, nullableConverter);
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	public UiJson()
		: base(null)
	{
	}

	public UiJson(JsonSerializerOptions options)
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
		if (type == typeof(bool?))
		{
			return Create_NullableBoolean(options);
		}
		if (type == typeof(byte[]))
		{
			return Create_ByteArray(options);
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
		if (type == typeof(AppAudio))
		{
			return Create_AppAudio(options);
		}
		if (type == typeof(MixerState))
		{
			return Create_MixerState(options);
		}
		if (type == typeof(OutputDevice))
		{
			return Create_OutputDevice(options);
		}
		if (type == typeof(OutputKind))
		{
			return Create_OutputKind(options);
		}
		if (type == typeof(DisplayInfo))
		{
			return Create_DisplayInfo(options);
		}
		if (type == typeof(LicenceState))
		{
			return Create_LicenceState(options);
		}
		if (type == typeof(PreviewMessage))
		{
			return Create_PreviewMessage(options);
		}
		if (type == typeof(TrackState))
		{
			return Create_TrackState(options);
		}
		if (type == typeof(UiMessage))
		{
			return Create_UiMessage(options);
		}
		if (type == typeof(UpdateState))
		{
			return Create_UpdateState(options);
		}
		if (type == typeof(Track))
		{
			return Create_Track(options);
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
		if (type == typeof(MeloraRelease))
		{
			return Create_MeloraRelease(options);
		}
		if (type == typeof(MeloraRelease.Highlight))
		{
			return Create_Highlight(options);
		}
		if (type == typeof(OwnWallpaperSet))
		{
			return Create_OwnWallpaperSet(options);
		}
		if (type == typeof(Dictionary<string, double>))
		{
			return Create_DictionaryStringDouble(options);
		}
		if (type == typeof(Dictionary<string, JsonElement>))
		{
			return Create_DictionaryStringJsonElement(options);
		}
		if (type == typeof(Dictionary<string, string>))
		{
			return Create_DictionaryStringString(options);
		}
		if (type == typeof(IReadOnlyList<AppAudio>))
		{
			return Create_IReadOnlyListAppAudio(options);
		}
		if (type == typeof(IReadOnlyList<OutputDevice>))
		{
			return Create_IReadOnlyListOutputDevice(options);
		}
		if (type == typeof(List<DisplayInfo>))
		{
			return Create_ListDisplayInfo(options);
		}
		if (type == typeof(List<IslandTaskItem>))
		{
			return Create_ListIslandTaskItem(options);
		}
		if (type == typeof(List<MeloraRelease.Highlight>))
		{
			return Create_ListHighlight(options);
		}
		if (type == typeof(List<string>))
		{
			return Create_ListString(options);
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
		if (type == typeof(int[]))
		{
			return Create_Int32Array(options);
		}
		if (type == typeof(long))
		{
			return Create_Int64(options);
		}
		if (type == typeof(long?))
		{
			return Create_NullableInt64(options);
		}
		if (type == typeof(string))
		{
			return Create_String(options);
		}
		if (type == typeof(string[]))
		{
			return Create_StringArray(options);
		}
		if (type == typeof(uint))
		{
			return Create_UInt32(options);
		}
		if (type == typeof(uint?))
		{
			return Create_NullableUInt32(options);
		}
		return null;
	}
}
