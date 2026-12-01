using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class WordleManager : MonoBehaviour, IChatReceiver
{
    [Header("Dictionary and Input")]
    public MalayDictionary dict;
    public TMP_InputField inputField;

    [Header("Board Setup")]
    public RectTransform rowParent;
    public GameObject tilePrefab;

    [Header("Player Profile")]
    public Sprite meSprite;

    [Header("Audio")]
    [SerializeField] private AudioSource swooshSFX;
    [SerializeField] private AudioSource popSFX;
    [SerializeField] private AudioSource winSFX;

    [Header("Round UI")]
    [SerializeField] private TMP_Text answerTMP;
    [SerializeField] private TMP_Text feedBackTMP;

    [Header("Winner UI")]
    [SerializeField] private TMP_Text winnerNameTMP;
    [SerializeField] private TMP_Text winnerWordTMP;
    [SerializeField] private TMP_Text winnerDefTMP;
    [SerializeField] private GameObject winnerPanel;
    [SerializeField] private RectTransform winnerImgRect;
    [SerializeField] private Image winnerIMG;

    [Header("Keyboard UI")]
    [SerializeField] private Image[] keyboardIMGs;

    // Runtime round state
    private bool inputActive;
    private string answer;
    private int row = 0;

    // Runtime guess tracking
    private Queue<(string guess, string user)> guessQueue = new Queue<(string, string)>();

    void Start()
    {
        //ProfileImageCache.Clear();
        StartNewRound();
        winnerPanel.SetActive(false);
        if (inputField != null)
            inputField.onSubmit.AddListener(OnInputSubmitted);
    }

    // ----------------------------------------------------------
    // NEW ROUND + CLEAR BOARD
    // ----------------------------------------------------------
    void StartNewRound()
    {
        inputActive = true;
        answer = MalayDictionary.GetRandomWord();
        ResetKeyboardColors();
        Debug.Log("NEW ANSWER: " + answer);
        answerTMP.text = "NEW ANSWER: " + answer;
        feedBackTMP.text = "Perkataan baru!";
        ClearBoard();
        guessQueue.Clear();
        row = 0;
    }

    public void ClearBoard()
    {
        // Destroy all existing rows
        for (int i = rowParent.childCount - 1; i >= 0; i--)
            Destroy(rowParent.GetChild(i).gameObject);

        row = 0;
    }

    // ----------------------------------------------------------
    // RECEIVE VIEWER GUESS (FROM TIKTOK)
    // ----------------------------------------------------------
    public void ReceiveViewerGuess(string word, string username)
    {
        if (inputActive)
        {
            word = word.Replace(" ", "").ToLower().Trim();

            if (word.Length != 5)
            {
                feedBackTMP.text = $"{username} tried '{word}' (not 5 letters)";
                return;
            }

            // Updated to check the Dictionary instead of the List for faster lookup
            if (!MalayDictionary.WordDefinitions.ContainsKey(word))
            {
                feedBackTMP.text = $"{username} entered invalid word '{word}'";
                return;
            }

            guessQueue.Enqueue((word, username));
        }
    }
    // IChatReceiver implementation - receive chat from GenericTikTokReceiver
    public void OnChatReceived(string userId, string message)
    {
        ReceiveViewerGuess(message, userId);
    }
    

    void Update()
    {
        if (guessQueue.Count > 0)
        {
            var (guess, user) = guessQueue.Dequeue();
            ProcessGuess(guess, user);
        }
    }

    // ----------------------------------------------------------
    // LOCAL INPUT FIELD SUBMIT
    // ----------------------------------------------------------
    public void SubmitWord()
    {
        string guess = inputField.text.Replace(" ", "").ToLower().Trim();
        ProfileImageCache.Store("Me", meSprite);
        ReceiveViewerGuess(guess, "Me");
        inputField.text = "";
    }
    public void OnInputSubmitted(string userInput)
    {
        _ = userInput.Trim().ToUpper();
        SubmitWord();
        inputField.text = "";
        inputField.ActivateInputField();
    }

    // ----------------------------------------------------------
    // PROCESS GUESS
    // ----------------------------------------------------------
    void ProcessGuess(string guess, string user)
    {
        if (inputActive)
        {
            popSFX.Play();
            StartCoroutine(DisplayGuess(guess, user));
            UpdateKeyboardColors(guess);
            if (guess == answer)
            {
                LeaderboardManager.Instance.AddScore(user, 1);
                winnerNameTMP.text = user;

                // Fetch definition and display it on the winner panel
                string definition = MalayDictionary.GetDefinition(answer);
                winnerWordTMP.text = $"Perkataan: {guess.ToUpper()}";
                winnerDefTMP.text = $"Makna: {definition}";
                inputActive = false;
                feedBackTMP.text = $"{user} WINS! The word was {answer}";
                StartCoroutine(IEOnComplete(user));
            }
            row++;
        }
    }

    public void UpdateKeyboardColors(string guess)
    {
        foreach (char c in guess.ToLower())
        {
            if (c < 'a' || c > 'z')
                continue; // skip invalid characters

            int index = c - 'a';          // map 'a' → 0, 'b' → 1, etc.
            Image keyImg = keyboardIMGs[index];

            if (keyImg == null)
                continue;

            // If letter is in answer → green
            if (answer.Contains(c.ToString()))
            {
                keyImg.color = Color.green;
            }
            else
            {
                // Letter not in answer → grey
                keyImg.color = Color.grey;
            }
        }
    }

    public void ResetKeyboardColors()
    {
        foreach (Image img in keyboardIMGs)
        {
            if (img != null)
                img.color = Color.white;
        }
    }

    IEnumerator IEOnComplete(string user)
    {
        Sprite currentSprite = null;
        while (currentSprite == null)
        {
            ProfileImageCache.TryGetSprite(user, out Sprite userSprite);
            currentSprite = userSprite;
            yield return null; // wait until sprite is cached
        }
        winnerIMG.sprite = currentSprite;
        winnerPanel.SetActive(true);
        PlayWinnerSequence();

        // You might want to increase this duration slightly so players have time to read the definition
        yield return new WaitForSeconds(8f);

        winnerPanel.SetActive(false);
        StartNewRound();
    }

    void PlayWinnerSequence()
    {
        Sequence seq = DOTween.Sequence();
        winnerImgRect.anchoredPosition = new Vector2(0, -1600f);
        seq.AppendCallback(() =>
        {
            swooshSFX.Play();
        });
        seq.Append(
            winnerImgRect.DOAnchorPosY(150f, 1.7f)
            .SetEase(Ease.OutBounce)
        );
        // Slight pop animation
        seq.Append(
            winnerImgRect.DOScale(1.2f, 0.4f)
            .SetLoops(2, LoopType.Yoyo)
        );

        seq.AppendCallback(() =>
        {
            winSFX.Play();
        });
    }

    // ----------------------------------------------------------
    // DISPLAY ROW WITH PROFILE IMAGE
    // ----------------------------------------------------------
    IEnumerator DisplayGuess(string guess, string user)
    {
        Sprite currentSprite = null;
        while (currentSprite == null)
        {
            ProfileImageCache.TryGetSprite(user, out Sprite userSprite);
            currentSprite = userSprite;
            yield return null; // wait until sprite is cached
        }
        GameObject rowObj = new GameObject("Row " + row);
        rowObj.transform.SetParent(rowParent, false);

        RectTransform rt = rowObj.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(865, 140);

        GridLayoutGroup g = rowObj.AddComponent<GridLayoutGroup>();
        g.cellSize = new Vector2(140, 140);
        g.spacing = new Vector2(5, 5);
        g.childAlignment = TextAnchor.LowerCenter;
        g.constraint = GridLayoutGroup.Constraint.FixedRowCount;
        g.constraintCount = 1;

        // 6 tiles: tile[0] = profile image
        for (int i = 0; i < 6; i++)
        {
            GameObject tile = Instantiate(tilePrefab, rowObj.transform);
            TMP_Text txt = tile.GetComponentInChildren<TMP_Text>();
            Image bg = tile.GetComponent<Image>();

            if (i == 0)
            {
                // Profile picture tile
                txt.text = "";
                bg.color = Color.white;
                bg.sprite = currentSprite;
                bg.preserveAspect = true;
                continue;
            }

            char letter = guess[i - 1];
            txt.text = letter.ToString().ToUpper();

            // Wordle coloring
            if (letter == answer[i - 1])
                bg.color = Color.green;
            else if (answer.Contains(letter.ToString()))
                bg.color = Color.yellow;
            else
                bg.color = Color.gray;
        }
    }
}