using UnityEngine;
using System.Collections.Generic;

public class MalayDictionary : MonoBehaviour
{
    // List for grabbing random words easily
    public static List<string> Words = new List<string>();

    // Dictionary to link words to their definitions
    public static Dictionary<string, string> WordDefinitions = new Dictionary<string, string>();

    void Awake()
    {
        // Make sure your new CSV file is named "malay-dictionary" (no .csv extension here) 
        // and is placed in a "Resources" folder in Unity.
        TextAsset txt = Resources.Load<TextAsset>("malay-dictionary");

        if (txt == null)
        {
            Debug.LogError("Could not find dictionary file in Resources.");
            return;
        }

        string[] lines = txt.text.Split('\n');

        Words.Clear();
        WordDefinitions.Clear();

        foreach (string line in lines)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;

            // Split into a maximum of 2 parts to avoid breaking if the definition has commas
            string[] parts = line.Split(new char[] { ',' }, 2);

            if (parts.Length == 2)
            {
                string word = parts[0].Trim().ToLower();
                string definition = parts[1].Trim();

                // Wordle uses 5-letter words. We also ensure we don't add duplicates.
                if (word.Length == 5 && !WordDefinitions.ContainsKey(word))
                {
                    Words.Add(word);
                    WordDefinitions.Add(word, definition);
                }
            }
        }
    }

    public static string GetRandomWord()
    {
        if (Words.Count == 0) return string.Empty;
        return Words[Random.Range(0, Words.Count)];
    }

    // New helper method to fetch definitions
    public static string GetDefinition(string word)
    {
        if (WordDefinitions.TryGetValue(word.ToLower(), out string def))
            return def;

        return "Tiada makna dijumpai."; // "No definition found" in Malay
    }
}