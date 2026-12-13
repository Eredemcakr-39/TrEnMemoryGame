using System;
using System.Collections;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using Unity.Notifications.Android;
#endif

namespace TrEnMemoryGame
{
    public sealed class PracticeReminders : MonoBehaviour
    {
        private const string Preference = "PracticeRemindersEnabled";
#if UNITY_ANDROID && !UNITY_EDITOR
        private const string Channel = "practice_reminder";
        private const int NotificationId = 30417;
#endif
        private static PracticeReminders instance;
        private bool requesting;

        internal static bool Supported => Application.platform == RuntimePlatform.Android;
        internal static bool Enabled => Supported && PlayerPrefs.GetInt(Preference) == 1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Create()
        {
            if (!Supported) return;
            instance = new GameObject(nameof(PracticeReminders)).AddComponent<PracticeReminders>();
            DontDestroyOnLoad(instance.gameObject);
        }

        internal static void SetEnabled(bool enabled, Action<string> complete)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (instance == null || instance.requesting) return;
            if (!enabled)
            {
                instance.Store(false);
                AndroidNotificationCenter.CancelNotification(NotificationId);
                complete("Pratik hatırlatıcısı kapatıldı.");
                return;
            }
            instance.StartCoroutine(instance.Request(complete));
#else
            complete("Pratik bildirimleri Android telefonda kullanılabilir.");
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private IEnumerator Request(Action<string> complete)
        {
            requesting = true;
            var request = new PermissionRequest();
            while (request.Status == PermissionStatus.RequestPending) yield return null;
            requesting = false;

            if (request.Status != PermissionStatus.Allowed || !Schedule())
            {
                Store(false);
                complete("Bildirim kapalı. Telefonun uygulama ayarlarından bildirim iznini kontrol et.");
                yield break;
            }

            Store(true);
            complete("Bir sonraki pratik hatırlatıcısı saat 19.00 civarına planlandı.");
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && Enabled && !requesting && !Schedule()) Store(false);
        }

        private static bool Schedule()
        {
            if (AndroidNotificationCenter.UserPermissionToPost != PermissionStatus.Allowed) return false;
            try
            {
                AndroidNotificationCenter.RegisterNotificationChannel(new AndroidNotificationChannel
                {
                    Id = Channel,
                    Name = "Kelime pratiği",
                    Description = "İsteğe bağlı kelime eşleştirme hatırlatıcıları",
                    Importance = Importance.Default,
                    EnableVibration = false
                });
                DateTime now = DateTime.Now;
                DateTime next = now.Date.AddHours(19);
                if (next <= now.AddMinutes(10)) next = next.AddDays(1);
                var notification = new AndroidNotification
                {
                    Title = "Kısa bir kelime turu?",
                    Text = "Denizde bir eşleştirme turuyla kelimelerini hatırla.",
                    FireTime = next,
                    ShowInForeground = false
                };
                AndroidNotificationCenter.CancelNotification(NotificationId);
                AndroidNotificationCenter.SendNotificationWithExplicitID(notification, Channel, NotificationId);
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Pratik bildirimi planlanamadı. " + exception.GetType().Name);
                return false;
            }
        }

        private void Store(bool enabled)
        {
            PlayerPrefs.SetInt(Preference, enabled ? 1 : 0);
            PlayerPrefs.Save();
        }
#endif
    }
}

