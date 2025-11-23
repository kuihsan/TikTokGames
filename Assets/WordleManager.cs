using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class WordleManager : MonoBehaviour
{
    public MalayDictionary dict;
    public TMP_InputField inputField;
    public RectTransform rowParent;
    public GameObject tilePrefab;

    private string answer;
    private int row = 0;

    private Queue<(string guess, string user)> guessQueue = new Queue<(string, string)>();

    void Start()
    {
        StartNewRound();
    }

    // ----------------------------------------------------------
    // NEW ROUND + CLEAR BOARD
    // ----------------------------------------------------------
    void StartNewRound()
    {
        answer = MalayDictionary.GetRandomWord();
        Debug.Log("NEW ANSWER: " + answer);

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
        word = word.ToLower().Trim();

        if (word.Length != 5)
        {
            Debug.Log($"{username} tried '{word}' (not 5 letters)");
            return;
        }

        if (!MalayDictionary.Words.Contains(word))
        {
            Debug.Log($"{username} entered invalid word '{word}'");
            return;
        }

        guessQueue.Enqueue((word, username));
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
        string guess = inputField.text.ToLower().Trim();

        if (guess.Length != 5)
        {
            Debug.Log("Word must be 5 letters.");
            return;
        }

        if (!MalayDictionary.Words.Contains(guess))
        {
            Debug.Log("Word not in dictionary.");
            return;
        }

        ProcessGuess(guess, "Me");
        inputField.text = "";
    }

    // ----------------------------------------------------------
    // PROCESS GUESS
    // ----------------------------------------------------------
    void ProcessGuess(string guess, string user)
    {
        DisplayGuess(guess, user);

        if (guess == answer)
        {
            Debug.Log($"{user} WINS! The word was {answer}");
            StartCoroutine(IEOnComplete());
        }

        row++;
    }

    IEnumerator IEOnComplete()
    {
        yield return new WaitForSeconds(3f);
        StartNewRound();
    }

    // ----------------------------------------------------------
    // DISPLAY ROW WITH PROFILE IMAGE
    // ----------------------------------------------------------
    void DisplayGuess(string guess, string user)
    {
        // Row object
        GameObject rowObj = new GameObject("Row " + row);
        rowObj.transform.SetParent(rowParent, false);

        RectTransform rt = rowObj.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(865, 140);

        HorizontalLayoutGroup h = rowObj.AddComponent<HorizontalLayoutGroup>();
        h.childAlignment = TextAnchor.MiddleCenter;
        h.spacing = 5;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = false;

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

                if (ProfileImageCache.TryGet(user, out Sprite userSprite))
                {
                    bg.sprite = userSprite;
                    bg.preserveAspect = true;
                }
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
