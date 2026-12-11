using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "NewLevelData", menuName = "ScriptableObjects/LevelData", order = 1)]
public class LevelData : ScriptableObject
{
    [System.Serializable]
    public class WordPair
    {
        public string turkishWord;
        public string englishWord;
        public string frenchWord;
        public string germanWord;
        public string spanishWord;
        public string level;
    }

    // Kelime listemiz burada tutulacak
    public List<WordPair> wordPairs;
}