using System;
using System.CodeDom.Compiler;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace SlayTheSpire2.LAN.Multiplayer.Models;

[JsonSerializable(typeof(SettingsModel))]
[GeneratedCode("System.Text.Json.SourceGeneration", "9.0.15.404")]
public class SettingsModelContext : JsonSerializerContext, IJsonTypeInfoResolver
{
	private JsonTypeInfo<SettingsModel>? _SettingsModel;

	private JsonTypeInfo<int>? _Int32;

	private JsonTypeInfo<string>? _String;

	private JsonTypeInfo<ulong>? _UInt64;

	private JsonTypeInfo<ushort>? _UInt16;

	private static readonly JsonSerializerOptions s_defaultOptions = new JsonSerializerOptions();

	private const BindingFlags InstanceMemberBindingFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

	private static readonly JsonEncodedText PropName_host_port = JsonEncodedText.Encode("host_port");

	private static readonly JsonEncodedText PropName_host_max_players = JsonEncodedText.Encode("host_max_players");

	private static readonly JsonEncodedText PropName_ip_address = JsonEncodedText.Encode("ip_address");

	private static readonly JsonEncodedText PropName_net_id = JsonEncodedText.Encode("net_id");

	private static readonly JsonEncodedText PropName_player_name = JsonEncodedText.Encode("player_name");

	private static readonly JsonEncodedText PropName_SchemaVersion = JsonEncodedText.Encode("SchemaVersion");

	public JsonTypeInfo<SettingsModel> SettingsModel => _SettingsModel ?? (_SettingsModel = (JsonTypeInfo<SettingsModel>)Options.GetTypeInfo(typeof(SettingsModel)));

	public JsonTypeInfo<int> Int32 => _Int32 ?? (_Int32 = (JsonTypeInfo<int>)Options.GetTypeInfo(typeof(int)));

	public JsonTypeInfo<string> String => _String ?? (_String = (JsonTypeInfo<string>)Options.GetTypeInfo(typeof(string)));

	public JsonTypeInfo<ulong> UInt64 => _UInt64 ?? (_UInt64 = (JsonTypeInfo<ulong>)Options.GetTypeInfo(typeof(ulong)));

	public JsonTypeInfo<ushort> UInt16 => _UInt16 ?? (_UInt16 = (JsonTypeInfo<ushort>)Options.GetTypeInfo(typeof(ushort)));

	public static SettingsModelContext Default { get; } = new SettingsModelContext(new JsonSerializerOptions(s_defaultOptions));

	protected override JsonSerializerOptions? GeneratedSerializerOptions { get; } = s_defaultOptions;

