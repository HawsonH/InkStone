using System;
using InkStone.GameSystems.Stamina.Contracts;
using InkStone.Persistence.Contracts;
using Newtonsoft.Json;

namespace InkStone.Persistence.Participants
{

public sealed class StaminaSaveParticipant : ISaveParticipant
{
    public const string Key = "stamina";
    public const int CurrentVersion = 1;

    private readonly IStaminaSystem _system;

    public StaminaSaveParticipant(IStaminaSystem system)
    {
        _system = system ?? throw new ArgumentNullException(nameof(system));
    }

    public string SectionKey => Key;

    public CapturedSaveSection Capture()
    {
        var snapshot = _system.CaptureSnapshot();
        return new CapturedSaveSection(
            Key,
            CurrentVersion,
            new StaminaSaveDataV1 { Current = snapshot.Current, Maximum = snapshot.Maximum });
    }

    public IPreparedSaveRestore PrepareRestore(SaveSection section, ISaveCodec codec)
    {
        if (section == null) throw new ArgumentNullException(nameof(section));
        if (codec == null) throw new ArgumentNullException(nameof(codec));
        if (!string.Equals(section.Key, Key, StringComparison.Ordinal))
            throw new SaveException($"体力参与者不能读取区段 '{section.Key}'。");
        if (section.Version != CurrentVersion)
            throw new SaveException($"不支持体力存档版本 {section.Version}。");

        var data = codec.DeserializeSection<StaminaSaveDataV1>(section.PayloadJson);
        var target = new StaminaSnapshot(data.Current, data.Maximum);
        return new PreparedSaveRestore<StaminaSnapshot>(_system.Restore, target, _system.CaptureSnapshot());
    }

    private sealed class StaminaSaveDataV1
    {
        [JsonProperty("current", Required = Required.Always)]
        public int Current { get; set; }

        [JsonProperty("maximum", Required = Required.Always)]
        public int Maximum { get; set; }
    }
}
}