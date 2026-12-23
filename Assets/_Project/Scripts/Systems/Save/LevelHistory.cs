using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Beatitude.Systems.Save
{
    /// <summary>
    /// Local storage for long campaigns. A small, atomically replaced manifest owns immutable
    /// pages shared by the primary and its backups. The live model and cloud transfer stay v2.
    /// </summary>
    internal sealed class LevelHistory
    {
        private const int PageSize = 512;
        private const int LastPage = 1000000 / PageSize;
        private const string Format = "beatitude-levels-1";
        private readonly string _folder;
        private readonly Func<string, string> _encrypt, _decrypt;
        private readonly Dictionary<int, (string content, string id, bool encrypted)> _loaded = new();

        public LevelHistory(string directory, Func<string, string> encrypt, Func<string, string> decrypt)
        {
            _folder = Path.Combine(directory, "save.history");
            _encrypt = encrypt;
            _decrypt = decrypt;
        }

        private static string Id(string payload)
        {
            using var digest = SHA256.Create();
            return BitConverter.ToString(digest.ComputeHash(Encoding.UTF8.GetBytes(payload))).Replace("-", "");
        }

        private static bool ValidId(string id) => id?.Length == 64 && id.All(c =>
            (c >= 'A' && c <= 'F') || (c >= '0' && c <= '9'));

        private string Store(int page, string content, bool encrypt)
        {
            if (_loaded.TryGetValue(page, out var previous) && previous.encrypted == encrypt &&
                previous.content == content) return previous.id;

            string payload = encrypt ? _encrypt(content) : content;
            string id = Id(payload);
            string path = Path.Combine(_folder, id + ".page");
            Commit(path, payload);
            Commit(path + ".spare", payload);
            return id;
        }

        private static void Commit(string path, string payload)
        {
            if (File.Exists(path) && new FileInfo(path).Length <= 16384 && File.ReadAllText(path) == payload) return;
            string temporary = path + ".tmp";
            File.WriteAllText(temporary, payload, Encoding.UTF8);
            if (File.Exists(path)) File.Replace(temporary, path, null);
            else File.Move(temporary, path);
        }

        private static string ReadPage(string path, string id)
        {
            try
            {
                if (!File.Exists(path) || new FileInfo(path).Length > 16384) return null;
                string payload = File.ReadAllText(path, Encoding.UTF8);
                return Id(payload) == id ? payload : null;
            }
            catch (IOException) { return null; }
        }

        // Only the writer's private snapshot is partitioned. Keep the latest range inline.
        public string Serialize(SaveData snapshot, bool encrypt)
        {
            var progress = snapshot.Progression;
            var scores = progress.LevelBestScores;
            var times = progress.LevelBestTimes;
            if (scores.Count <= PageSize && times.Count <= PageSize)
                return JsonConvert.SerializeObject(snapshot, Formatting.None);

            int latest = Math.Max(scores.Keys.DefaultIfEmpty().Max(), times.Keys.DefaultIfEmpty().Max()) / PageSize;
            var pages = new Dictionary<int, float[]>();
            Dictionary<int, float> Partition(Dictionary<int, float> values, int offset)
            {
                var recent = new Dictionary<int, float>();
                foreach (var pair in values)
                {
                    int index = pair.Key / PageSize;
                    if (index == latest)
                    {
                        recent.Add(pair.Key, pair.Value);
                        continue;
                    }
                    if (!pages.TryGetValue(index, out var page))
                    {
                        page = new float[PageSize * 2];
                        Array.Fill(page, -1f); // Missing score and missing time are independent.
                        pages.Add(index, page);
                    }
                    page[(pair.Key % PageSize) * 2 + offset] = pair.Value;
                }
                return recent;
            }

            progress.LevelBestScores = Partition(scores, 0);
            progress.LevelBestTimes = Partition(times, 1);
            Directory.CreateDirectory(_folder);
            var manifest = new JObject();
            foreach (var pair in pages)
            {
                using var stream = new MemoryStream();
                using var writer = new BinaryWriter(stream);
                writer.Write(pair.Key);
                foreach (float value in pair.Value) writer.Write(value);
                manifest[pair.Key.ToString()] = Store(pair.Key, Convert.ToBase64String(stream.ToArray()), encrypt);
            }

            // Older clients reject this local envelope instead of silently discarding archived records.
            return new JObject
            {
                ["version"] = 3, ["storage"] = Format, ["history"] = manifest,
                ["scoreCount"] = scores.Count, ["timeCount"] = times.Count,
                ["journey"] = JObject.FromObject(snapshot)
            }.ToString(Formatting.None);
        }

        public static bool IsManifest(JObject root) =>
            root["version"]?.Type == JTokenType.Integer && root["version"].ToString() == "3" &&
            root["storage"]?.Type == JTokenType.String && (string)root["storage"] == Format;

        public void Restore(JObject root, SaveData data, bool encrypted)
        {
            _loaded.Clear();
            var manifest = root["history"] as JObject;
            if (manifest == null || manifest.Count < 1 || manifest.Count > LastPage) throw new InvalidDataException();
            var seen = new HashSet<int>();
            var progress = data.Progression;
            foreach (var property in manifest.Properties())
            {
                string id = (property.Value as JValue)?.Value as string;
                if (!ValidId(id) || !int.TryParse(property.Name, out int page) || page < 0 || page > LastPage ||
                    !seen.Add(page)) throw new InvalidDataException();

                string path = Path.Combine(_folder, id + ".page");
                string primary = ReadPage(path, id);
                string spare = ReadPage(path + ".spare", id);
                string payload = primary ?? spare ?? throw new InvalidDataException();
                string content = encrypted ? _decrypt(payload) : payload;
                if (content == null) throw new InvalidDataException();
                var bytes = Convert.FromBase64String(content);
                if (bytes.Length != sizeof(int) + PageSize * 2 * sizeof(float)) throw new InvalidDataException();
                using var reader = new BinaryReader(new MemoryStream(bytes));
                if (reader.ReadInt32() != page) throw new InvalidDataException();
                for (int i = 0; i < PageSize; i++)
                {
                    int key = page * PageSize + i;
                    float score = reader.ReadSingle(), time = reader.ReadSingle();
                    if (score != -1f && !progress.LevelBestScores.TryAdd(key, score)) throw new InvalidDataException();
                    if (time != -1f && !progress.LevelBestTimes.TryAdd(key, time)) throw new InvalidDataException();
                }
                // Missing replicas (including pre-upgrade saves) are rebuilt on the next write.
                if (primary != null && spare != null) _loaded.Add(page, (content, id, encrypted));
            }
            // A truncated page list can still be valid JSON and contain only valid page IDs.
            if (!JToken.DeepEquals(root["scoreCount"], new JValue(progress.LevelBestScores.Count)) ||
                !JToken.DeepEquals(root["timeCount"], new JValue(progress.LevelBestTimes.Count)) ||
                !data.HasRequiredSections()) throw new InvalidDataException();
        }

        public void ForgetPages() => _loaded.Clear();

        // Call only when every remaining generation has a readable manifest, or after explicit deletion.
        public void Prune(HashSet<string> retained)
        {
            if (!Directory.Exists(_folder)) return;
            File.Delete(Path.Combine(_folder, "page.tmp"));
            foreach (var file in Directory.EnumerateFiles(_folder, "*.page*"))
            {
                string name = Path.GetFileName(file);
                if (name.Length < 69) continue;
                string id = name.Substring(0, 64);
                if (ValidId(id) && (name == id + ".page.tmp" || name == id + ".page.spare.tmp")) File.Delete(file);
                if (name != id + ".page" && name != id + ".page.spare") continue;
                if (ValidId(id) && !retained.Contains(id)) File.Delete(file);
            }
        }
    }
}
