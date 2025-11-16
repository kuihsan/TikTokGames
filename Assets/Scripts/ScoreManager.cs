// ScoreManager.cs
using System.Collections.Generic;
using UnityEngine;

public class ScoreManager : MonoBehaviour
{
    private Dictionary<string, int> scores = new Dictionary<string, int>();

    public void AddScore(string username, int amount = 1)
    {
        if (scores.ContainsKey(username)) scores[username] += amount;
        else scores[username] = amount;
    }

    public int GetScore(string username)
    {
        if (scores.ContainsKey(username)) return scores[username];
        return 0;
    }

    public KeyValuePair<string, int> GetTopPlayer()
    {
        string topUser = null;
        int topScore = -1;
        foreach (var kv in scores)
        {
            if (kv.Value > topScore)
            {
                topScore = kv.Value;
                topUser = kv.Key;
            }
        }
        return new KeyValuePair<string, int>(topUser ?? "", topScore);
    }

    public Dictionary<string, int> GetAllScores()
    {
        return new Dictionary<string, int>(scores);
    }
}
