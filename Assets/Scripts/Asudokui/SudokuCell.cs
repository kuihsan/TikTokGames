using TMPro;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class SudokuCell : MonoBehaviour
{
    public int row;
    public int col;

    public GameObject statusGO;
    public Image statusImage;
    public Sprite correctSprite;
    public Sprite wrongSprite;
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
        statusGO.SetActive(false);
    }
    public void SetCorrectColor(RectTransform LBRect)
    {
        statusGO.SetActive(true);
        statusImage.sprite = correctSprite;
        statusGO.GetComponent<RectTransform>().DOMove(LBRect.position, 1f).OnComplete(() => {
            statusGO.SetActive(false);
            statusGO.GetComponent<RectTransform>().localPosition = Vector3.zero;
            background.color = Color.green;
        });
        IsEditable = false;
    }

    public void SetWrongColor()
    {
        statusGO.SetActive(true);
        statusImage.sprite = wrongSprite;
        statusGO.GetComponent<RectTransform>().DOShakePosition(0.5f, 10f).OnComplete(() => {
            statusGO.SetActive(false);
            statusGO.GetComponent<RectTransform>().localPosition = Vector3.zero;
            background.color = Color.red;
        });
    }
}
