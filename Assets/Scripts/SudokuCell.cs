// SudokuCell.cs
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SudokuCell : MonoBehaviour
{
    public int row;
    public int col;
    public TMP_Text numberText;
    public Button button;

    private int currentValue = 0;
    private bool isEditable = true;

    public bool IsEditable => isEditable;
    public int CurrentValue => currentValue;

    public void SetValue(int value, bool editable)
    {
        currentValue = value;
        numberText.text = value == 0 ? "" : value.ToString();
        isEditable = editable;
        if (button) button.interactable = editable;
    }

    // Called when clicked (optional)
    public void OnCellClicked()
    {
        if (!isEditable) return;
        currentValue = (currentValue % 9) + 1;
        numberText.text = currentValue.ToString();
    }
}
