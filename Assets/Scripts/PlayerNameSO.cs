using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "TopScores", menuName = "Sudoku/TopScores")]
public class TopScoresSO : ScriptableObject
{
    public List<PlayerScore> topScores = new List<PlayerScore>();

    // Add a new score and keep top 10 sorted
    public void AddScore(string playerName, int score)
    {
        // Check if player already exists
        PlayerScore existing = topScores.Find(p => p.playerName == playerName);
        if (existing != null)
        {
            existing.score += score;
        }
        else
        {
            topScores.Add(new PlayerScore(playerName, score));
        }

        // Sort descending
        topScores.Sort((a, b) => b.score.CompareTo(a.score));

        // Keep top 10 only
        if (topScores.Count > 10)
            topScores.RemoveRange(10, topScores.Count - 10);
    }

    public void ResetScores()
    {
        topScores.Clear();
    }
}
