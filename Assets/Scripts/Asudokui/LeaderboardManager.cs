using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

public class LeaderboardManager : MonoBehaviour
{
    public static LeaderboardManager Instance;
    public TextMeshProUGUI leaderboardText;

    // Tracks scores: username → score
    private Dictionary<string, int> scores = new();

    void Awake()
    {
        Instance = this;
    }

    // Add score to player
    public void AddScore(string username, int amount)
    {
        if (!scores.ContainsKey(username))
            scores[username] = 0;

        scores[username] += amount;

        UpdateDisplay();
    }

    // Display sorted leaderboard
    private void UpdateDisplay()
    {
        var ranked = scores
            .OrderByDescending(s => s.Value)
            .Take(10); // show top 10

        string text = "";

        int rank = 1;
        foreach (var entry in ranked)
        {
            text += $"{rank}. {entry.Key} — {entry.Value} pts\n";
            rank++;
        }

        leaderboardText.text = text;
    }

    public List<(string name, int score)> GetTopPlayers(int count)
    {
        var list = new List<(string, int)>();

        foreach (var kv in scores)
            list.Add((kv.Key, kv.Value));

        list.Sort((a, b) => b.Item2.CompareTo(a.Item2)); // highest first

        if (list.Count > count)
            return list.GetRange(0, count);

        return list;
    }

    public void ResetLeaderboard()
    {
        scores.Clear();
    }
}
