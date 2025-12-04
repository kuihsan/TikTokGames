using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class NagaraManager : MonoBehaviour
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
    [SerializeField] private GameObject sliderPrefab;


    private bool inputActive;
    [SerializeField] private List<string> answer;
    private Queue<(string guess, string user)> guessQueue = new Queue<(string, string)>();
    private Dictionary<string, int> userToSlider = new Dictionary<string, int>();
    private Dictionary<string, HashSet<string>> userGuesses = new Dictionary<string, HashSet<string>>();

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
    }

    void StartNewRound()
    {
        ClearBoard();
        inputActive = true;
        string letters = "abcdefghijklmnopqrstuvwxyz";
        int index = Random.Range(0, letters.Length);

        // Get all countries starting with random letter
        answer = countryDictionary.GetStartCountry(letters[index].ToString());

        // Display them for debugging
        answerTMP.text = "Valid answers:\n" + string.Join(", ", answer);
        titleTMP.text = $"Name a country that starts with {letters[index].ToString().ToUpper()}.";
        guessQueue.Clear();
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
            feedBackTMP.text = $"{username} entered invalid country '{word}'";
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
            feedBackTMP.text = $"{user} guessed '{guess}' but it doesn't start with the round letter!";
            return;
        }

        // Track user’s guessed list
        if (!userGuesses.ContainsKey(user))
            userGuesses[user] = new HashSet<string>();

        if (userGuesses[user].Contains(guess))
        {
            feedBackTMP.text = $"{user} already guessed '{guess}'!";
            return;
        }

        // Valid guess
        userGuesses[user].Add(guess);

        // Show tile
        StartCoroutine(DisplayGuess(guess, user));

    }


    IEnumerator DisplayGuess(string guess, string user)
    {

        Sprite currentSprite = null;
        while (currentSprite == null)
        {
            ProfileImageCache.TryGetSprite(user, out Sprite userSprite);
            currentSprite = userSprite;
            yield return null;
        }
        int sliderIndex;
        if (!userToSlider.ContainsKey(user))
        {
            // Instantiate slider prefab for the player
            GameObject sliderGO = Instantiate(sliderPrefab, sliderParent);
            PlayerUI ui = sliderGO.GetComponent<PlayerUI>();
            playerSlider.Add(ui);
            sliderIndex = playerSlider.Count - 1;
            userToSlider[user] = sliderIndex;
            ui.handleImage.sprite = currentSprite;
            ui.handleImage.preserveAspect = true;
            ui.playerTMP.text = user;

        }
        else
        {
            sliderIndex = userToSlider[user];
        }

        float increase = 1f / answer.Count;
        float newValue = playerSlider[sliderIndex].slider.value + increase;

        // Animate with DOTween
        playerSlider[sliderIndex].slider.DOValue(newValue, 0.35f).SetEase(Ease.OutBack);
        feedBackTMP.text = $"{user} guessed '{guess}'";
    }

}
