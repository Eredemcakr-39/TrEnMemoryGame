using System;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

public static class PlayGamesProjectSetup
{
    private const string Symbol = "TREN_PLAY_GAMES";
    private const string Output = "Assets/Resources/PlayGamesLeaderboards.json";
    private static readonly string[] BoardNames = { "leaderboard_tren_3x4", "leaderboard_tren_4x4", "leaderboard_tren_4x5" };

    [Serializable]
    private sealed class BoardIds
    {
        public string cards12;
        public string cards16;
        public string cards20;
    }

    [MenuItem("Tools/TrEnMemoryGame/Play Games Sıralama Kaynaklarını Kur")]
    public static void Open()
    {
        if (!EditorUtility.DisplayDialog("Play Games kurulumu",
                "Google Play Games eklentisini içe aktar ve Window › Google Play Games › Setup › Android Setup bölümünde Play Console kaynaklarını yükle. Ardından aynı XML dosyasını burada seç.", "XML seç", "Vazgeç")) return;
        try
        {
            if (!HasConfiguredSdk())
                throw new InvalidOperationException("Play Games eklentisi veya Android Setup yapılandırması henüz hazır değil.");
            string file = EditorUtility.OpenFilePanel("Play Console Android kaynak XML", "", "xml");
            if (string.IsNullOrEmpty(file)) return;
            string json = JsonUtility.ToJson(Parse(file), true);
            Directory.CreateDirectory(Path.GetDirectoryName(Output));
            File.WriteAllText(Output, json);
            AssetDatabase.ImportAsset(Output);
            var symbols = PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Android)
                .Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
            if (!symbols.Contains(Symbol))
                PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.Android, string.Join(";", symbols.Append(Symbol)));
            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog("Play Games", "Üç çevrimiçi tablo kaydedildi. Gerçek bağlantıyı Play Console testçi hesabıyla Android cihazda dene.", "Tamam");
        }
        catch (Exception exception)
        {
            EditorUtility.DisplayDialog("Play Games kurulumu tamamlanamadı", exception.Message, "Tamam");
        }
    }

    private static bool HasConfiguredSdk()
    {
        var settings = AppDomain.CurrentDomain.GetAssemblies()
            .Select(assembly => assembly.GetType("GooglePlayGames.PlayGamesSettings"))
            .FirstOrDefault(type => type != null);
        object instance = settings?.GetMethod("LoadInstance")?.Invoke(null, null);
        if (instance == null) return false;
        return settings.GetProperty("AppId")?.GetValue(instance) is string app && !string.IsNullOrWhiteSpace(app);
    }

    private static BoardIds Parse(string path)
    {
        using var reader = XmlReader.Create(path, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 2000000 });
        var xml = XDocument.Load(reader);
        string[] ids = BoardNames.Select(name => ReadId(xml, name)).ToArray();
        if (ids.Distinct(StringComparer.Ordinal).Count() != ids.Length)
            throw new InvalidOperationException("Üç farklı liderlik tablosu gerekli.");
        return new BoardIds { cards12 = ids[0], cards16 = ids[1], cards20 = ids[2] };
    }

    private static string ReadId(XDocument xml, string name)
    {
        string id = xml.Root?.Elements("string").FirstOrDefault(element => (string)element.Attribute("name") == name)
            ?.Value.Trim();
        if (string.IsNullOrEmpty(id))
            throw new InvalidOperationException("XML dosyasında bulunamadı: " + name);
        return id;
    }
}

