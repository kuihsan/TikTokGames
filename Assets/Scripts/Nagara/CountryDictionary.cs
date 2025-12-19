using System.Collections.Generic;
using UnityEngine;

public class CountryDictionary : MonoBehaviour
{
    public static List<string> country = new List<string>();
    private string CountryFilePath => System.IO.Path.Combine(Application.persistentDataPath, "country-text.txt");

    void Awake()
    {
        if (!System.IO.File.Exists(CountryFilePath))
        {
            // First run → copy default from Resources
            TextAsset defaultTxt = Resources.Load<TextAsset>("country-text");
            System.IO.File.WriteAllText(CountryFilePath, defaultTxt.text);
        }

        LoadCountries();
    }

    void LoadCountries()
    {
        string[] lines = System.IO.File.ReadAllLines(CountryFilePath);

        country.Clear();

        foreach (string line in lines)
        {
            string word = line.Trim().ToLower();
            if (!string.IsNullOrWhiteSpace(word))
                country.Add(word);
        }

        Debug.Log($"Countries Loaded From External File. Start with: {country[0]}");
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