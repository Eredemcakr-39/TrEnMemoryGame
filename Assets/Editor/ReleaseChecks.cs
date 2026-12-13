using System;
using System.IO;
using System.Linq;
using TrEnMemoryGame.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class ReleaseChecks
{
    private const string MenuScene = "Assets/Scenes/MenuScene.unity";
    private const string GameScene = "Assets/Scenes/GameScene.unity";

    [MenuItem("Tools/TrEnMemoryGame/Yayın Kontrolleri")]
    public static void Run()
    {
        string[] scenePaths = EditorBuildSettings.scenes.Where(scene => scene.enabled)
            .Select(scene => scene.path).ToArray();
        Require(scenePaths.SequenceEqual(new[] { MenuScene, GameScene }), "Menü ve Oyun derleme sırası bozuk.");
        Require(PlayerSettings.defaultInterfaceOrientation == UIOrientation.Portrait &&
            !PlayerSettings.allowedAutorotateToLandscapeLeft &&
            !PlayerSettings.allowedAutorotateToLandscapeRight &&
            !PlayerSettings.allowedAutorotateToPortraitUpsideDown, "Ekran yönü dikey olarak kilitli değil.");
        Require((PlayerSettings.Android.targetArchitectures & AndroidArchitecture.ARM64) != 0 &&
            PlayerSettings.GetScriptingBackend(BuildTargetGroup.Android) == ScriptingImplementation.IL2CPP,
            "Android oyuncu ayarlarında ARM64 veya IL2CPP eksik.");

        Inspect(MenuScene, scene =>
        {
            var menu = Find<MainMenuUIManager>(scene);
            Require(menu != null && menu.startGameButton != null && menu.storePearlPanel != null,
                "Oyun hazırlığı veya inci mağazası bağlantısı eksik.");
            Require(Find<PortraitSafeArea>(scene) != null && Find<AudioLevelControls>(scene) != null,
                "Menü güvenli alanı veya ses kontrolü eksik.");
        });
        Inspect(GameScene, scene =>
        {
            var game = Find<GameManager>(scene);
            Require(game != null && game.timerText != null && Find<IntroTutorialView>(scene) != null,
                "Takip eden oyun ve demo bağlantıları eksik.");
            var pause = Find<GamePauseView>(scene);
            Require(pause != null && pause.pauseButton != null && pause.GetComponentsInChildren<Slider>(true).Length == 2,
                "Duraklatma menüsü veya ses kaydırıcıları eksik.");
            Require(Find<PortraitSafeArea>(scene) != null && Find<GameSummaryView>(scene) != null,
                "Oyun güvenli alanı veya özet bağlantısı eksik.");
        });

        const string embeddedPackage = "Packages/com.coplaydev.unity-mcp/package.json";
        Require(File.Exists(embeddedPackage), "Unity MCP paketi proje içinde bulunamadı.");
        Debug.Log("Yayın kontrolleri tamamlandı.");
    }

    private static void Inspect(string path, Action<Scene> check)
    {
        Scene scene = SceneManager.GetSceneByPath(path);
        bool opened = !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            foreach (var root in scene.GetRootGameObjects())
                foreach (var child in root.GetComponentsInChildren<Transform>(true))
                    Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject) == 0,
                        $"{path} içinde eksik bileşen: {child.name}");
            check(scene);
        }
        finally
        {
            if (opened) EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static T Find<T>(Scene scene) where T : Component => scene.GetRootGameObjects()
        .SelectMany(root => root.GetComponentsInChildren<T>(true)).FirstOrDefault();

    private static void Require(bool valid, string message)
    {
        if (!valid) throw new InvalidOperationException(message);
    }
}

