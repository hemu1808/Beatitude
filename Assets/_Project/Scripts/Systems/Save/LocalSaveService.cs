using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Beatitude.Core.Utilities;
using Cysharp.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Beatitude.Systems.Save
{
    /// <summary>
    /// Local save service with ordered background transactions.
    /// Each save captures a detached snapshot before the first await.
    /// - Atomic write-temp-then-move transaction protocol (<c>save.tmp.json</c> → <c>save.json</c>)
    /// - Rolling 3-backup retention (<c>save.backup1..3.json</c>) with automatic corrupt-file fallback recovery
    /// - Forward schema version migration via <see cref="MigrationService"/>
    /// - Optional AES-256-CBC + HMAC-SHA256 authenticated encryption (<c>ENC1:</c> envelope format)
    /// </summary>
    public sealed class LocalSaveService : ISaveService, IDisposable
    {
        private const string SaveFileName = "save.json";
        private const string TempFileName = "save.tmp.json";
        private const string EncryptedEnvelopePrefix = "ENC1:";
        private const int MaxBackupCount = 3;

        // Deterministic key derivation salt for local save envelope authentication
        private static readonly byte[] KeySalt = Encoding.UTF8.GetBytes("Beatitude.Monument.SaveSalt.v2");

        private readonly object _queue = new object();
#if !UNITY_WEBGL || UNITY_EDITOR
        private Task _tail = Task.CompletedTask;
#endif
        private readonly MigrationService _migrationService;
        private readonly string _saveDirectory;
        private readonly LevelHistory _history;
        private readonly byte[] _aesKey;
        private readonly byte[] _hmacKey;

        private volatile SaveData _currentData = new SaveData();
        private bool _enableEncryption;
        private bool _disposed;

        /// <inheritdoc />
        public SaveData CurrentData => _currentData;

        /// <summary>Gets or sets whether saves are written using the AES-256 + HMAC-SHA256 encrypted envelope.</summary>
        public bool EnableEncryption
        {
            get => _enableEncryption;
            set => _enableEncryption = value;
        }

        /// <summary>Gets the full path to the primary save file.</summary>
        public string SaveFilePath => Path.Combine(_saveDirectory, SaveFileName);

        /// <summary>
        /// Initializes a new instance of the <see cref="LocalSaveService"/> class.
        /// </summary>
        /// <param name="migrationService">Schema migration service.</param>
        /// <param name="customDirectory">Optional directory override for isolated unit testing.</param>
        /// <param name="enableEncryption">Whether to encrypt payloads on disk using AES-256-CBC + HMAC-SHA256.</param>
        /// <param name="passphrase">Optional custom encryption passphrase.</param>
        public LocalSaveService(
            MigrationService migrationService = null,
            string customDirectory = null,
            bool enableEncryption = false,
            string passphrase = "Beatitude.DefaultLocalKey.2026")
        {
            _migrationService = migrationService ?? new MigrationService();
            _saveDirectory = !string.IsNullOrEmpty(customDirectory)
                ? customDirectory
                : Application.persistentDataPath;
            _enableEncryption = enableEncryption;

            using var kdf = new Rfc2898DeriveBytes(passphrase ?? "Beatitude", KeySalt, 1000, HashAlgorithmName.SHA256);
            _aesKey = kdf.GetBytes(32);  // 256-bit AES key
            _hmacKey = kdf.GetBytes(32); // 256-bit HMAC key
            _history = new LevelHistory(_saveDirectory, EncryptPayload, DecryptPayload);
        }

        // Chaining work under a short lock fixes the order before scheduling. No disk access,
        // serialization or validation runs on the player thread on threaded platforms.
        private Task<T> Enqueue<T>(Func<T> operation)
        {
            lock (_queue)
            {
                if (_disposed) throw new ObjectDisposedException(nameof(LocalSaveService));
#if UNITY_WEBGL && !UNITY_EDITOR
                // The single-threaded web player has no worker pool.
                try { return Task.FromResult(operation()); }
                catch (Exception error) { return Task.FromException<T>(error); }
#else
                var next = _tail.ContinueWith(_ => operation(), CancellationToken.None,
                    TaskContinuationOptions.None, TaskScheduler.Default);
                _tail = next;
                return next;
#endif
            }
        }

        /// <inheritdoc />
        public Task<bool> HasSaveDataAsync() => Enqueue(() =>
            File.Exists(SaveFilePath) || File.Exists(GetBackupPath(1)) ||
            File.Exists(GetBackupPath(2)) || File.Exists(GetBackupPath(3)));

        /// <inheritdoc />
        public async Task LoadAsync()
        {
            var result = await LoadResultAsync();
            if (result.IsSuccess || result.Error == SaveError.FileNotFound) return;
            throw new IOException(result.Error == SaveError.NewerVersion
                ? "This journey was saved by a newer version of Beatitude. Update the game to continue."
                : "Your saved journey could not be opened. Check that your storage is available, then retry.");
        }

        /// <inheritdoc />
        public async Task SaveAsync()
        {
            var result = await SaveResultAsync(_currentData);
            if (result.IsFailure)
            {
                throw new IOException($"Could not save Beatitude progress ({result.Error}).");
            }
        }

        /// <inheritdoc />
        public async UniTask<Result<SaveData, SaveError>> LoadResultAsync()
        {
            return await Enqueue(() =>
            {
#if ENABLE_PROFILER && UNITY_5_3_OR_NEWER
                using var scope = new Unity.Profiling.ProfilerMarker("Beatitude.LoadSave").Auto();
#endif
                var result = FindReadableSave(out _);
                if (result.IsSuccess) _currentData = result.Value;
                else if (result.Error == SaveError.FileNotFound) _currentData = new SaveData();
                return result;
            });
        }

        /// <inheritdoc />
        public async UniTask<Result<SaveError>> SaveResultAsync(SaveData data)
        {
            if (data == null) return Result<SaveError>.Fail(SaveError.InvalidData);
            var snapshot = data.Snapshot();
            bool encrypt = _enableEncryption;
            return await Enqueue(() =>
            {
                var result = WriteSnapshot(snapshot, encrypt);
                // Publish in queue order. Never replace live edits with the older frozen copy.
                if (result.IsSuccess) _currentData = data;
                return result;
            });
        }

        private Result<SaveError> WriteSnapshot(SaveData data, bool encrypt)
        {
#if ENABLE_PROFILER && UNITY_5_3_OR_NEWER
            using var scope = new Unity.Profiling.ProfilerMarker("Beatitude.WriteSave").Auto();
#endif
            try
            {
                if (data.Version > SaveDataVersion.Current) return Result<SaveError>.Fail(SaveError.NewerVersion);
                if (!data.HasRequiredSections()) return Result<SaveError>.Fail(SaveError.InvalidData);
                // Check the on-disk generation even when a caller writes before the first load.
                var existing = FindReadableSave(out bool primaryReadable);
                if (existing.IsFailure && existing.Error != SaveError.FileNotFound)
                    return Result<SaveError>.Fail(existing.Error);

                if (!Directory.Exists(_saveDirectory))
                {
                    Directory.CreateDirectory(_saveDirectory);
                }

                data.Version = SaveDataVersion.Current;

                string json = _history.Serialize(data, encrypt);
                string payloadToWrite = encrypt ? EncryptPayload(json) : json;

                string tempPath = Path.Combine(_saveDirectory, TempFileName);

                // 1. Write to temporary file and flush
                File.WriteAllText(tempPath, payloadToWrite, Encoding.UTF8);

                if (File.Exists(SaveFilePath))
                {
                    if (primaryReadable) RotateBackups();
                    File.Replace(tempPath, SaveFilePath, null);
                }
                else
                {
                    File.Move(tempPath, SaveFilePath);
                }
                PruneUnreferencedHistory();
                return Result<SaveError>.Ok();
            }
            catch (Exception)
            {
                return Result<SaveError>.Fail(SaveError.IoError);
            }
        }

        /// <inheritdoc />
        public Task DeleteSaveAsync() => Enqueue(() =>
        {
            File.Delete(SaveFilePath);
            for (int i = 1; i <= MaxBackupCount; i++) File.Delete(GetBackupPath(i));
            File.Delete(Path.Combine(_saveDirectory, TempFileName));
            _history.ForgetPages();
            _history.Prune(new HashSet<string>());
            _currentData = new SaveData();
            return true;
        });

        private void PruneUnreferencedHistory()
        {
            if (!Directory.Exists(Path.Combine(_saveDirectory, "save.history"))) return;
            try
            {
                var retained = new HashSet<string>();
                for (int slot = 0; slot <= MaxBackupCount; slot++)
                {
                    string path = slot == 0 ? SaveFilePath : GetBackupPath(slot);
                    if (!File.Exists(path)) continue;
                    string payload = File.ReadAllText(path, Encoding.UTF8);
                    string json = payload.StartsWith(EncryptedEnvelopePrefix, StringComparison.Ordinal)
                        ? DecryptPayload(payload) : payload;
                    var root = JObject.Parse(json, new JsonLoadSettings
                        { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
                    if (LevelHistory.IsManifest(root) && root["history"] is JObject pages)
                    {
                        foreach (var page in pages.Properties()) retained.Add((string)page.Value);
                    }
                    else if (!_migrationService.MigrateAndDeserialize(json).IsSuccess) return;
                }
                _history.Prune(retained);
            }
            catch (Exception)
            {
                // The primary already committed. Retain extra pages if any backup cannot be inspected.
            }
        }

        /// <summary>Gets the full path for backup slot <paramref name="index"/> (1..3).</summary>
        public string GetBackupPath(int index)
        {
            return Path.Combine(_saveDirectory, $"save.backup{index}.json");
        }

        private Result<SaveData, SaveError> FindReadableSave(out bool primaryReadable)
        {
            var first = TryLoadAndMigrateFromFile(SaveFilePath);
            primaryReadable = first.IsSuccess;
            if (primaryReadable || first.Error == SaveError.NewerVersion || first.Error == SaveError.IoError) return first;
            for (int i = 1; i <= MaxBackupCount; i++)
            {
                var backup = TryLoadAndMigrateFromFile(GetBackupPath(i));
                if (backup.IsSuccess || backup.Error == SaveError.NewerVersion || backup.Error == SaveError.IoError) return backup;
                if (first.Error == SaveError.FileNotFound) first = backup;
            }
            return first;
        }

        private Result<SaveData, SaveError> TryLoadAndMigrateFromFile(string path)
        {
            _history.ForgetPages();
            try
            {
                string rawContent = File.ReadAllText(path, Encoding.UTF8);
                if (string.IsNullOrWhiteSpace(rawContent))
                {
                    return Result<SaveData, SaveError>.Fail(SaveError.DeserializationFailed);
                }

                string json = rawContent.StartsWith(EncryptedEnvelopePrefix, StringComparison.Ordinal)
                    ? DecryptPayload(rawContent)
                    : rawContent;

                if (string.IsNullOrEmpty(json))
                {
                    return Result<SaveData, SaveError>.Fail(SaveError.DeserializationFailed);
                }

                var result = _migrationService.MigrateAndDeserialize(json);
                if (result.IsSuccess || result.Error != SaveError.NewerVersion) return result;

                // Recognize only our local history envelope. All other future files remain protected.
                var root = JObject.Parse(json, new JsonLoadSettings
                    { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
                if (!LevelHistory.IsManifest(root)) return result;
                if (!(root["journey"] is JObject journey)) throw new InvalidDataException();
                var restored = _migrationService.MigrateAndDeserialize(journey.ToString(Formatting.None));
                if (restored.IsFailure) return restored;
                _history.Restore(root, restored.Value,
                    rawContent.StartsWith(EncryptedEnvelopePrefix, StringComparison.Ordinal));
                return restored;
            }
            catch (FileNotFoundException)
            {
                return Result<SaveData, SaveError>.Fail(SaveError.FileNotFound);
            }
            catch (DirectoryNotFoundException)
            {
                return Result<SaveData, SaveError>.Fail(SaveError.FileNotFound);
            }
            catch (Exception ex) when (ex is CryptographicException || ex is FormatException || ex is InvalidDataException)
            {
                return Result<SaveData, SaveError>.Fail(SaveError.DeserializationFailed);
            }
            catch (Exception)
            {
                return Result<SaveData, SaveError>.Fail(SaveError.IoError);
            }
        }

        private string EncryptPayload(string plainJson)
        {
            using var aes = Aes.Create();
            aes.KeySize = 256;
            aes.Key = _aesKey;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;
            aes.GenerateIV();

            byte[] iv = aes.IV;
            byte[] plainBytes = Encoding.UTF8.GetBytes(plainJson);
            byte[] cipherBytes;

            using (var encryptor = aes.CreateEncryptor())
            {
                cipherBytes = encryptor.TransformFinalBlock(plainBytes, 0, plainBytes.Length);
            }

            // Combine IV (16 bytes) + Ciphertext
            byte[] ivAndCipher = new byte[iv.Length + cipherBytes.Length];
            Buffer.BlockCopy(iv, 0, ivAndCipher, 0, iv.Length);
            Buffer.BlockCopy(cipherBytes, 0, ivAndCipher, iv.Length, cipherBytes.Length);

            // Compute HMAC-SHA256 over (IV || Ciphertext) for tamper detection
            byte[] mac;
            using (var hmac = new HMACSHA256(_hmacKey))
            {
                mac = hmac.ComputeHash(ivAndCipher);
            }

            byte[] finalEnvelope = new byte[mac.Length + ivAndCipher.Length];
            Buffer.BlockCopy(mac, 0, finalEnvelope, 0, mac.Length);
            Buffer.BlockCopy(ivAndCipher, 0, finalEnvelope, mac.Length, ivAndCipher.Length);

            return EncryptedEnvelopePrefix + Convert.ToBase64String(finalEnvelope);
        }

        private string DecryptPayload(string envelopeText)
        {
            string base64 = envelopeText.Substring(EncryptedEnvelopePrefix.Length);
            byte[] envelope = Convert.FromBase64String(base64);

            // Minimum length: 32-byte HMAC + 16-byte IV + 16-byte AES block = 64 bytes
            if (envelope.Length < 64)
            {
                return null;
            }

            byte[] expectedMac = new byte[32];
            byte[] ivAndCipher = new byte[envelope.Length - 32];
            Buffer.BlockCopy(envelope, 0, expectedMac, 0, 32);
            Buffer.BlockCopy(envelope, 32, ivAndCipher, 0, ivAndCipher.Length);

            using (var hmac = new HMACSHA256(_hmacKey))
            {
                byte[] actualMac = hmac.ComputeHash(ivAndCipher);
                if (!ConstantTimeEquals(expectedMac, actualMac))
                {
                    return null;
                }
            }

            byte[] iv = new byte[16];
            byte[] cipherBytes = new byte[ivAndCipher.Length - 16];
            Buffer.BlockCopy(ivAndCipher, 0, iv, 0, 16);
            Buffer.BlockCopy(ivAndCipher, 16, cipherBytes, 0, cipherBytes.Length);

            using var aes = Aes.Create();
            aes.KeySize = 256;
            aes.Key = _aesKey;
            aes.IV = iv;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;

            using var decryptor = aes.CreateDecryptor();
            byte[] plainBytes = decryptor.TransformFinalBlock(cipherBytes, 0, cipherBytes.Length);
            return Encoding.UTF8.GetString(plainBytes);
        }

        private static bool ConstantTimeEquals(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length)
            {
                return false;
            }

            int diff = 0;
            for (int i = 0; i < a.Length; i++)
            {
                diff |= a[i] ^ b[i];
            }

            return diff == 0;
        }

        private void RotateBackups()
        {
            string oldest = GetBackupPath(MaxBackupCount);
            if (File.Exists(oldest))
            {
                File.Delete(oldest);
            }

            for (int i = MaxBackupCount - 1; i >= 1; i--)
            {
                string src = GetBackupPath(i);
                string dst = GetBackupPath(i + 1);
                if (File.Exists(src))
                {
                    File.Move(src, dst);
                }
            }

            File.Copy(SaveFilePath, GetBackupPath(1), overwrite: true);
        }

        /// <inheritdoc />
        public void Dispose()
        {
            // Already accepted transactions own their snapshots and finish without blocking shutdown.
            lock (_queue) _disposed = true;
        }
    }
}
