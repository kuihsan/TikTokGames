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

    private Queue<string> guessQueue = new Queue<string>();
    void Start()
    {
        answer = MalayDictionary.GetRandomWord();
        Debug.Log("ANSWER: " + answer);
    }
    public bool IsValidWord(string word)
    {
        return MalayDictionary.Words.Contains(word);
    }

    public void ReceiveViewerGuess(string word, string username)
    {
        Debug.Log(username + ": " + word);
        guessQueue.Enqueue(word);
    }

    void Update()
    {
        if (guessQueue.Count > 0)
        {
            string guess = guessQueue.Dequeue();
            ProcessGuess(guess);
        }
    }
    void StartNewRound()
    {
        answer = MalayDictionary.GetRandomWord();
        ClearBoard();
        guessQueue.Clear();
    }
    public void ClearBoard()
    {
        // Destroy all existing rows under the parent
        for (int i = rowParent.childCount - 1; i >= 0; i--)
        {
            Destroy(rowParent.GetChild(i).gameObject);
        }

        // Reset row counter
        row = 0;

        // Pick new answer (optional)
        answer = MalayDictionary.GetRandomWord();
        Debug.Log("NEW ANSWER: " + answer);
    }
    void ProcessGuess(string guess)
    {
        // Same tile coloring logic as offline Wordle
        DisplayGuess(guess);

        if (guess == answer)
        {
            Debug.Log("CHAT WINS! Word = " + answer);
        }
    }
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

        DisplayGuess(guess);
        inputField.text = "";

        if (guess == answer)
        {
            Debug.Log("YOU WIN!");
            StartCoroutine(IEOnComplete());
        }

        row++;
    }

    IEnumerator IEOnComplete()
    {
        yield return new WaitForSeconds(3f);
        StartNewRound();
    }

    void DisplayGuess(string guess)
    {
        // Create UI row object
        GameObject rowObj = new GameObject("Row " + row);
        rowObj.transform.SetParent(rowParent, false);

        // Add RectTransform
        RectTransform rt = rowObj.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(865, 140);  // optional

        // Add Horizontal Layout Group
        HorizontalLayoutGroup h = rowObj.AddComponent<HorizontalLayoutGroup>();
        h.childAlignment = TextAnchor.MiddleCenter;
        h.spacing = 5;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = false;

        // Create 5 tiles
        for (int i = 0; i < 6; i++)
        {
            GameObject tile = Instantiate(tilePrefab, rowObj.transform);
            TMP_Text txt = tile.GetComponentInChildren<TMP_Text>();
            Image bg = tile.GetComponent<Image>();

            if (i == 0)
            {
                txt.text = "";
                bg.color = Color.white;
                continue;
            }

            char letter = guess[i - 1];
            txt.text = letter.ToString().ToUpper();

            if (letter == answer[i - 1])
            {
                bg.color = Color.green;
            }
            else if (answer.Contains(letter.ToString()))
            {
                bg.color = Color.yellow;
            }
            else
            {
                bg.color = Color.gray;
            }
        }
    }
}

