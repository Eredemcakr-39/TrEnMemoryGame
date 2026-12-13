using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
#if UNITY_ANDROID && TREN_PLAY_GAMES
using GooglePlayGames;
using GooglePlayGames.BasicApi;
using GooglePlayGames.BasicApi.SavedGame;
#endif

namespace TrEnMemoryGame.Auth
{
    internal static class PlayGamesServices
    {
        private const string SlotName = "tren_progress_v1";
        internal const string Guest = "Misafir";
        private const string AccountPrefix = "playgames_";
        internal const string Unavailable = "Google Play Games bu sürümde henüz yapılandırılmadı.";

        [Serializable]
        private sealed class BoardIds
        {
            public string cards12;
            public string cards16;
            public string cards20;
        }

        private sealed class Slot
        {
            internal string Json;
            internal Action<string, Action<bool>> Save;
        }

        internal sealed class Choice
        {
            internal readonly string Description;
            internal readonly Action UseCloud;
            internal readonly Action KeepDevice;

            internal Choice(ProgressSnapshot device, ProgressSnapshot cloud, Action useCloud, Action keepDevice)
            {
                Description = "CİHAZDAKİ KAYIT\n" + device.Summary + "\n\nBULUTTAKİ KAYIT\n" + cloud.Summary +
                    "\n\nİlerlemek için bir kayıt seç.";
                UseCloud = useCloud;
                KeepDevice = keepDevice;
            }
        }

        private static BoardIds boardIds;
        private static bool submitting;
        private static bool authenticating;
        private static string connectionId;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            authenticating = false;
            submitting = false;
            connectionId = null;
            boardIds = null;
        }

        private static bool AndroidDevice => Application.platform == RuntimePlatform.Android;

        internal static bool Available
        {
            get
            {
#if UNITY_ANDROID && TREN_PLAY_GAMES
                var settings = PlayGamesSettings.LoadInstance();
                return AndroidDevice && settings != null && !string.IsNullOrWhiteSpace(settings.AppId);
#else
                return false;
#endif
            }
        }

        internal static bool IsPlayGamesAccount(string account) => account != null &&
            account.StartsWith(AccountPrefix, StringComparison.Ordinal);

        internal static bool Connected
        {
            get
            {
#if UNITY_ANDROID && TREN_PLAY_GAMES
                if (string.IsNullOrEmpty(connectionId) || !Available || AuthManager.Instance == null) return false;
                var platform = PlayGamesPlatform.Instance;
                return platform.IsAuthenticated() && platform.GetUserId() == connectionId &&
                    StorageAccount(connectionId) == AuthManager.Instance.LoggedInEmail;
#else
                return false;
#endif
            }
        }

