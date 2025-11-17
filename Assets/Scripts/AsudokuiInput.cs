// AsudokuiInput.cs
using System;
using TMPro;
using UnityEngine;

[Serializable]
public class ExternalMessage
{
    public string username;
    public string nickname;
    public string profile;
    public string message;
}

public class AsudokuiInput : MonoBehaviour
{
    public TMP_InputField inputField;
    public SudokuManager sudokuManager;
    public ScoreManager scoreManager;

    void Start()
    {
        if (inputField != null)
            inputField.onSubmit.AddListener(OnInputSubmitted);
    }

    public void OnInputSubmitted(string userInput)
    {
        userInput = userInput.Trim().ToUpper();
        ProcessCommand(userInput, "LOCAL", null);
        inputField.text = "";
        inputField.ActivateInputField();
    }

    // Called by TikTokReceiver with raw JSON string
    public void ProcessExternalInput(string json)
    {
        try
        {
            ExternalMessage msg = JsonUtility.FromJson<ExternalMessage>(json);
            string cleaned = msg.message.Trim().ToUpper();
            ProcessCommand(cleaned, msg.username, msg);
        }
        catch (Exception e)
        {
            Debug.LogWarning("Failed to parse external input: " + e);
        }
    }

    // Core parsing: accepts format LLN (like AA3)
    void ProcessCommand(string input, string username, ExternalMessage meta)
    {
        if (input.Length != 3)
        {
            //if (username == "LOCAL") feedbackText.text = "Input must be like AA3";
            return;
        }

        char rChar = input[0];
        char cChar = input[1];
        char nChar = input[2];

        if (!IsLetterAtoI(rChar) || !IsLetterAtoI(cChar) || !char.IsDigit(nChar))
        {
            //if (username == "LOCAL") feedbackText.text = "Invalid input format. Use A-I A-I 1-9";
            return;
        }

        int r = LetterToIndex(rChar);
        int c = LetterToIndex(cChar);
        int val = nChar - '0';
        if (val < 1 || val > 9) return;

        sudokuManager.ProcessInput("me",input);
        //if (success)
        //{
        //    // award score to the username (LOCAL acts as a local player)
        //    scoreManager.AddScore(username);
        //    if (username == "LOCAL")
        //        Debug.Log($"Placed {input} correctly!");
        //    //feedbackText.text = $"Placed {input} correctly!";
        //    else
        //        Debug.Log($"{username} placed {input} correctly!");
        //    //feedbackText.text = $"{username} placed {input} correctly!";

        //    // If meta is present (from TikTok), check for winner display update
        //    if (meta != null)
        //    {
        //        // update UI / leaderboard; if top player changed we can pop winner
        //        var top = scoreManager.GetTopPlayer();
        //    }
        //}
        //else
        //{
        //    if (username == "LOCAL")
        //        Debug.Log($"Incorrect placement or cell locked: {input}");
        //    //feedbackText.text = $"Incorrect placement or cell locked: {input}";
        //    else
        //        Debug.Log($"{username} attempted {input} (incorrect/locked)");
        //    //feedbackText.text = $"{username} attempted {input} (incorrect/locked)";
        //}
    }

    bool IsLetterAtoI(char c) => c >= 'A' && c <= 'I';
    int LetterToIndex(char c) => c - 'A';
}
