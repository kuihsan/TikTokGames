using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using System.Collections;

public class ScoreScroller : MonoBehaviour
{
    public ScrollRect scrollRect;      // assign in inspector
    public float scrollDuration = 5f;  // speed of scrolling

    public void RefreshAndScroll()
    {
        StartCoroutine(AutoScrollLeaderboard());
    }

    private IEnumerator AutoScrollLeaderboard()
    {
        yield return null; // wait 1 frame so layout updates

        // Force layout update to get correct height
        Canvas.ForceUpdateCanvases();

        // Start from top
        scrollRect.verticalNormalizedPosition = 1f;

        // Animate to bottom using DOTween
        scrollRect
            .DOVerticalNormalizedPos(0f, scrollDuration)
            .SetEase(Ease.InOutSine).SetLoops(-1);
    }
}
