using DG.Tweening;
using MaskTransitions;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

public class SudokuManager : MonoBehaviour, IChatReceiver
{
    [Header("Sudoku Board")]
    [SerializeField] private GameObject cellPrefab;
    [SerializeField] private Transform gridParent;
    [SerializeField] private SudokuCell[,] cells = new SudokuCell[9, 9];

    [Header("Completion UI")]
    [SerializeField] private GameObject completionPanel;
    [SerializeField] private TMP_Text feedbackText;

    [Header("Leaderboard Medal Text")]
    [SerializeField] private TMP_Text goldPlayerScore;
    [SerializeField] private TMP_Text goldPlayerNameTMP;
    [SerializeField] private TMP_Text silverPlayerScore;
    [SerializeField] private TMP_Text silverPlayerNameTMP;
    [SerializeField] private TMP_Text bronzePlayerScore;
    [SerializeField] private TMP_Text bronzePlayerNameTMP;

    [Header("Leaderboard Medal Images")]
    [SerializeField] private Image goldPlayerImage;
    [SerializeField] private Image silverPlayerImage;
    [SerializeField] private Image bronzePlayerImage;

    [Header("Leaderboard Medal Layout")]
    [SerializeField] private RectTransform goldRect;
    [SerializeField] private RectTransform silverRect;
    [SerializeField] private RectTransform bronzeRect;

    [Header("Completion Effects")]
    [SerializeField] private GameObject confettiGameObject;
    [SerializeField] private RectTransform leaderboardPanel;

    [Header("Audio")]
    [SerializeField] private AudioSource correctSound;
    [SerializeField] private AudioSource wrongSound;
    [SerializeField] private AudioSource applauseSound;

    [Header("Puzzle Settings")]
    [SerializeField] private int difficultyLevel = 40;

    // Runtime puzzle state
    private readonly string userNames;
    private readonly string comment;
    int[,] puzzle = new int[9, 9];
    int[,] solution = new int[9, 9];

