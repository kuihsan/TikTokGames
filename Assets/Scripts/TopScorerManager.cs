using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TopScorerManager : MonoBehaviour
{
    public static TopScorerManager Instance;
    public ScoreScroller ScoreScroller;
    // UI to display list of champions
    public TextMeshProUGUI topScorerText;
    public int lineCount = 0;
    // Store champions of every completed game
    private List<(string name, int score)> gameWinners = new();

    private void Awake()
    {
        Instance = this;
    }

    // Call this when a Sudoku game ends
    public void RegisterGameWinner()
    {
        var top = LeaderboardManager.Instance.GetTopPlayers(1);

        if (top.Count == 0)
            return;

        var winner = top[0];
        gameWinners.Add((winner.name, winner.score));

        UpdateDisplay();
    }

    // Show all-time winners
    private void UpdateDisplay()
    {
        if (topScorerText == null)
            return;

        // Sort by highest score ever
        var ranked = gameWinners
            .OrderByDescending(w => w.score)
            .ToList();

        string text = "";

        for (int i = 0; i < ranked.Count; i++)
        {
            text += $"{i + 1}. {ranked[i].name} — {ranked[i].score} pts\n";
        }

        topScorerText.text = text;
        lineCount = topScorerText.textInfo.lineCount;
        if (lineCount > 5)
        {
            ScoreScroller.RefreshAndScroll();
        }

    }

    // Optional: clear history when app resets
    public void ResetGameWinners()
    {
        gameWinners.Clear();
        UpdateDisplay();
    }
}