	private JsonTypeInfo<SettingsModel> Create_SettingsModel(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<SettingsModel> jsonTypeInfo))
		{
			JsonObjectInfoValues<SettingsModel> objectInfo = new JsonObjectInfoValues<SettingsModel>
			{
				ObjectCreator = () => new SettingsModel(),
				ObjectWithParameterizedConstructorCreator = null,
				PropertyMetadataInitializer = (JsonSerializerContext _) => SettingsModelPropInit(options),
				ConstructorParameterMetadataInitializer = null,
				ConstructorAttributeProviderFactory = () => typeof(SettingsModel).GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Array.Empty<Type>(), null),
				SerializeHandler = SettingsModelSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] SettingsModelPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[6];
		JsonPropertyInfoValues<ushort> propertyInfo = new JsonPropertyInfoValues<ushort>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(SettingsModel),
			Converter = null,
			Getter = (object obj) => ((SettingsModel)obj).HostPort,
			Setter = (object obj, ushort value) =>
			{
				((SettingsModel)obj).HostPort = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "HostPort",
			JsonPropertyName = "host_port",
			AttributeProviderFactory = () => typeof(SettingsModel).GetProperty("HostPort", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(ushort), Array.Empty<Type>(), null)
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<int> propertyInfo2 = new JsonPropertyInfoValues<int>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(SettingsModel),
			Converter = null,
			Getter = (object obj) => ((SettingsModel)obj).HostMaxPlayers,
			Setter = (object obj, int value) =>
			{
				((SettingsModel)obj).HostMaxPlayers = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "HostMaxPlayers",
			JsonPropertyName = "host_max_players",
			AttributeProviderFactory = () => typeof(SettingsModel).GetProperty("HostMaxPlayers", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(int), Array.Empty<Type>(), null)
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		JsonPropertyInfoValues<string> propertyInfo3 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(SettingsModel),
			Converter = null,
			Getter = (object obj) => ((SettingsModel)obj).IPAddress,
			Setter = (object obj, string? value) =>
			{
				((SettingsModel)obj).IPAddress = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "IPAddress",
			JsonPropertyName = "ip_address",
			AttributeProviderFactory = () => typeof(SettingsModel).GetProperty("IPAddress", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		array[2].IsGetNullable = false;
		array[2].IsSetNullable = false;
		JsonPropertyInfoValues<ulong> propertyInfo4 = new JsonPropertyInfoValues<ulong>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(SettingsModel),
			Converter = null,
			Getter = (object obj) => ((SettingsModel)obj).NetId,
			Setter = (object obj, ulong value) =>
			{
				((SettingsModel)obj).NetId = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "NetId",
			JsonPropertyName = "net_id",
			AttributeProviderFactory = () => typeof(SettingsModel).GetProperty("NetId", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(ulong), Array.Empty<Type>(), null)
		};
		array[3] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo4);
		JsonPropertyInfoValues<string> propertyInfo5 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(SettingsModel),
			Converter = null,
			Getter = (object obj) => ((SettingsModel)obj).PlayerName,
			Setter = (object obj, string? value) =>
			{
				((SettingsModel)obj).PlayerName = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "PlayerName",
			JsonPropertyName = "player_name",
			AttributeProviderFactory = () => typeof(SettingsModel).GetProperty("PlayerName", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(string), Array.Empty<Type>(), null)
		};
		array[4] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo5);
		array[4].IsGetNullable = false;
		array[4].IsSetNullable = false;
		JsonPropertyInfoValues<int> propertyInfo6 = new JsonPropertyInfoValues<int>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(SettingsModel),
			Converter = null,
			Getter = (object obj) => ((SettingsModel)obj).SchemaVersion,
			Setter = (object obj, int value) =>
			{
				((SettingsModel)obj).SchemaVersion = value;
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "SchemaVersion",
			JsonPropertyName = null,
			AttributeProviderFactory = () => typeof(SettingsModel).GetProperty("SchemaVersion", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(int), Array.Empty<Type>(), null)
		};
		array[5] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo6);
		return array;
	}

	private void SettingsModelSerializeHandler(Utf8JsonWriter writer, SettingsModel? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteNumber(PropName_host_port, value.HostPort);
		writer.WriteNumber(PropName_host_max_players, value.HostMaxPlayers);
		writer.WriteString(PropName_ip_address, value.IPAddress);
		writer.WriteNumber(PropName_net_id, value.NetId);
		writer.WriteString(PropName_player_name, value.PlayerName);
		writer.WriteNumber(PropName_SchemaVersion, value.SchemaVersion);
		writer.WriteEndObject();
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

	private JsonTypeInfo<ulong> Create_UInt64(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<ulong> jsonTypeInfo))
		{
			jsonTypeInfo = JsonMetadataServices.CreateValueInfo<ulong>(options, JsonMetadataServices.UInt64Converter);
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private JsonTypeInfo<ushort> Create_UInt16(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<ushort> jsonTypeInfo))
		{
			jsonTypeInfo = JsonMetadataServices.CreateValueInfo<ushort>(options, JsonMetadataServices.UInt16Converter);
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	public SettingsModelContext()
		: base(null)
	{
	}

	public SettingsModelContext(JsonSerializerOptions options)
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
		Options.TryGetTypeInfo(type, out JsonTypeInfo typeInfo);
		return typeInfo;
	}

	JsonTypeInfo? IJsonTypeInfoResolver.GetTypeInfo(Type type, JsonSerializerOptions options)
	{
		if (type == typeof(SettingsModel))
		{
			return Create_SettingsModel(options);
		}
		if (type == typeof(int))
		{
			return Create_Int32(options);
		}
		if (type == typeof(string))
		{
			return Create_String(options);
		}
		if (type == typeof(ulong))
		{
			return Create_UInt64(options);
		}
		if (type == typeof(ushort))
		{
			return Create_UInt16(options);
		}
		return null;
	}
}
