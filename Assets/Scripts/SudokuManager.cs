// SudokuManager.cs
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;   // for WinnerDisplay text

public class SudokuManager : MonoBehaviour
{
    public GameObject cellPrefab;
    public Transform gridParent;
    public SudokuCell[,] cells = new SudokuCell[9, 9];
    public TMP_Text feedbackText;
    [SerializeField] private string userNames;
    [SerializeField] private string comment;

    // NEW: Winner display reference
    public TMP_Text winnerText;

    // NEW: Player scores
    private Dictionary<string, int> playerScores = new Dictionary<string, int>();

    // SAMPLE puzzle (0 = empty). Provide matching solution.
    int[,] puzzle = new int[9, 9] {
        {5,3,0, 0,7,0, 0,0,0},
        {6,0,0, 1,9,5, 0,0,0},
        {0,9,8, 0,0,0, 0,6,0},

        {8,0,0, 0,6,0, 0,0,3},
        {4,0,0, 8,0,3, 0,0,1},
        {7,0,0, 0,2,0, 0,0,6},

        {0,6,0, 0,0,0, 2,8,0},
        {0,0,0, 4,1,9, 0,0,5},
        {0,0,0, 0,8,0, 0,7,9}
    };

    // Full solution for checking (must match puzzle).
    int[,] solution = new int[9, 9] {
        {5,3,4, 6,7,8, 9,1,2},
        {6,7,2, 1,9,5, 3,4,8},
        {1,9,8, 3,4,2, 5,6,7},

        {8,5,9, 7,6,1, 4,2,3},
        {4,2,6, 8,5,3, 7,9,1},
        {7,1,3, 9,2,4, 8,5,6},

        {9,6,1, 5,3,7, 2,8,4},
        {2,8,7, 4,1,9, 6,3,5},
        {3,4,5, 2,8,6, 1,7,9}
    };

    void Start()
    {
        GenerateGrid();
        LoadPuzzle();
    }

    public void GenerateGrid()
    {
        for (int r = 0; r < 9; r++)
        {
            for (int c = 0; c < 9; c++)
            {
                var obj = Instantiate(cellPrefab, gridParent);
                var cell = obj.GetComponent<SudokuCell>();
                cell.row = r;
                cell.col = c;
                cells[r, c] = cell;
            }
        }
    }

    public void LoadPuzzle()
    {
        for (int r = 0; r < 9; r++)
        {
            for (int c = 0; c < 9; c++)
            {
                bool editable = puzzle[r, c] == 0;
                cells[r, c].SetValue(puzzle[r, c], editable);
            }
        }
    }

    // Called by AsudokuiInput or TikTokReceiver
    public bool TryPlaceValue(int r, int c, int value)
    {
        if (r < 0 || r > 8 || c < 0 || c > 8) return false;

        var cell = cells[r, c];

        // If fixed puzzle number, ignore
        if (!cell.IsEditable)
            return false;

        // Correct answer
        if (solution[r, c] == value)
        {
            cell.SetValue(value, false);
            cell.SetCorrectColor();
            return true;
        }

        // Wrong answer → highlight red
        cell.SetValue(value, true);
        cell.SetWrongColor();
        return false;
    }


    public bool IsComplete()
    {
        for (int r = 0; r < 9; r++)
            for (int c = 0; c < 9; c++)
                if (cells[r, c].CurrentValue == 0) return false;
        return true;
    }

    // ============================================
    // NEW: TikTok Command Processor (AA3 format)
    // ============================================

    public void ProcessInput(string username, string msg)
    {
        if (string.IsNullOrWhiteSpace(msg))
            return;

        // Convert to uppercase, trim surrounding whitespace
        msg = msg.ToUpper().Trim();

        // Split by spaces → supports multiple answers
        string[] entries = msg.Split(' ');

        foreach (string entry in entries)
        {
            string code = entry.Trim();
            if (code.Length != 3)
                continue; // ignore malformed parts

            char rowChar = code[0];
            char colChar = code[1];
            char numChar = code[2];

            // Validate
            if (!char.IsLetter(rowChar) || !char.IsLetter(colChar) || !char.IsDigit(numChar))
                continue;

            int r = rowChar - 'A'; // A–I → 0–8
            int c = colChar - 'A';
            int val = numChar - '0';

            if (r < 0 || r > 8 || c < 0 || c > 8 || val < 1 || val > 9)
                continue;

            bool correct = TryPlaceValue(r, c, val);

            if (correct)
            {
                feedbackText.text = $"Correct! {username} placed {val} at {rowChar}{colChar}.";
                LeaderboardManager.Instance.AddScore(username, 1);
                UpdateWinnerDisplay();
            }
            else
            {
                feedbackText.text = $"Incorrect placement by {username} at {rowChar}{colChar}.";
            }
        }
    }


    private string GetWinner()
    {
        string winner = "";
        int best = -1;

        foreach (var p in playerScores)
        {
            if (p.Value > best)
            {
                best = p.Value;
                winner = p.Key;
            }
        }
        return winner;
    }

    // ============================================
    // NEW: Winner UI Display
    // ============================================

    private void UpdateWinnerDisplay()
    {
        if (winnerText == null) return;

        string winner = GetWinner();

        if (winner != "")
            winnerText.text = "Top Player: " + winner;
    }
}
