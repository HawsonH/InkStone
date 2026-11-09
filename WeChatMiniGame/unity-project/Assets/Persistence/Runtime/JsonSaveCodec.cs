using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using InkStone.Persistence.Contracts;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace InkStone.Persistence.Runtime
{

/// <summary>使用 JSON 和 SHA-256 信封编码聚合存档。</summary>
public sealed class JsonSaveCodec : ISaveCodec
{
    private static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
    {
        Culture = CultureInfo.InvariantCulture,
        DateParseHandling = DateParseHandling.None,
        Formatting = Formatting.None,
        MissingMemberHandling = MissingMemberHandling.Error,
        NullValueHandling = NullValueHandling.Include,
        TypeNameHandling = TypeNameHandling.None
    };

    public string SerializeSection(object payload)
    {
        if (payload == null)
        {
            throw new ArgumentNullException(nameof(payload));
        }

        return JsonConvert.SerializeObject(payload, Settings);
    }

    public T DeserializeSection<T>(string payloadJson)
    {
        if (string.IsNullOrWhiteSpace(payloadJson))
        {
            throw new ArgumentException("存档区段内容不能为空。", nameof(payloadJson));
        }

        var value = JsonConvert.DeserializeObject<T>(payloadJson, Settings);
        if (value == null)
        {
            throw new JsonSerializationException($"存档区段不能反序列化为 {typeof(T).FullName}。");
        }

        return value;
    }

    public byte[] EncodeDocument(GameSaveDocument document)
    {
        if (document == null)
        {
            throw new ArgumentNullException(nameof(document));
        }

        var sectionDtos = new List<SectionDto>();
        foreach (var section in document.Sections)
        {
            sectionDtos.Add(new SectionDto
            {
                Key = section.Key,
                Version = section.Version,
                Payload = JToken.Parse(section.PayloadJson)
            });
        }

        var documentDto = new DocumentDto
        {
            FormatVersion = document.FormatVersion,
            SavedAtUtc = document.SavedAtUtc.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture),
            Sections = sectionDtos
        };
        var payload = JObject.FromObject(documentDto, JsonSerializer.Create(Settings));
        var canonicalPayload = payload.ToString(Formatting.None);
        var envelope = new EnvelopeDto
        {
            Algorithm = "SHA-256",
            Checksum = ComputeSha256(canonicalPayload),
            Payload = payload
        };

        return Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(envelope, Settings));
    }

    public GameSaveDocument DecodeDocument(byte[] data)
    {
        if (data == null)
        {
            throw new ArgumentNullException(nameof(data));
        }

        try
        {
            var envelope = JsonConvert.DeserializeObject<EnvelopeDto>(Encoding.UTF8.GetString(data), Settings);
            if (envelope == null || envelope.Payload == null)
            {
                throw new JsonSerializationException("存档信封缺少 payload。");
            }

            if (!string.Equals(envelope.Algorithm, "SHA-256", StringComparison.Ordinal))
            {
                throw new JsonSerializationException($"不支持校验算法 '{envelope.Algorithm}'。");
            }

            var expected = ComputeSha256(envelope.Payload.ToString(Formatting.None));
            if (!FixedTimeEquals(expected, envelope.Checksum))
            {
                throw new CryptographicException("存档 SHA-256 校验失败。");
            }

            var documentDto = envelope.Payload.ToObject<DocumentDto>(JsonSerializer.Create(Settings));
            if (documentDto == null || documentDto.Sections == null)
            {
                throw new JsonSerializationException("聚合存档缺少 sections。");
            }

            if (!DateTimeOffset.TryParseExact(
                    documentDto.SavedAtUtc,
                    "O",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind,
                    out var savedAtUtc))
            {
                throw new JsonSerializationException("聚合存档的 savedAtUtc 无效。");
            }

            var sections = new List<SaveSection>();
            foreach (var section in documentDto.Sections)
            {
                if (section == null || section.Payload == null)
                {
                    throw new JsonSerializationException("聚合存档包含空区段。");
                }

                sections.Add(new SaveSection(
                    section.Key,
                    section.Version,
                    section.Payload.ToString(Formatting.None)));
            }

            return new GameSaveDocument(documentDto.FormatVersion, savedAtUtc, sections);
        }
        catch (SaveCorruptionException)
        {
            throw;
        }
        catch (Exception exception) when (
            exception is JsonException ||
            exception is CryptographicException ||
            exception is ArgumentException ||
            exception is NotSupportedException ||
            exception is FormatException)
        {
            throw new SaveCorruptionException("存档格式无效或内容已损坏。", exception);
        }
    }

    private static string ComputeSha256(string value)
    {
        using var algorithm = SHA256.Create();
        var hash = algorithm.ComputeHash(Encoding.UTF8.GetBytes(value));
        var builder = new StringBuilder(hash.Length * 2);
        foreach (var item in hash)
        {
            builder.Append(item.ToString("x2", CultureInfo.InvariantCulture));
        }

        return builder.ToString();
    }

    private static bool FixedTimeEquals(string expected, string actual)
    {
        if (expected == null || actual == null)
        {
            return false;
        }

        var expectedBytes = Encoding.ASCII.GetBytes(expected);
        var actualBytes = Encoding.ASCII.GetBytes(actual);
        if (expectedBytes.Length != actualBytes.Length)
        {
            return false;
        }

        var difference = 0;
        for (var index = 0; index < expectedBytes.Length; index++)
        {
            difference |= expectedBytes[index] ^ actualBytes[index];
        }

        return difference == 0;
    }

    private sealed class EnvelopeDto
    {
        [JsonProperty("algorithm", Required = Required.Always)]
        public string Algorithm { get; set; }

        [JsonProperty("checksum", Required = Required.Always)]
        public string Checksum { get; set; }

        [JsonProperty("payload", Required = Required.Always)]
        public JObject Payload { get; set; }
    }

    private sealed class DocumentDto
    {
        [JsonProperty("formatVersion", Required = Required.Always)]
        public int FormatVersion { get; set; }

        [JsonProperty("savedAtUtc", Required = Required.Always)]
        public string SavedAtUtc { get; set; }

        [JsonProperty("sections", Required = Required.Always)]
        public List<SectionDto> Sections { get; set; }
    }

    private sealed class SectionDto
    {
        [JsonProperty("key", Required = Required.Always)]
        public string Key { get; set; }

        [JsonProperty("version", Required = Required.Always)]
        public int Version { get; set; }

        [JsonProperty("payload", Required = Required.Always)]
        public JToken Payload { get; set; }
    }
}
}