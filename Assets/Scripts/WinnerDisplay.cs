// WinnerDisplay.cs
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

public class WinnerDisplay : MonoBehaviour
{
    public Image winnerImageUI;
    public TMP_Text winnerNameText;
    public TMP_Text winnerScoreText;

    // tracks current top score shown
    private int currentTopScore = -1;

    // Call when someone becomes top (or to manually show)
    // profileUrl can be empty
    public void UpdatePotentialWinner(string username, string nickname, string profileUrl, int score)
    {
        // Only update if this player now has top score strictly greater than current shown
        if (score > currentTopScore)
        {
            currentTopScore = score;
            StartCoroutine(ShowWinner(username, nickname, profileUrl, score));
        }
    }

    IEnumerator ShowWinner(string username, string nickname, string profileUrl, int score)
    {
        winnerNameText.text = !string.IsNullOrEmpty(nickname) ? nickname : username;
        winnerScoreText.text = $"Score: {score}";

        if (!string.IsNullOrEmpty(profileUrl))
        {
            using (UnityWebRequest req = UnityWebRequestTexture.GetTexture(profileUrl))
            {
                yield return req.SendWebRequest();
#if UNITY_2020_1_OR_NEWER
                if (req.result == UnityWebRequest.Result.Success)
#else
                if (!req.isNetworkError && !req.isHttpError)
#endif
                {
                    Texture2D tex = DownloadHandlerTexture.GetContent(req);
                    Sprite s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
                    winnerImageUI.sprite = s;
                }
                else
                {
                    Debug.LogWarning("Failed to download profile image: " + req.error);
                }
            }
        }

        // show animation / popup (you can customize)
        // ensure the popup GameObject is active (hook this script to the popup)
        transform.gameObject.SetActive(true);

        // auto-hide after 6 seconds
        yield return new WaitForSeconds(6f);
        transform.gameObject.SetActive(false);
    }
}
