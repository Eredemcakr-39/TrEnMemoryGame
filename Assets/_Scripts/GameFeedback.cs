using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

internal static class GameFeedback
{
    private const string SoundKey = "SoundEffectsEnabled";
    private const string MusicKey = "BackgroundMusicEnabled";
    private const string EffectsLevelKey = "SoundEffectsLevel";
    private const string MusicLevelKey = "BackgroundMusicLevel";
    private const float EffectsMix = .64f;
    private const float MusicMix = .235f;
    private const string VibrationKey = "VibrationEnabled";

    internal enum Sound
    {
        CardFlip, Match, GoldReward, CardDeal, Mismatch,
        Purchase, Denied, Activate, Win, Lose, TimerTick, ChestLatch, LoadingWater,
        OctopusRise, OctopusPickup, OctopusDeposit, GameWin, Combo, CardPlace
    }

    private static readonly AudioClip[] clips = new AudioClip[Enum.GetValues(typeof(Sound)).Length];
    private static AudioSource effects;
    private static AudioSource music;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        SceneManager.sceneLoaded -= PrepareScene;
        Array.Clear(clips, 0, clips.Length);
        effects = null;
        music = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        var audio = new GameObject("Game Audio");
        UnityEngine.Object.DontDestroyOnLoad(audio);
        effects = CreateSource(audio.transform, "Sound Effects", EffectsMix * EffectsLevel);
        music = CreateSource(audio.transform, "Background Music", MusicMix * MusicLevel);
        music.loop = true;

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

    private static void UseTrack(string name)
    {
        if (music == null || music.clip != null && music.clip.name == name) return;

        music.Stop();
        music.clip = Resources.Load<AudioClip>("Sounds/" + name);
        ApplyMusicPreference();
    }

    internal static bool SoundEnabled
    {
        get => PlayerPrefs.GetInt(SoundKey, 1) == 1;
        set
        {
            SaveToggle(SoundKey, EffectsLevelKey, value);
            ApplyEffectsPreference();
        }
    }

    internal static bool MusicEnabled
    {
        get => PlayerPrefs.GetInt(MusicKey, 1) == 1;
        set
        {
            SaveToggle(MusicKey, MusicLevelKey, value);
            ApplyMusicPreference();
        }
    }

    internal static float MusicLevel => MusicEnabled ? ReadLevel(MusicLevelKey) : 0f;
    internal static float EffectsLevel => SoundEnabled ? ReadLevel(EffectsLevelKey) : 0f;

    internal static void SetMusicLevel(float level)
    {
        SetLevel(MusicKey, MusicLevelKey, level);
        ApplyMusicPreference();
    }

    internal static void SetEffectsLevel(float level)
    {
        SetLevel(SoundKey, EffectsLevelKey, level);
        ApplyEffectsPreference();
    }

    private static void ApplyEffectsPreference()
    {
        if (effects == null) return;
        effects.volume = EffectsMix * EffectsLevel;
        if (EffectsLevel <= 0f) effects.Stop();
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

    internal static void Play(Sound sound, bool vibrate = false, float volumeScale = 1f)
    {
        AudioClip clip = clips[(int)sound];
        if (SoundEnabled && effects != null && clip != null)
            effects.PlayOneShot(clip, volumeScale);

        if (vibrate && VibrationEnabled && Application.isMobilePlatform)
            Handheld.Vibrate();
    }

    internal static void ButtonHaptic()
    {
        if (!VibrationEnabled || !Application.isMobilePlatform) return;
#if UNITY_ANDROID && !UNITY_EDITOR
        using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
        using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
        {
            activity?.Call("runOnUiThread", new AndroidJavaRunnable(PerformAndroidTap));
        }
#else
        Handheld.Vibrate();
#endif
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    private static void PerformAndroidTap()
    {
        using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
        using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
        using (var window = activity?.Call<AndroidJavaObject>("getWindow"))
        using (var view = window?.Call<AndroidJavaObject>("getDecorView"))
        using (var constants = new AndroidJavaClass("android.view.HapticFeedbackConstants"))
        {
            view?.Call<bool>("performHapticFeedback", constants.GetStatic<int>("KEYBOARD_TAP"));
        }
    }
#endif

    private static void SetPreference(string key, bool enabled)
    {
        PlayerPrefs.SetInt(key, enabled ? 1 : 0);
        PlayerPrefs.Save();
    }
}