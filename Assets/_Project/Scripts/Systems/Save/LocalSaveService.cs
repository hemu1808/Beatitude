using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Beatitude.Core.Utilities;
using Cysharp.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine;

namespace Beatitude.Systems.Save
{
    /// <summary>
    /// Enterprise local save service featuring:
    /// - Thread-safe asynchronous I/O serialized via <see cref="SemaphoreSlim"/>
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

        private readonly SemaphoreSlim _ioLock = new SemaphoreSlim(1, 1);
        private readonly MigrationService _migrationService;
        private readonly string _saveDirectory;
        private readonly byte[] _aesKey;
        private readonly byte[] _hmacKey;

        private SaveData _currentData = new SaveData();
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
        }

        /// <inheritdoc />
        public Task<bool> HasSaveDataAsync()
        {
            return Task.FromResult(File.Exists(SaveFilePath) || File.Exists(GetBackupPath(1)) ||
                File.Exists(GetBackupPath(2)) || File.Exists(GetBackupPath(3)));
        }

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
            await _ioLock.WaitAsync();
            try
            {
                var result = FindReadableSave(out _);
                if (result.IsSuccess) _currentData = result.Value;
                else if (result.Error == SaveError.FileNotFound) _currentData = new SaveData();
                return result;
            }
            finally
            {
                _ioLock.Release();
            }
        }

        /// <inheritdoc />
        public async UniTask<Result<SaveError>> SaveResultAsync(SaveData data)
        {
            if (data == null || !data.HasRequiredSections())
            {
                return Result<SaveError>.Fail(SaveError.InvalidData);
            }

            await _ioLock.WaitAsync();
            try
            {
                if (data.Version > SaveDataVersion.Current) return Result<SaveError>.Fail(SaveError.NewerVersion);
                // Check the on-disk generation even when a caller writes before the first load.
                var existing = FindReadableSave(out bool primaryReadable);
                if (existing.IsFailure && existing.Error != SaveError.FileNotFound)
                    return Result<SaveError>.Fail(existing.Error);

                if (!Directory.Exists(_saveDirectory))
                {
                    Directory.CreateDirectory(_saveDirectory);
                }

                data.Version = SaveDataVersion.Current;

                string json = JsonConvert.SerializeObject(data, Formatting.Indented);
                string payloadToWrite = _enableEncryption ? EncryptPayload(json) : json;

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
                _currentData = data;
                return Result<SaveError>.Ok();
            }
            catch (Exception)
            {
                return Result<SaveError>.Fail(SaveError.IoError);
            }
            finally
            {
                _ioLock.Release();
            }
        }

        /// <inheritdoc />
        public async Task DeleteSaveAsync()
        {
            await _ioLock.WaitAsync();
            try
            {
                if (File.Exists(SaveFilePath))
                {
                    File.Delete(SaveFilePath);
                }

                for (int i = 1; i <= MaxBackupCount; i++)
                {
                    string backupPath = GetBackupPath(i);
                    if (File.Exists(backupPath))
                    {
                        File.Delete(backupPath);
                    }
                }

                _currentData = new SaveData();
            }
            finally
            {
                _ioLock.Release();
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

                return _migrationService.MigrateAndDeserialize(json);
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
            if (_disposed) return;
            _disposed = true;
            _ioLock.Dispose();
        }
    }
}
