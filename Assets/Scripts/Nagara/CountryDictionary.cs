using System.Collections.Generic;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;

public class CountryDictionary : MonoBehaviour
{
    public static List<string> country = new List<string>();

    void Awake()
    {
        TextAsset txt = Resources.Load<TextAsset>("country-text");
        string[] lines = txt.text.Split('\n');

        country.Clear();

        foreach (string line in lines)
        {
            string word = line.Trim().ToLower();
            if (!string.IsNullOrWhiteSpace(word))
                country.Add(word);
        }
        Debug.Log($"All Country Loaded. Start with {country[0]}");
    }

    // -----------------------------------------------------
    // Return all countries that start with the given letters
    // Example: GetRiddle("s")  → Spain, Sweden, Singapore
    //          GetRiddle("ma") → Malaysia, Madagascar
    // -----------------------------------------------------
    public List<string> GetStartCountry(string letter)
    {
        string prefix = letter.ToLower();
        List<string> result = new List<string>();

        foreach (string c in country)
        {
            if (c.StartsWith(prefix))
                result.Add(c);
        }

        return result;
    }


    public List<string> GetEndCountry(string letter)
    {
        string prefix = letter.ToLower();
        List<string> result = new List<string>();

        foreach (string c in country)
        {
            if (c.EndsWith(prefix))
                result.Add(c);
        }

        return result;
    }
}