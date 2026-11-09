using System;
using InkStone.GameSystems.Currency.Contracts;
using InkStone.Persistence.Contracts;
using Newtonsoft.Json;

namespace InkStone.Persistence.Participants
{

public sealed class CurrencySaveParticipant : ISaveParticipant
{
    public const string Key = "currency";
    public const int CurrentVersion = 1;

    private readonly ICurrencySystem _system;

    public CurrencySaveParticipant(ICurrencySystem system)
    {
        _system = system ?? throw new ArgumentNullException(nameof(system));
    }

    public string SectionKey => Key;

    public CapturedSaveSection Capture()
    {
        var snapshot = _system.CaptureSnapshot();
        return new CapturedSaveSection(Key, CurrentVersion, new CurrencySaveDataV1 { Coins = snapshot.Coins });
    }

    public IPreparedSaveRestore PrepareRestore(SaveSection section, ISaveCodec codec)
    {
        EnsureSection(section, codec);
        var data = codec.DeserializeSection<CurrencySaveDataV1>(section.PayloadJson);
        var target = new CurrencySnapshot(data.Coins);
        return new PreparedSaveRestore<CurrencySnapshot>(_system.Restore, target, _system.CaptureSnapshot());
    }

    private static void EnsureSection(SaveSection section, ISaveCodec codec)
    {
        if (section == null) throw new ArgumentNullException(nameof(section));
        if (codec == null) throw new ArgumentNullException(nameof(codec));
        if (!string.Equals(section.Key, Key, StringComparison.Ordinal))
            throw new SaveException($"货币参与者不能读取区段 '{section.Key}'。");
        if (section.Version != CurrentVersion)
            throw new SaveException($"不支持货币存档版本 {section.Version}。");
    }

    private sealed class CurrencySaveDataV1
    {
        [JsonProperty("coins", Required = Required.Always)]
        public int Coins { get; set; }
    }
}
}