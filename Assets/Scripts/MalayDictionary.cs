using UnityEngine;
using System.Collections.Generic;

public class MalayDictionary : MonoBehaviour
{
    public static List<string> Words = new List<string>();

    void Awake()
    {
        TextAsset txt = Resources.Load<TextAsset>("malay-text");
        string[] lines = txt.text.Split('\n');

        Words.Clear();

        foreach (string line in lines)
        {
            string word = line.Trim().ToLower();
            if (word.Length == 5)      // Wordle uses 5-letter words
                Words.Add(word);
        }
    }

    public static string GetRandomWord()
    {
        return Words[Random.Range(0, Words.Count)];
    }
}
