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

    void Start()
    {
        if (inputField != null)
            inputField.onSubmit.AddListener(OnInputSubmitted);
    }

    public void OnInputSubmitted(string userInput)
    {
        userInput = userInput.Trim().ToUpper();
        ProcessCommand(userInput, "LOCAL");
        inputField.text = "";
        inputField.ActivateInputField();
    }


    // Core parsing: accepts format LLN (like AA3)
    void ProcessCommand(string input, string username)
    {
        sudokuManager.ProcessInput("Me",input);
    }
}
