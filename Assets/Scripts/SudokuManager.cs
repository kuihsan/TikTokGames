// SudokuManager.cs
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class SudokuManager : MonoBehaviour
{
    public GameObject cellPrefab;
    public Transform gridParent;
    public SudokuCell[,] cells = new SudokuCell[9, 9];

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
        // Ensure gridParent uses a GridLayoutGroup with 9 columns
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

    // Called by AsudokuiInput when a move is requested
    // Returns true if placement was correct (matched solution) and cell was editable
    public bool TryPlaceValue(int r, int c, int value)
    {
        if (r < 0 || r > 8 || c < 0 || c > 8) return false;
        var cell = cells[r, c];
        if (!cell.IsEditable) return false;

        // check against solution
        if (solution[r, c] == value)
        {
            // set final value and lock
            cell.SetValue(value, false);
            return true;
        }
        else
        {
            // optional: you may choose to show error; do not overwrite
            return false;
        }
    }

    // Optional quick full-board check
    public bool IsComplete()
    {
        for (int r = 0; r < 9; r++)
            for (int c = 0; c < 9; c++)
                if (cells[r, c].CurrentValue == 0) return false;
        return true;
    }
}