    void Start()
    {
        completionPanel.SetActive(false);
        GenerateGrid();
        GenerateSudoku();   // <----- NEW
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
    // IChatReceiver implementation - receive chat from GenericTikTokReceiver
    public void OnChatReceived(string userId, string message)
    {
        ProcessInput(userId, message);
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
    void GenerateSudoku()
    {
        puzzle = new int[9, 9];
        solution = new int[9, 9];
        // 1) Generate full solution grid
        GenerateFullSolution(solution);

        // 2) Copy solution into puzzle
        for (int r = 0; r < 9; r++)
            for (int c = 0; c < 9; c++)
                puzzle[r, c] = solution[r, c];

        // 3) Remove random cells to create puzzle difficulty
        RemoveCells(puzzle, difficultyLevel);  // remove 40 cells → medium difficulty
    }
    bool GenerateFullSolution(int[,] grid)
    {
        for (int row = 0; row < 9; row++)
        {
            for (int col = 0; col < 9; col++)
            {
                if (grid[row, col] == 0)
                {
                    List<int> nums = new() { 1, 2, 3, 4, 5, 6, 7, 8, 9 };
                    Shuffle(nums);

                    foreach (int number in nums)
                    {
                        if (IsSafe(grid, row, col, number))
                        {
                            grid[row, col] = number;

                            if (GenerateFullSolution(grid))
                                return true;

                            grid[row, col] = 0;
                        }
                    }
                    return false;
                }
            }
        }
        return true;
    }
    bool IsSafe(int[,] grid, int row, int col, int number)
    {
        for (int x = 0; x < 9; x++)
        {
            if (grid[row, x] == number) return false;
            if (grid[x, col] == number) return false;
        }

        int startR = row / 3 * 3;
        int startC = col / 3 * 3;

        for (int r = startR; r < startR + 3; r++)
            for (int c = startC; c < startC + 3; c++)
                if (grid[r, c] == number)
                    return false;

        return true;
    }
    void RemoveCells(int[,] grid, int removeCount)
    {
        int removed = 0;
        while (removed < removeCount)
        {
            int r = Random.Range(0, 9);
            int c = Random.Range(0, 9);

            if (grid[r, c] != 0)
            {
                grid[r, c] = 0;
                removed++;
            }
        }
    }
    void Shuffle(List<int> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            int rand = Random.Range(i, list.Count);
            (list[rand], list[i]) = (list[i], list[rand]);
        }
    }
    public bool TryPlaceValue(int r, int c, int value)
    {
        if (!cells[r, c].IsEditable)
            return false;

        if (solution[r, c] == value)
        {
            cells[r, c].SetValue(value, false);
            cells[r, c].SetCorrectColor(leaderboardPanel);
            return true;
        }

        cells[r, c].SetValue(value, true);
        cells[r, c].SetWrongColor();
        return false;
    }
    public bool IsComplete()
    {
        for (int r = 0; r < 9; r++)
            for (int c = 0; c < 9; c++)
                if (cells[r, c].CurrentValue == 0)
                    return false;

        return true;
    }
    public void ProcessInput(string username, string msg)
    {
        if (string.IsNullOrWhiteSpace(msg))
            return;

        msg = msg.ToUpper();

        // REGEX: find any occurrence of 2 letters + 1 digit
        MatchCollection matches = Regex.Matches(msg, @"([A-I])\s*([A-I])\s*([1-9])");

        foreach (Match match in matches)
        {
            char rowChar = match.Groups[1].Value[0];
            char colChar = match.Groups[2].Value[0];
            char numChar = match.Groups[3].Value[0];

            int r = rowChar - 'A';
            int c = colChar - 'A';
            int val = numChar - '0';

            bool correct = TryPlaceValue(r, c, val);

            if (correct)
            {
                correctSound.Play();
                feedbackText.text = $"Correct! {username} placed {val} at {rowChar}{colChar}.";
                LeaderboardManager.Instance.AddScore(username, 1);

                if (IsComplete())
                    StartCoroutine(IEOnComplete(12));
            }
            else
            {
                wrongSound.Play();
                feedbackText.text = $"Incorrect placement by {username} at {rowChar}{colChar}.";
            }
        }
    }
    IEnumerator IEOnComplete(float sec)
    {
        confettiGameObject.SetActive(true);
        yield return new WaitForSeconds(2f);
        TransitionManager.Instance.PlayStartHalfTransition(1f);
        yield return new WaitForSeconds(0.9f);
        TransitionManager.Instance.PlayEndHalfTransition(1f);
        confettiGameObject.SetActive(false);
        DisplayMedal();
        TopScorerManager.Instance.RegisterGameWinner();
        completionPanel.SetActive(true);
        yield return new WaitForSeconds(1f);
        // Show medals
        PlayMedalSequence();
        yield return new WaitForSeconds(sec);
        TransitionManager.Instance.PlayStartHalfTransition(1f);
        yield return new WaitForSeconds(0.9f);
        TransitionManager.Instance.PlayEndHalfTransition(1f);
        completionPanel.SetActive(false);
        bronzeRect.anchoredPosition = new Vector2(0, -1600f);
        silverRect.anchoredPosition = new Vector2(0, -1600f);
        goldRect.anchoredPosition = new Vector2(0, -1600f);
        confettiGameObject.SetActive(false);
        ResetSudoku();
    }
    void ResetSudoku()
    {
        // Clear current board visually
        for (int r = 0; r < 9; r++)
        {
            for (int c = 0; c < 9; c++)
            {
                cells[r, c].SetValue(0, true);
                cells[r, c].ResetColor();
            }
        }

        // Regenerate puzzle
        LeaderboardManager.Instance.ResetLeaderboard();
        GenerateSudoku();
        LoadPuzzle();
        feedbackText.text = "Sudoku Complete! New puzzle loaded.";
    }

    void PlayMedalSequence()
    {
        Sequence seq = DOTween.Sequence();

        // --- Bronze Medal ---
        bronzeRect.anchoredPosition = new Vector2(0, -1600f); // start off-screen bottom
        seq.Append(
            bronzeRect.DOAnchorPosY(-100f, 1.5f)
            .SetEase(Ease.OutBounce)
        );
        seq.Append(
            bronzeRect.DOAnchorPosX(-360f, 0.8f)
            .SetEase(Ease.OutQuad)
        );

        // --- Silver Medal ---
        silverRect.anchoredPosition = new Vector2(0, -1600f);
        seq.Append(
            silverRect.DOAnchorPosY(-50f, 1.5f)
            .SetEase(Ease.OutBounce)
        );
        seq.Append(
            silverRect.DOAnchorPosX(360f, 0.8f)
            .SetEase(Ease.OutQuad)
        );

        // --- Gold Medal (center) ---
        goldRect.anchoredPosition = new Vector2(0, -1600f);
        seq.Append(
            goldRect.DOAnchorPosY(0f, 1.7f)
            .SetEase(Ease.OutBounce)
        );

        // Slight pop animation
        seq.Append(
            goldRect.DOScale(1.2f, 0.4f)
            .SetLoops(2, LoopType.Yoyo)
        );

        seq.AppendCallback(() =>
        {
            confettiGameObject.SetActive(true);
            applauseSound.Play();
        });

    }
    void DisplayMedal()
    {

        goldPlayerNameTMP.text = "-";
        goldPlayerScore.text = "0 out of 40";
        goldPlayerImage.color = Color.clear;

        silverPlayerNameTMP.text = "-";
        silverPlayerScore.text = "0 out of 40";
        silverPlayerImage.color = Color.clear;

        bronzePlayerNameTMP.text = "-";
        bronzePlayerScore.text = "0 out of 40";
        bronzePlayerImage.color = Color.clear;

        var top = LeaderboardManager.Instance.GetTopPlayers(3);

        if (top.Count > 0)
        {
            goldPlayerNameTMP.text = top[0].name;
            goldPlayerScore.text = $"{top[0].score} out of 40";
            if (ProfileImageCache.TryGetSprite(top[0].name, out Sprite medalSprite))
            {
                goldPlayerImage.sprite = medalSprite;
                goldPlayerImage.color = Color.white;
            }
        }


        if (top.Count > 1)
        {
            silverPlayerNameTMP.text = top[1].name;
            silverPlayerScore.text = $"{top[1].score} out of 40";
            if (ProfileImageCache.TryGetSprite(top[1].name, out Sprite medalSprite))
            {
                silverPlayerImage.sprite = medalSprite;
                silverPlayerImage.color = Color.white;
            }
        }

        if (top.Count > 2)
        {
            bronzePlayerNameTMP.text = top[2].name;
            bronzePlayerScore.text = $"{top[2].score} out of 40";
            if (ProfileImageCache.TryGetSprite(top[2].name, out Sprite medalSprite))
            {
                bronzePlayerImage.sprite = medalSprite;
                bronzePlayerImage.color = Color.white;
            }
        }
        goldPlayerNameTMP.transform.DOScale(1.2f, 0.4f).SetLoops(2, LoopType.Yoyo);
        silverPlayerNameTMP.transform.DOScale(1.2f, 0.4f).SetLoops(2, LoopType.Yoyo);
        bronzePlayerNameTMP.transform.DOScale(1.2f, 0.4f).SetLoops(2, LoopType.Yoyo);
    }
}
