using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class NagaraManager : MonoBehaviour, IChatReceiver
{

    public RectTransform sliderParent;
    public CountryDictionary countryDictionary;
    [SerializeField] private TMP_InputField inputField;
    [SerializeField] private Sprite meSprite;
    [SerializeField] private TMP_Text answerTMP;
    [SerializeField] private TMP_Text feedBackTMP;
    [SerializeField] private TMP_Text winnerNameTMP;
    [SerializeField] private TMP_Text titleTMP;
    [SerializeField] private List<PlayerUI> playerSlider;
    [SerializeField] private Image winnerIMG;
    [SerializeField] private GameObject winnerPanel;
    [SerializeField] private RectTransform winnerImgRect;
    [SerializeField] private GameObject sliderPrefab;
    [SerializeField] private TMP_Text timerTMP;
    [SerializeField] private AudioSource winSFX;
    [SerializeField] private float roundDuration = 30f;

    private float timer;
    private bool roundActive = false;
    private bool inputActive;
    private List<string> answer;
    private Queue<(string guess, string user)> guessQueue = new Queue<(string, string)>();
    private Dictionary<string, PlayerUI> userToUI = new Dictionary<string, PlayerUI>();
    private Dictionary<string, HashSet<string>> userGuesses = new Dictionary<string, HashSet<string>>();
    private List<char> shuffledLetters = new List<char>();
    void Start()
    {
        StartNewRound();
        winnerPanel.SetActive(false);

        if (inputField != null)
            inputField.onSubmit.AddListener(OnInputSubmitted);
    }

    void Update()
    {
        if (guessQueue.Count > 0)
        {
            var (guess, user) = guessQueue.Dequeue();
            ProcessGuess(guess, user);
        }
        if (roundActive)
        {
            timer -= Time.deltaTime;
            timerTMP.text = Mathf.Ceil(timer).ToString();

            if (timer <= 0)
            {
                StartCoroutine(IEShowWinner());//end round
            }


        }
    }
    // IChatReceiver implementation - receive chat from GenericTikTokReceiver
    public void OnChatReceived(string userId, string message)
    {
        // ReceiveViewerGuess already lowercases and validates
        ReceiveViewerGuess(message, userId);
    }
    void StartNewRound()
    {
        StopAllCoroutines();

        // Destroy UI of previous round
        ClearBoard();

        // Reset internal round state
        winnerPanel.SetActive(false);
        inputActive = true;
        roundActive = true;
        timer = roundDuration;
        timerTMP.text = timer.ToString("0");

        // Pick a new letter and answers
        char letter = GetNextLetter();
        answer = countryDictionary.GetStartCountry(letter.ToString());

        feedBackTMP.text = "New Round Started!";
        answerTMP.text = "Valid answers:\n" + string.Join(", ", answer);
        titleTMP.text = $"City or country that starts with {letter.ToString().ToUpper()}.";

        // Clear guess queue
        guessQueue.Clear();

        // Clear internal player data (after destroying UI)
        userGuesses.Clear();
        userToUI.Clear();
        playerSlider.Clear();
    }

    private void ShuffleLetters()
    {
        shuffledLetters = "abcdefghijklmnopqrstuvwxyz".ToCharArray().ToList();

        for (int i = shuffledLetters.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (shuffledLetters[i], shuffledLetters[j]) = (shuffledLetters[j], shuffledLetters[i]);
        }
    }
    private char GetNextLetter()
    {
        if (shuffledLetters.Count == 0)
            ShuffleLetters();

        char letter = shuffledLetters[0];
        shuffledLetters.RemoveAt(0);
        return letter;
    }

    public void ClearBoard()
    {
        // Destroy all existing rows
        for (int i = sliderParent.childCount - 1; i >= 0; i--)
            Destroy(sliderParent.GetChild(i).gameObject);
    }
    public void OnInputSubmitted(string userInput)
    {
        _ = userInput.Trim().ToUpper();
        SubmitWord();
        inputField.text = "";
        inputField.ActivateInputField();
    }

    public void SubmitWord()
    {
        string guess = inputField.text.ToLower().Trim();
        ProfileImageCache.Store("Me", meSprite);
        ReceiveViewerGuess(guess, "Me");
        inputField.text = "";
    }

    public void ReceiveViewerGuess(string word, string username)
    {
        if (!inputActive)
            return;

        word = word.ToLower().Trim();

        if (!CountryDictionary.country.Contains(word))
        {
            feedBackTMP.text = $"{username} entered invalid Name '{word.ToUpper()}'";
            return;
        }

        guessQueue.Enqueue((word, username));
    }

    void ProcessGuess(string guess, string user)
    {
        if (!inputActive) return;

        // Must be part of the valid list
        if (!answer.Contains(guess))
        {
            feedBackTMP.text = $"{user} guessed '{guess.ToUpper()}' but it doesn't start with the round letter!";
            return;
        }

        // Track user’s guessed list
        if (!userGuesses.ContainsKey(user))
            userGuesses[user] = new HashSet<string>();

        if (userGuesses[user].Contains(guess))
        {
            feedBackTMP.text = $"{user} already guessed '{guess.ToUpper()}'!";
            return;
        }

        // Valid guess
        userGuesses[user].Add(guess);

        // Show tile
        StartCoroutine(DisplayGuess(guess, user));

    }


    IEnumerator DisplayGuess(string guess, string user)
    {
        if (!roundActive) yield break;

        // Load sprite
        Sprite currentSprite = null;
        while (currentSprite == null)
        {
            if (!roundActive) yield break;
            ProfileImageCache.TryGetSprite(user, out Sprite userSprite);
            currentSprite = userSprite;
            yield return null; // wait until sprite is cached
        }
        PlayerUI ui;

        // Create UI for new player
        if (!userToUI.ContainsKey(user))
        {
            GameObject sliderGO = Instantiate(sliderPrefab, sliderParent);
            ui = sliderGO.GetComponent<PlayerUI>();

            userToUI[user] = ui;
            playerSlider.Add(ui);

            ui.backgroundImage.color = Random.ColorHSV(0f, 1f, 0.4f, 0.7f, 0.9f, 1f);
            ui.handleImage.sprite = currentSprite;
            ui.handleImage.preserveAspect = true;
            ui.playerTMP.text = user;
        }
        else
        {
            ui = userToUI[user];
            ui.handleImage.sprite = currentSprite;
        }

        // Increase value
        float increase = 3f / roundDuration;
        float newValue = ui.slider.value + increase;

        ui.slider
            .DOValue(newValue, 0.35f)
            .SetEase(Ease.OutBack)
            .OnComplete(SortPlayerSliders);

        feedBackTMP.text = $"{user} guessed '{guess.ToUpper()}'";
    }

    void SortPlayerSliders()
    {
        // Sort list by highest slider value
        playerSlider.Sort((a, b) => b.slider.value.CompareTo(a.slider.value));

        // Apply new order to UI hierarchy
        for (int i = 0; i < playerSlider.Count; i++)
        {
            playerSlider[i].transform.SetSiblingIndex(i);
        }
    }
    IEnumerator IEShowWinner()
    {
        roundActive = false;
        inputActive = false;
        timerTMP.text = "0";

        if (playerSlider.Count == 0)
        {
            winnerIMG.sprite = meSprite;
            winnerNameTMP.text = "No winners!";
        }
        else
        {
            float highest = -1f;
            PlayerUI winner = null;

            foreach (var p in playerSlider)
            {
                if (p.slider.value > highest)
                {
                    highest = p.slider.value;
                    winner = p;
                }
            }
            LeaderboardManager.Instance.AddScore(winner.playerTMP.text, 1);
            winnerNameTMP.text = $"{winner.playerTMP.text} Wins!";
            winnerIMG.sprite = winner.handleImage.sprite;
            winnerIMG.preserveAspect = true;
        }
        winnerPanel.SetActive(true);
        PlayWinnerSequence();
        yield return new WaitForSeconds(3f);
        StartNewRound();
    }
    void PlayWinnerSequence()
    {
        Sequence seq = DOTween.Sequence();
        winnerImgRect.anchoredPosition = new Vector2(0, -1600f);
        seq.Append(
            winnerImgRect.DOAnchorPosY(0f, 1.7f)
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
}
