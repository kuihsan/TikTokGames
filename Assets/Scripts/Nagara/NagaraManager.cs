using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class NagaraManager : MonoBehaviour, IChatReceiver
{
    [Header("Round Setup")]
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private GameObject playerCirclePrefabs;
    public CountryDictionary countryDictionary;

    [Header("Player Input")]
    [SerializeField] private TMP_InputField inputField;
    [SerializeField] private Sprite meSprite;

    [Header("Round UI")]
    [SerializeField] private TMP_Text answerTMP;
    [SerializeField] private TMP_Text feedBackTMP;
    [SerializeField] private TMP_Text titleTMP;
    [SerializeField] private TMP_Text timerTMP;

    [Header("Player UI")]
    [SerializeField] private List<PlayerUI> playerSprite;

    [Header("Winner UI")]
    [SerializeField] private TMP_Text winnerNameTMP;
    [SerializeField] private Image winnerIMG;
    [SerializeField] private GameObject winnerPanel;
    [SerializeField] private RectTransform winnerImgRect;

    [Header("UI Prefabs")]
    [SerializeField] private GameObject sliderPrefab;

    [Header("Audio")]
    [SerializeField] private AudioSource popSFX;
    [SerializeField] private AudioSource winSFX;

    [Header("Round Settings")]
    [SerializeField] private float roundDuration = 30f;
    [SerializeField] private float circleScaleIncrease = 0.1f;
    [SerializeField] private float horizontalImpulse = 2f;

    // Runtime round state
    private float timer;
    private bool roundActive = false;
    private bool inputActive;
    private List<string> answer;

    // Runtime player and guess tracking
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
        playerSprite.Clear();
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
        foreach (PlayerUI ui in playerSprite)
        {
            if (ui != null)
                Destroy(ui.gameObject);
        }

        playerSprite.Clear();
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

        // Track user�s guessed list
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

        // Create UI for new player
        PlayerUI ui;
        if (!userToUI.ContainsKey(user))
        {
            GameObject circleObject = Instantiate(playerCirclePrefabs, spawnPoint);
            Rigidbody2D circleRigidbody = circleObject.GetComponent<Rigidbody2D>();
            circleRigidbody.AddForce(
                Vector2.right * Random.Range(-horizontalImpulse, horizontalImpulse),
                ForceMode2D.Impulse);

            ui = circleObject.GetComponentInChildren<PlayerUI>(true);

            if (ui == null)
            {
                Destroy(circleObject);
                yield break;
            }

            ui.spriteImage.sprite = currentSprite;
            ui.playerTMP.text = user;
            userToUI[user] = ui;
            playerSprite.Add(ui);
        }
        else
        {
            ui = userToUI[user];
            Transform circleTransform = ui.circleTransform != null
                ? ui.circleTransform
                : ui.transform;

            circleTransform.DOKill();
            circleTransform.DOScale(
                circleTransform.localScale * (1f + circleScaleIncrease),
                0.3f)
                .SetEase(Ease.OutBack);
        }
        popSFX.Play();
        BlinkSprite(ui.spriteImage);
        feedBackTMP.text = $"{user} guessed '{guess.ToUpper()}'!";
    }

    private void BlinkSprite(SpriteRenderer sprite)
    {
        if (sprite == null)
            return;

        sprite.DOKill();
        sprite.DOFade(0f, 0.12f).SetLoops(6, LoopType.Yoyo);
    }


    IEnumerator IEShowWinner()
    {
        roundActive = false;
        inputActive = false;
        timerTMP.text = "0";

        if (playerSprite.Count == 0)
        {
            winnerIMG.sprite = meSprite;
            winnerNameTMP.text = "No winners!";
        }
        else
        {
            PlayerUI winner = playerSprite
                .Where(ui => ui != null)
                .OrderByDescending(ui => ui.circleTransform != null
                    ? ui.circleTransform.localScale.x
                    : ui.transform.localScale.x)
                .FirstOrDefault();

            if (winner == null)
                yield break;

            LeaderboardManager.Instance.AddScore(winner.playerTMP.text, 1);
            winnerNameTMP.text = $"{winner.playerTMP.text} Wins!";
            winnerIMG.sprite = winner.spriteImage.sprite;
            winnerIMG.preserveAspect = true;
        }
        // Destroy UI of previous round
        ClearBoard();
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
