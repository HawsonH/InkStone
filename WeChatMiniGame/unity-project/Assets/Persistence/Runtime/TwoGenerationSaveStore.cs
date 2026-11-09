using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using InkStone.Persistence.Contracts;
using Newtonsoft.Json;

namespace InkStone.Persistence.Runtime
{
    public interface ILocalSaveKeyValue
    {
        string Read(string key);
        void Write(string key, string value);
    }

    // The document bytes are unchanged. Only the platform storage envelope differs.
    public sealed class TwoGenerationSaveStore : ISaveStore
    {
        private const string Prefix = "inkstone.wechat.save.v1.";
        private readonly ILocalSaveKeyValue _storage;
        private readonly int _maximumBytes;

        public TwoGenerationSaveStore(ILocalSaveKeyValue storage, int maximumBytes = 512 * 1024)
        {
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            if (maximumBytes < 1) throw new ArgumentOutOfRangeException(nameof(maximumBytes));
            _maximumBytes = maximumBytes;
        }

        public Task WriteAsync(string slot, byte[] data, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var key = Key(slot);
            if (data == null || data.Length == 0 || data.Length > _maximumBytes)
                throw new SaveException("Mini-game save size is empty or exceeds the local storage limit.");
            var marker = ReadMarker(key);
            var protectedGeneration = FindCommittedGeneration(key, marker);
            if (marker != null && protectedGeneration < 0)
                throw new SaveException("Both committed save generations are damaged; refusing to overwrite.");
            var target = protectedGeneration == 0 ? 1 : 0;
            var revision = checked((marker?.Revision ?? 0) + 1);
            var generation = new Generation { Revision = revision, Payload = Convert.ToBase64String(data), Hash = Hash(data) };
            var encoded = JsonConvert.SerializeObject(generation);
            _storage.Write(key + ".g" + target, encoded);
            if (!string.Equals(_storage.Read(key + ".g" + target), encoded, StringComparison.Ordinal))
                throw new SaveException("Mini-game save generation failed read-back verification.");
            cancellationToken.ThrowIfCancellationRequested();
            // A single atomic key write publishes the new generation. No cancellation
            // or fallible cleanup follows this commit point.
            _storage.Write(key + ".commit", JsonConvert.SerializeObject(new Marker
            { Generation = target, Revision = revision, Hash = generation.Hash }));
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<StoredSaveCandidate>> ReadCandidatesAsync(string slot, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var key = Key(slot);
            var marker = ReadMarker(key);
            var candidates = new List<StoredSaveCandidate>();
            if (marker == null) return Task.FromResult<IReadOnlyList<StoredSaveCandidate>>(candidates);
            var primary = ReadGeneration(key, marker.Generation);
            if (Matches(primary, marker)) candidates.Add(new StoredSaveCandidate(StoredSaveKind.Primary, Decode(primary)));
            var backup = ReadGeneration(key, 1 - marker.Generation);
            if (backup != null && backup.Revision < marker.Revision)
                candidates.Add(new StoredSaveCandidate(StoredSaveKind.Backup, Decode(backup)));
            if (candidates.Count == 0) throw new SaveException("No valid committed mini-game save generation remains.");
            return Task.FromResult<IReadOnlyList<StoredSaveCandidate>>(candidates);
        }

        private int FindCommittedGeneration(string key, Marker marker)
        {
            if (marker == null) return -1;
            if (Matches(ReadGeneration(key, marker.Generation), marker)) return marker.Generation;
            var backup = ReadGeneration(key, 1 - marker.Generation);
            return backup != null && backup.Revision < marker.Revision ? 1 - marker.Generation : -1;
        }

        private Marker ReadMarker(string key)
        {
            var json = _storage.Read(key + ".commit");
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                var value = JsonConvert.DeserializeObject<Marker>(json);
                if (value == null || value.Revision < 1 || value.Generation < 0 || value.Generation > 1 || value.Hash?.Length != 64)
                    throw new FormatException("Invalid commit marker.");
                return value;
            }
            catch (Exception exception) when (exception is JsonException || exception is FormatException)
            { throw new SaveException("Mini-game save commit marker is damaged; refusing a new game overwrite.", exception); }
        }

        private Generation ReadGeneration(string key, int index)
        {
            var json = _storage.Read(key + ".g" + index);
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                var value = JsonConvert.DeserializeObject<Generation>(json);
                if (value == null || value.Revision < 1 || value.Payload == null || value.Payload.Length > (_maximumBytes + 2) / 3 * 4)
                    return null;
                var bytes = Convert.FromBase64String(value.Payload);
                return bytes.Length > 0 && bytes.Length <= _maximumBytes && Hash(bytes) == value.Hash ? value : null;
            }
            catch (Exception exception) when (exception is JsonException || exception is FormatException) { return null; }
        }

        private static bool Matches(Generation value, Marker marker) =>
            value != null && value.Revision == marker.Revision && value.Hash == marker.Hash;
        private static byte[] Decode(Generation value) => Convert.FromBase64String(value.Payload);
        private static string Key(string slot)
        {
            if (string.IsNullOrWhiteSpace(slot) || slot.Length > 64) throw new ArgumentException("Invalid save slot.", nameof(slot));
            foreach (var character in slot)
                if (!char.IsLetterOrDigit(character) && character != '-' && character != '_') throw new ArgumentException("Invalid save slot.", nameof(slot));
            return Prefix + slot;
        }
        private static string Hash(byte[] bytes)
        {
            using var algorithm = SHA256.Create();
            return BitConverter.ToString(algorithm.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }
        private sealed class Marker { public int Generation; public long Revision; public string Hash; }
        private sealed class Generation { public long Revision; public string Payload; public string Hash; }
    }
}
