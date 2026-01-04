using System.Collections.Generic;
using UnityEngine;

public class CountryDictionary : MonoBehaviour
{
    public static readonly List<string> country = new List<string>();

    void Awake()
    {
        if (country.Count > 0)
            return;

        TextAsset txt = Resources.Load<TextAsset>("country-text");
        if (txt == null)
        {
            Debug.LogError("country-text not found in Resources.");
            return;
        }

        string[] lines = txt.text.Split(
            new[] { '\n', '\r' },
            System.StringSplitOptions.RemoveEmptyEntries
        );

        foreach (string line in lines)
        {
            string word = line.Trim().ToLower();
            if (!string.IsNullOrWhiteSpace(word))
                country.Add(word);
        }

        Debug.Log($"All Countries Loaded. Start with {country[0]}");
    }

    // Countries that start with given letters
    public List<string> GetStartCountry(string letters)
    {
        string prefix = letters.ToLower();
        List<string> result = new List<string>();

        foreach (string c in country)
        {
            if (c.StartsWith(prefix))
                result.Add(c);
        }
        return result;
    }

    // Countries that end with given letters
    public List<string> GetEndCountry(string letters)
    {
        string suffix = letters.ToLower();
        List<string> result = new List<string>();

        foreach (string c in country)
        {
            if (c.EndsWith(suffix))
                result.Add(c);
        }
        return result;
    }
}
