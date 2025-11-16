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
        if (!cell.IsEditable) return false;

        if (solution[r, c] == value)
        {
            cell.SetValue(value, false);
            return true;
        }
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
        userNames = username;
        comment = msg;

        msg = msg.ToUpper().Trim();

        if (msg.Length != 3)
            return;

        char rowChar = msg[0];
        char colChar = msg[1];
        char numChar = msg[2];

        if (!char.IsLetter(rowChar) || !char.IsLetter(colChar) || !char.IsDigit(numChar))
            return;

        int r = rowChar - 'A';
        int c = colChar - 'A';
        int val = numChar - '0';

        if (val < 1 || val > 9)
            return;

        bool correct = TryPlaceValue(r, c, val);

        if (correct)
        {
            AddScore(username);
            UpdateWinnerDisplay();
        }
    }

    // ============================================
    // NEW: Scoring System
    // ============================================

    private void AddScore(string username)
    {
        if (!playerScores.ContainsKey(username))
            playerScores[username] = 0;

        playerScores[username]++;
        Debug.Log($"{username} scored! Total = {playerScores[username]}");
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
