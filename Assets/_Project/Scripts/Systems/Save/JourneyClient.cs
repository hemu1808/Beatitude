using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Beatitude.Core.MazeGeneration;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Beatitude.Systems.Save
{
    /// <summary>Opt-in transfer only. The player keeps the private key outside their game save.</summary>
    public sealed class JourneyClient
    {
        private static readonly HttpClient Http = new HttpClient(new HttpClientHandler
        {
            AllowAutoRedirect = false, UseCookies = false
        }) { Timeout = TimeSpan.FromSeconds(12), MaxResponseContentBufferSize = 600 * 1024 };

        private readonly string _origin, _key;
        public JourneyClient(string origin, string key)
        {
            if (!Uri.TryCreate(origin?.Trim(), UriKind.Absolute, out var uri) ||
                !string.IsNullOrEmpty(uri.UserInfo) || uri.PathAndQuery != "/" || uri.Fragment.Length != 0 ||
                !(uri.Scheme == "https" || (uri.Scheme == "http" && (uri.Host == "127.0.0.1" || uri.Host == "[::1]"))))
                throw new ArgumentException("Enter a trusted HTTPS server address.");
            _origin = uri.GetLeftPart(UriPartial.Authority);
            _key = key?.Trim();
        }

        public static string NewKey()
        {
            using var random = RandomNumberGenerator.Create();
            byte[] data = new byte[32];
            random.GetBytes(data);
            return BitConverter.ToString(data).Replace("-", "").ToLowerInvariant();
        }

        public static bool ValidKey(string text)
        {
            if (text?.Length != 64) return false;
            foreach (char c in text) if ("0123456789abcdef".IndexOf(c) < 0) return false;
            return true;
        }

        private async Task<JObject> Send(string path, HttpMethod method, JObject body, bool privateRequest,
            CancellationToken token)
        {
            using var request = new HttpRequestMessage(method, _origin + "/v1/" + path);
            if (privateRequest)
            {
                if (!ValidKey(_key)) throw new ArgumentException("Create a key or paste a 64-character private key.");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _key);
            }
            if (body != null)
                request.Content = new StringContent(body.ToString(Formatting.None), Encoding.UTF8, "application/json");
            using var response = await Http.SendAsync(request, token);
            if (response.StatusCode == HttpStatusCode.Conflict)
                throw new IOException("The save changed or the race ended. Refresh and try again.");
            if (path.StartsWith("verified/", StringComparison.Ordinal))
            {
                if ((int)response.StatusCode == 422) throw new IOException("The replay could not be verified.");
                if ((int)response.StatusCode == 503 || (int)response.StatusCode == 404)
                    throw new IOException("This server has no replay verifier.");
            }
            if (!response.IsSuccessStatusCode)
                throw new IOException($"Server declined the request ({(int)response.StatusCode}).");
            return JObject.Parse(await response.Content.ReadAsStringAsync());
        }

        public async Task<List<(string player, MazeBest run)>> Standings(MazeChallenge maze, bool weekly,
            MazeBest publish, CancellationToken token, bool verified = false, string inputs = null)
        {
            JObject body = null;
            if (publish != null)
            {
                if (publish.Code != maze.Code || GhostTrack.Decode(publish.Ghost, publish.Seconds, maze.Size) == null)
                    throw new ArgumentException("Finish this maze in under three minutes without hints.");
                if (verified && string.IsNullOrEmpty(inputs)) throw new ArgumentException("No fixed-step recording.");
                body = verified ? new JObject { ["rules"] = 1, ["inputs"] = inputs } : JObject.FromObject(publish);
            }
            var data = await Send((verified ? "verified/" : weekly ? "weekly/" : "boards/") + maze.Code,
                body == null ? HttpMethod.Get : HttpMethod.Post, body, body != null, token);
            if ((string)data["code"] != maze.Code || !(data["rows"] is JArray rows) || rows.Count > 50)
                throw new InvalidDataException();
            var result = new List<(string, MazeBest)>();
            foreach (var row in rows)
            {
                string player = (string)row["player"];
                if (player?.Length != 8 || !uint.TryParse(player, System.Globalization.NumberStyles.HexNumber,
                    System.Globalization.CultureInfo.InvariantCulture, out _)) continue;
                var run = row.ToObject<MazeBest>();
                if (run == null || run.Moves < 1 || GhostTrack.Decode(run.Ghost, run.Seconds, maze.Size) == null) continue;
                run.Code = maze.Code;
                result.Add((player, run));
            }
            return result;
        }

        public async Task<(int revision, SaveData data)> Inspect(CancellationToken token)
        {
            var response = await Send("save", HttpMethod.Get, null, true, token);
            int revision = (int)response["revision"];
            if (revision == 0) return (0, null);
            if (revision < 0 || !(response["save"] is JObject snapshot) ||
                !(snapshot["progression"]?["currentLevel"] is JValue) || !(snapshot["daily"] is JObject) ||
                (int?)snapshot["version"] != SaveDataVersion.Current)
                throw new InvalidDataException();
            var read = new MigrationService().MigrateAndDeserialize(snapshot.ToString(Formatting.None));
            if (!read.IsSuccess) throw new InvalidDataException();
            return (revision, read.Value);
        }

        public async Task Backup(SaveData data, int revision, CancellationToken token)
        {
            var snapshot = JObject.FromObject(data.Snapshot());
            snapshot["daily"] = new JObject();
            snapshot.Remove("analytics");
            snapshot.Remove("settings");
            snapshot.Remove("leaderboard");
            var body = new JObject { ["revision"] = revision, ["save"] = snapshot };
            if (Encoding.UTF8.GetByteCount(body.ToString(Formatting.None)) > 512 * 1024)
                throw new IOException("This journey exceeds the server’s 512 KB transfer limit. Keep the local copy until a larger backup is supported.");
            var response = await Send("save", HttpMethod.Put, body, true, token);
            if ((int?)response["revision"] != revision + 1) throw new InvalidDataException();
        }

        public static void PreserveDeviceData(SaveData incoming, SaveData local)
        {
            incoming.DailyChallenge = local.DailyChallenge;
            incoming.Settings = local.Settings;
            incoming.Analytics = local.Analytics;
            incoming.Leaderboard = local.Leaderboard;
        }
    }
}
