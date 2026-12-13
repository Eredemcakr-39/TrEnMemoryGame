using System;
using System.Runtime.InteropServices;
using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

internal static class GameFeedback
{
    private const string SoundKey = "SoundEffectsEnabled";
    private const string MusicKey = "BackgroundMusicEnabled";
    private const string EffectsLevelKey = "SoundEffectsLevel";
    private const string MusicLevelKey = "BackgroundMusicLevel";
    private const float EffectsMix = .68f;
    private const float MusicMix = .28f;
    private const string VibrationKey = "VibrationEnabled";
    private const string ReducedMotionKey = "ReducedMotion";
    private static Tween musicTransition;
    private static Tween musicDuckSequence;
    private static AudioSource previousMusic;
    internal static event Action AudioSettingsChanged;

    internal enum Sound
    {
        CardFlip, Match, GoldReward, CardDeal, Mismatch,
        Purchase, Denied, Activate, Win, Lose, TimerTick, ChestLatch, LoadingWater,
        OctopusRise, OctopusPickup, OctopusDeposit, GameWin, Combo, CardPlace, ButtonTap
    }

    internal enum HapticType
    {
        LightTap = 0,
        Selection = 1,
        MediumImpact = 2,
        Success = 3,
        Warning = 4,
        HeavyImpact = 5
    }

    private static readonly AudioClip[] clips = new AudioClip[Enum.GetValues(typeof(Sound)).Length];
    private static AudioSource effects;
    private static AudioSource pitchedEffects;
    private static AudioSource music;
    private static bool isDuckingForLoading;

#if UNITY_ANDROID && !UNITY_EDITOR
    private static bool androidHapticsInitialized;
    private static int androidSdkInt;
    private static AndroidJavaObject androidVibrator;
    private static AndroidJavaClass androidVibrationEffectClass;
    private static bool hasPredefinedEffect;
#endif

#if UNITY_IOS && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern void TrEnTriggerHaptic(int kind);
#endif

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        SceneManager.sceneLoaded -= PrepareScene;
        Array.Clear(clips, 0, clips.Length);
        musicTransition?.Kill();
        musicTransition = null;
        musicDuckSequence?.Kill();
        musicDuckSequence = null;
        isDuckingForLoading = false;
        previousMusic = null;
        AudioSettingsChanged = null;
        effects = null;
        pitchedEffects = null;
        music = null;
#if UNITY_ANDROID && !UNITY_EDITOR
        androidHapticsInitialized = false;
        androidSdkInt = 0;
        androidVibrator = null;
        androidVibrationEffectClass = null;
        hasPredefinedEffect = false;
#endif
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        var audio = new GameObject("Game Audio");
        UnityEngine.Object.DontDestroyOnLoad(audio);
        effects = CreateSource(audio.transform, "Sound Effects", EffectsMix * EffectsLevel);
        pitchedEffects = CreateSource(audio.transform, "Pitched Effects", EffectsMix * EffectsLevel);
        music = CreateSource(audio.transform, "Background Music", MusicMix * MusicLevel);
        music.loop = true;
        previousMusic = CreateSource(audio.transform, "Music Transition", 0f);
        previousMusic.loop = true;

        for (int index = 0; index < clips.Length; index++)
            clips[index] = Resources.Load<AudioClip>("Sounds/" + (Sound)index);

