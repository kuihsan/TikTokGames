using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

public class LeaderboardManager : MonoBehaviour
{
    public static LeaderboardManager Instance;
    public TextMeshProUGUI leaderboardText;

    // Tracks scores: username → score
    private Dictionary<string, int> scores = new Dictionary<string, int>();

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

        string text = "LEADERBOARD\n\n";

        int rank = 1;
        foreach (var entry in ranked)
        {
            text += $"{rank}. {entry.Key} — {entry.Value} pts\n";
            rank++;
        }

        leaderboardText.text = text;
    }

    // Optional: get current winner
    public string GetLeader()
    {
        if (scores.Count == 0) return "";
        return scores.OrderByDescending(x => x.Value).First().Key;
    }
}
