using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SudokuCell : MonoBehaviour
{
    public int row;
    public int col;

    public TextMeshProUGUI valueText;
    public Image background;

    public bool IsEditable { get; private set; }
    public int CurrentValue { get; private set; }

    public void SetValue(int value, bool editable)
    {
        CurrentValue = value;
        IsEditable = editable;

        valueText.text = value == 0 ? "" : value.ToString();

        // Reset background to white
        background.color = Color.clear;
    }
    public void ResetColor()
    {
        background.color = Color.clear;
    }
    public void SetCorrectColor()
    {
        background.color = Color.green;
        IsEditable = false;
    }

    public void SetWrongColor()
    {
        background.color = Color.red;
    }
}