        SceneManager.sceneLoaded += PrepareScene;
    }

    private static AudioSource CreateSource(Transform root, string name, float volume)
    {
        var child = new GameObject(name);
        child.transform.SetParent(root, false);
        var source = child.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.volume = volume;
        return source;
    }

    private static void PrepareScene(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "MenuScene") UseTrack("OceanLoop");

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Button button in root.GetComponentsInChildren<Button>(true))
                UiButtonFeedback.Attach(button);
        }
    }

    internal static void UseGameMusic(string mode)
    {
        switch (mode)
        {
            case "TimeAttack": UseTrack("TimeAttackCurrent"); break;
            case "Competitive": UseTrack("CompetitiveReef"); break;
            default: UseTrack("ClassicDive"); break;
        }
    }

    internal static void DuckMusicForLoading(float loadingDuration)
    {
        if (music == null || music.clip == null || MusicLevel <= 0f) return;

        musicTransition?.Kill();
        musicTransition = null;
        musicDuckSequence?.Kill();

        float targetFull = MusicMix * MusicLevel;
        float ducked = targetFull * .22f;
        float hold = Mathf.Max(.5f, loadingDuration - 1.2f);
        isDuckingForLoading = true;
        music.volume = ducked;
        if (!music.isPlaying) music.Play();

        musicDuckSequence = DOTween.Sequence().SetUpdate(true)
            .AppendInterval(hold)
            .Append(DOTween.To(() => music.volume, v => music.volume = v, MusicMix * MusicLevel, 1.2f).SetEase(Ease.InOutSine))
            .OnComplete(() =>
            {
                isDuckingForLoading = false;
                musicDuckSequence = null;
            });
    }

    private static void UseTrack(string name)
    {
        if (music == null || music.clip != null && music.clip.name == name) return;

        var clip = Resources.Load<AudioClip>("Sounds/" + name);
        if (clip == null) return;
        musicTransition?.Kill();
        musicDuckSequence?.Kill();
        musicDuckSequence = null;
        isDuckingForLoading = false;

        if (MusicLevel <= 0f || !music.isPlaying)
        {
            previousMusic.Stop();
            music.clip = clip;
            ApplyMusicPreference();
            return;
        }

        previousMusic.Stop();
        (music, previousMusic) = (previousMusic, music);
        music.clip = clip;
        music.volume = 0f;
        music.Play();
        musicTransition = DOTween.Sequence().SetUpdate(true)
            .Join(music.DOFade(MusicMix * MusicLevel, .75f).SetEase(Ease.InOutSine))
            .Join(previousMusic.DOFade(0f, .75f).SetEase(Ease.InOutSine))
            .OnComplete(() =>
            {
                previousMusic.Stop();
                musicTransition = null;
            });
    }

    internal static bool SoundEnabled
    {
        get => PlayerPrefs.GetInt(SoundKey, 1) == 1;
        set
        {
            SaveToggle(SoundKey, EffectsLevelKey, value);
            ApplyEffectsPreference();
            AudioSettingsChanged?.Invoke();
        }
    }

    internal static bool MusicEnabled
    {
        get => PlayerPrefs.GetInt(MusicKey, 1) == 1;
        set
        {
            SaveToggle(MusicKey, MusicLevelKey, value);
            ApplyMusicPreference();
            AudioSettingsChanged?.Invoke();
        }
    }

    internal static float MusicLevel => MusicEnabled ? ReadLevel(MusicLevelKey) : 0f;
    internal static float EffectsLevel => SoundEnabled ? ReadLevel(EffectsLevelKey) : 0f;

    internal static void SetMusicLevel(float level)
    {
        SetLevel(MusicKey, MusicLevelKey, level);
        ApplyMusicPreference();
        AudioSettingsChanged?.Invoke();
    }

    internal static void SetEffectsLevel(float level)
    {
        SetLevel(SoundKey, EffectsLevelKey, level);
        ApplyEffectsPreference();
        AudioSettingsChanged?.Invoke();
    }

    private static void ApplyEffectsPreference()
    {
        float vol = EffectsMix * EffectsLevel;
        if (effects != null)
        {
            effects.volume = vol;
            if (EffectsLevel <= 0f) effects.Stop();
        }
        if (pitchedEffects != null)
        {
            pitchedEffects.volume = vol;
            if (EffectsLevel <= 0f) pitchedEffects.Stop();
        }
    }

    private static float ReadLevel(string key) => Mathf.Clamp01(PlayerPrefs.GetFloat(key, 1f));

    private static void SetLevel(string enabledKey, string levelKey, float level)
    {
        level = Mathf.Clamp01(level);
        PlayerPrefs.SetFloat(levelKey, level);
        PlayerPrefs.SetInt(enabledKey, level > 0f ? 1 : 0);
    }

    private static void SaveToggle(string enabledKey, string levelKey, bool enabled)
    {
        if (enabled && ReadLevel(levelKey) <= 0f) PlayerPrefs.SetFloat(levelKey, 1f);
        SetPreference(enabledKey, enabled);
    }

    internal static bool VibrationEnabled
    {
        get => PlayerPrefs.GetInt(VibrationKey, 1) == 1;
        set => SetPreference(VibrationKey, value);
    }

    private static void ApplyMusicPreference()
    {
        if (music == null || music.clip == null) return;
        musicTransition?.Kill();
        musicTransition = null;
        if (isDuckingForLoading)
        {
            musicDuckSequence?.Kill();
            musicDuckSequence = null;
            isDuckingForLoading = false;
        }
        if (previousMusic != null) previousMusic.Stop();
        music.volume = MusicMix * MusicLevel;
        if (MusicLevel > 0f)
        {
            if (!music.isPlaying) music.Play();
        }
        else
        {
            music.Stop();
        }
    }

    internal static bool ReducedMotion
    {
        get => PlayerPrefs.GetInt(ReducedMotionKey, 0) == 1;
        set => SetPreference(ReducedMotionKey, value);
    }

    private static float DefaultVolume(Sound sound)
    {
        switch (sound)
        {
            case Sound.ButtonTap: return .34f;
            case Sound.TimerTick: return .54f;
            case Sound.CardFlip: return .68f;
            case Sound.CardPlace: return .64f;
            case Sound.CardDeal: return .72f;
            case Sound.Mismatch: return .72f;
            case Sound.Denied: return .66f;
            case Sound.Match: return .84f;
            case Sound.Combo: return .88f;
            case Sound.LoadingWater: return .96f;
            case Sound.Purchase: return .72f;
            case Sound.GoldReward: return .76f;
            case Sound.Win: return .80f;
            case Sound.GameWin: return .86f;
            default: return .82f;
        }
    }

    internal static void Play(Sound sound, bool vibrate = false, float volumeScale = 1f)
    {
        AudioClip clip = clips[(int)sound];
        float finalScale = DefaultVolume(sound) * volumeScale;
        if (SoundEnabled && effects != null && clip != null)
            effects.PlayOneShot(clip, finalScale);

        if (vibrate) Haptic(sound == Sound.Match || sound == Sound.Combo || sound == Sound.GoldReward || sound == Sound.Win || sound == Sound.GameWin
            ? HapticType.Success
            : HapticType.LightTap);
    }

    internal static void PlayCombo(int comboSteps)
    {
        AudioClip clip = clips[(int)Sound.Combo];
        if (SoundEnabled && pitchedEffects != null && clip != null)
        {
            pitchedEffects.pitch = Mathf.Clamp(1f + comboSteps * .045f, 1f, 1.25f);
            float scale = DefaultVolume(Sound.Combo) * (1f + Mathf.Min(comboSteps, 4) * .05f);
            pitchedEffects.PlayOneShot(clip, scale);
        }
        Haptic(HapticType.Success);
    }

    internal static void ButtonHaptic() => Haptic(HapticType.LightTap);

    internal static void Haptic(HapticType type)
    {
        if (!VibrationEnabled || !Application.isMobilePlatform) return;
#if UNITY_ANDROID && !UNITY_EDITOR
        TriggerAndroidHaptic(type);
#elif UNITY_IOS && !UNITY_EDITOR
        try { TrEnTriggerHaptic((int)type); }
        catch { Handheld.Vibrate(); }
#endif
    }

    // Keeps Unity's Android manifest generator aware that VIBRATE permission is required.
    private static void EnsureAndroidVibratePermission()
    {
        if (false) Handheld.Vibrate();
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    private static void TriggerAndroidHaptic(HapticType type)
    {
        EnsureAndroidVibratePermission();
        try
        {
            InitAndroidVibrator();
            if (androidVibrator != null)
            {
                if (androidSdkInt >= 29 && hasPredefinedEffect)
                {
                    int effectId = type == HapticType.Selection ? 2 // EFFECT_TICK
                        : type == HapticType.HeavyImpact ? 5       // EFFECT_HEAVY_CLICK
                        : type == HapticType.Success ? 1           // EFFECT_DOUBLE_CLICK
                        : type == HapticType.Warning ? 5           // EFFECT_HEAVY_CLICK
                        : type == HapticType.MediumImpact ? 0      // EFFECT_CLICK
                        : 2;                                       // EFFECT_TICK (LightTap)
                    using (var effect = androidVibrationEffectClass.CallStatic<AndroidJavaObject>("createPredefined", effectId))
                    {
                        androidVibrator.Call("vibrate", effect);
                        return;
                    }
                }
                if (androidSdkInt >= 26 && androidVibrationEffectClass != null)
                {
                    if (type == HapticType.Success)
                    {
                        long[] timings = { 0L, 16L, 45L, 22L };
                        int[] amps = { 0, 75, 0, 120 };
                        using (var effect = androidVibrationEffectClass.CallStatic<AndroidJavaObject>("createWaveform", timings, amps, -1))
                        {
                            androidVibrator.Call("vibrate", effect);
                            return;
                        }
                    }
                    long ms = type == HapticType.Selection ? 8L
                        : type == HapticType.LightTap ? 12L
                        : type == HapticType.MediumImpact ? 20L
                        : type == HapticType.Warning ? 26L : 30L;
                    int amp = type == HapticType.Selection ? 40
                        : type == HapticType.LightTap ? 55
                        : type == HapticType.MediumImpact ? 120
                        : type == HapticType.Warning ? 105 : 160;
                    using (var effect = androidVibrationEffectClass.CallStatic<AndroidJavaObject>("createOneShot", ms, amp))
                    {
                        androidVibrator.Call("vibrate", effect);
                        return;
                    }
                }

                long legacyMs = type == HapticType.Selection ? 10L
                    : type == HapticType.LightTap ? 14L
                    : type == HapticType.MediumImpact ? 22L : 30L;
                androidVibrator.Call("vibrate", legacyMs);
                return;
            }
        }
        catch
        {
            // Fall through to View haptic feedback below.
        }

        try
        {
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            {
                int constantId = type == HapticType.Selection ? 4 : 3; // CLOCK_TICK : KEYBOARD_TAP
                activity?.Call("runOnUiThread", new AndroidJavaRunnable(() => PerformAndroidViewFeedback(constantId)));
            }
        }
        catch { }
    }

    private static void InitAndroidVibrator()
    {
        if (androidHapticsInitialized) return;
        androidHapticsInitialized = true;

        using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
            androidSdkInt = version.GetStatic<int>("SDK_INT");

        if (androidSdkInt >= 26)
        {
            androidVibrationEffectClass = new AndroidJavaClass("android.os.VibrationEffect");
            hasPredefinedEffect = androidSdkInt >= 29;
        }

        using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
        using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
        {
            if (activity == null) return;
            if (androidSdkInt >= 31)
            {
                using (var mgr = activity.Call<AndroidJavaObject>("getSystemService", "vibrator_manager"))
                {
                    if (mgr != null) androidVibrator = mgr.Call<AndroidJavaObject>("getDefaultVibrator");
                }
            }
            if (androidVibrator == null)
                androidVibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");

            if (androidVibrator != null && !androidVibrator.Call<bool>("hasVibrator"))
                androidVibrator = null;
        }
    }

    private static void PerformAndroidViewFeedback(int constantId)
    {
        using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
        using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
        using (var window = activity?.Call<AndroidJavaObject>("getWindow"))
        using (var view = window?.Call<AndroidJavaObject>("getDecorView"))
        {
            view?.Call<bool>("performHapticFeedback", constantId);
        }
    }
#endif

    private static void SetPreference(string key, bool enabled)
    {
        PlayerPrefs.SetInt(key, enabled ? 1 : 0);
        PlayerPrefs.Save();
    }
}