        internal static string StorageAccount(string playerId)
        {
            if (string.IsNullOrEmpty(playerId)) return null;
            using (var sha = SHA256.Create())
                return AccountPrefix + BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(playerId)))
                    .Replace("-", string.Empty).ToLowerInvariant();
        }

        internal static void AuthenticateExisting()
        {
            if (!Available || !IsPlayGamesAccount(AuthManager.Instance?.LoggedInEmail)) return;
            Authenticate(false, success => { if (success && Connected) SubmitPending(); });
        }

        private static void Authenticate(bool manual, Action<bool> completed)
        {
#if UNITY_ANDROID && TREN_PLAY_GAMES
            if (!Available || authenticating)
            {
                completed(false);
                return;
            }
            var platform = PlayGamesPlatform.Instance;
            if (platform.IsAuthenticated())
            {
                connectionId = platform.GetUserId();
                completed(!string.IsNullOrEmpty(connectionId));
                return;
            }

            authenticating = true;
            void Result(SignInStatus status)
            {
                authenticating = false;
                connectionId = status == SignInStatus.Success ? platform.GetUserId() : null;
                completed(!string.IsNullOrEmpty(connectionId));
            }
            if (manual) platform.ManuallyAuthenticate(Result);
            else platform.Authenticate(Result);
#else
            completed(false);
#endif
        }

        internal static void Sync(Func<bool> stillVisible, Action<string> status, Action<Choice> choose, Action finished)
        {
            if (!Available)
            {
                status(Unavailable);
                return;
            }
            string previous = AuthManager.Instance.LoggedInEmail;
            bool StillSameScreen() => stillVisible() && AuthManager.Instance != null &&
                string.Equals(previous, AuthManager.Instance.LoggedInEmail, StringComparison.Ordinal);

            Authenticate(true, ok =>
            {
                if (!StillSameScreen()) return;
                if (!ok)
                {
                    status("Google Play Games bağlantısı kurulamadı. Tekrar deneyebilirsin.");
                    return;
                }

                string online = StorageAccount(connectionId);
                string localAccount = !IsPlayGamesAccount(previous) && !PlayerPrefs.HasKey(online + "_ProfileInitialized")
                    ? (string.IsNullOrEmpty(previous) ? Guest : previous) : online;
                var device = ProgressSnapshot.Read(localAccount);
                bool CanApply() => StillSameScreen() && online == StorageAccount(connectionId);
                void Finish(ProgressSnapshot snapshot)
                {
                    if (!CanApply()) return;
                    var old = ProgressSnapshot.Read(online);
                    if (old.HasProgress && old.ToJson() != snapshot.ToJson()) old.Archive(online);
                    snapshot.Install(online);
                    PlayerPrefs.SetInt(online + "_ProfileInitialized", 1);
                    AuthManager.Instance.ActivatePlayGamesProfile(online);
                    SubmitPending();
                    finished();
                }

                ReadSlot(online, (slot, error) =>
                {
                    if (!CanApply()) return;
                    if (slot == null)
                    {
                        status(error);
                        return;
                    }

                    void UploadDevice()
                    {
                        if (!CanApply()) return;
                        string current = ProgressSnapshot.Read(localAccount).ToJson();
                        // Reopen right before writing so a newer cloud revision is never ignored.
                        ReadSlot(online, (latest, readError) =>
                        {
                            if (!CanApply()) return;
                            if (latest == null || latest.Json != slot.Json)
                            {
                                status(readError ?? "Bulut kaydı güncellendi. İki kaydı yeniden karşılaştır.");
                                return;
                            }
                            if (!ProgressSnapshot.TryParse(current, out var outgoing))
                            {
                                status("Cihaz kaydı doğrulanamadı.");
                                return;
                            }
                            latest.Save(current, saved =>
                            {
                                if (!CanApply()) return;
                                if (saved) Finish(outgoing);
                                else status("Bulut kaydedilemedi. Cihazdaki ilerlemen duruyor.");
                            });
                        });
                    }

                    if (string.IsNullOrEmpty(slot.Json))
                    {
                        UploadDevice();
                        return;
                    }
                    if (!ProgressSnapshot.TryParse(slot.Json, out var cloud))
                    {
                        status("Bulut kaydı okunamadı. Cihaz kaydın korundu.");
                        return;
                    }

                    if (!device.HasProgress || device.ToJson() == cloud.ToJson())
                        Finish(cloud);
                    else
                        choose(new Choice(device, cloud, () => Finish(cloud), UploadDevice));
                });
            });
        }

        private static void ReadSlot(string account, Action<Slot, string> completed)
        {
#if UNITY_ANDROID && TREN_PLAY_GAMES
            var client = PlayGamesPlatform.Instance.SavedGame;
            bool returned = false;
            void Finish(Slot slot, string error)
            {
                if (returned) return;
                returned = true;
                completed(slot, error);
            }

            client.OpenWithManualConflictResolution(SlotName, DataSource.ReadNetworkOnly, true,
                (resolver, existing, existingBytes, incoming, incomingBytes) =>
                {
                    if (StorageAccount(connectionId) != account) return;
                    if (existingBytes != null && incomingBytes != null && existingBytes.SequenceEqual(incomingBytes))
                        resolver.ChooseMetadata(existing);
                    else
                        Finish(null, "Google Play’de iki bulut sürümü çakıştı. Kayıtlar değişmeden eşitleme durduruldu.");
                },
                (result, metadata) =>
                {
                    if (StorageAccount(connectionId) != account) return;
                    if (result != SavedGameRequestStatus.Success || metadata == null)
                    {
                        Finish(null, "Bulut kaydı açılamadı. Bağlantını kontrol et.");
                        return;
                    }

                    client.ReadBinaryData(metadata, (readResult, bytes) =>
                    {
                        if (StorageAccount(connectionId) != account) return;
                        if (readResult != SavedGameRequestStatus.Success)
                        {
                            Finish(null, "Bulut kaydı indirilemedi.");
                            return;
                        }
                        Finish(new Slot
                        {
                            Json = bytes == null || bytes.Length == 0 ? null : Encoding.UTF8.GetString(bytes),
                            Save = (json, callback) => client.CommitUpdate(metadata, new SavedGameMetadataUpdate.Builder()
                                .WithUpdatedDescription("TrEnMemoryGame · " + DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm 'UTC'"))
                                .Build(), Encoding.UTF8.GetBytes(json),
                                (commit, updated) => callback(commit == SavedGameRequestStatus.Success))
                        }, null);
                    });
                });
#else
            completed(null, Unavailable);
#endif
        }

        internal static string LeaderboardId(int cards)
        {
            if (boardIds == null)
            {
                var resource = Resources.Load<TextAsset>("PlayGamesLeaderboards");
                boardIds = resource != null ? JsonUtility.FromJson<BoardIds>(resource.text) : new BoardIds();
            }
            switch (cards)
            {
                case 12: return boardIds?.cards12;
                case 16: return boardIds?.cards16;
                case 20: return boardIds?.cards20;
                default: return null;
            }
        }

        private static string PendingKey(string account, int cards) =>
            AuthManager.GetAccountPrefKeyFromEmail(account, "PendingOnlineScore_" + cards);

        internal static void QueueScore(string account, int cards, int score)
        {
            if (!IsPlayGamesAccount(account) || !Connected || AuthManager.Instance.LoggedInEmail != account ||
                score <= 0 || string.IsNullOrEmpty(LeaderboardId(cards))) return;
            string key = PendingKey(account, cards);
            if (score <= PlayerPrefs.GetInt(key)) return;
            PlayerPrefs.SetInt(key, score);
            PlayerPrefs.Save();
            SubmitPending();
        }

        private static void SubmitPending(int start = 0)
        {
#if UNITY_ANDROID && TREN_PLAY_GAMES
            if (submitting || !Connected) return;
            int[] counts = { 12, 16, 20 };
            string account = AuthManager.Instance.LoggedInEmail;
            for (int i = start; i < counts.Length; i++)
            {
                string boardId = LeaderboardId(counts[i]);
                string key = PendingKey(account, counts[i]);
                int score = PlayerPrefs.GetInt(key);
                if (score <= 0 || string.IsNullOrEmpty(boardId)) continue;
                int next = i + 1;
                submitting = true;
                PlayGamesPlatform.Instance.ReportScore(score, boardId, ok =>
                {
                    submitting = false;
                    if (ok && PlayerPrefs.GetInt(key) == score)
                    {
                        PlayerPrefs.DeleteKey(key);
                        PlayerPrefs.Save();
                    }
                    if (Connected && AuthManager.Instance.LoggedInEmail == account) SubmitPending(next);
                });
                return;
            }
#endif
        }

        internal static void ShowLeaderboard(int cards, Action<string> feedback)
        {
#if UNITY_ANDROID && TREN_PLAY_GAMES
            if (!Available)
            {
                feedback(Unavailable);
                return;
            }
            if (!Connected)
            {
                feedback("Çevrimiçi sıralama için Ayarlar’dan Google Play Games hesabını bağla.");
                return;
            }
            string boardId = LeaderboardId(cards);
            if (string.IsNullOrEmpty(boardId))
            {
                feedback("Bu tahta için çevrimiçi sıralama yapılandırılmadı.");
                return;
            }
            SubmitPending();
            PlayGamesPlatform.Instance.ShowLeaderboardUI(boardId, status =>
            {
                if (status != UIStatus.Valid && status != UIStatus.UserClosedUI)
                    feedback("Çevrimiçi sıralama açılamadı. Bağlantını kontrol et.");
            });
#else
            feedback(Unavailable);
#endif
        }
    }
}

