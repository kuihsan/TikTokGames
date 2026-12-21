using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RawImage))]
public class SourceTextureRgbAnimator : MonoBehaviour
{
    public enum RevealMode { LeftToRight, TopToBottom, RadialSweep }

    [Header("Source & Animation")]
    [SerializeField] private Texture sourceTexture;
    [SerializeField] private RevealMode revealMode = RevealMode.LeftToRight;
    [SerializeField] private float secondsPerChannel = 1.2f;
    [SerializeField] private float pauseBetweenChannels = 0.35f;
    [SerializeField][Range(0.01f, 0.4f)] private float edgeSoftness = 0.08f;
    [SerializeField] private bool loop = true;

    [Header("Brush")]
    [SerializeField] private Image brushImage;
    [SerializeField] private float brushBobDuration = 0.35f;

    private RawImage _rawImage;
    private Tweener _brushBobTween;
    private float _brushBobOffset;
    private Texture2D _readableSource;
    private Texture2D _canvas;
    private Color[] _sourcePixels;
    private Color[] _canvasPixels;
    private Texture2D CopyToReadableTexture(Texture source)
    {
        RenderTexture rt = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32);
        RenderTexture previous = RenderTexture.active;

        try
        {
            Graphics.Blit(source, rt);
            RenderTexture.active = rt;

            Texture2D readable = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false)
            {
                filterMode = source.filterMode,
                wrapMode = source.wrapMode
            };
            readable.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            readable.Apply(false, false);
            return readable;
        }
        finally
        {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(rt);
        }
    }
    private void Awake()
    {
        _rawImage = GetComponent<RawImage>();
        if (brushImage != null)
            brushImage.enabled = false;

        if (sourceTexture == null) return;

        _readableSource = CopyToReadableTexture(sourceTexture);

        int w = _readableSource.width;
        int h = _readableSource.height;

        _sourcePixels = _readableSource.GetPixels();
        _canvasPixels = new Color[w * h];

        _canvas = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = sourceTexture.filterMode,
            wrapMode = TextureWrapMode.Clamp
        };

        _rawImage.texture = _canvas;
    }

    private void Start()
    {
        if (_readableSource != null)
        {
            StartBrushAnimation();
            StartCoroutine(AnimateRgbReveal());
        }
    }

    private void StartBrushAnimation()
    {
        if (brushImage == null)
            return;

        _brushBobTween = DOTween.To(
                () => _brushBobOffset,
                value => _brushBobOffset = value,
                1f,
                Mathf.Max(0.01f, brushBobDuration))
            .From(-1f)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo)
            .SetUpdate(true);
    }

    private IEnumerator AnimateRgbReveal()
    {
        do
        {
            ClearCanvas();

            yield return AnimateChannel(0, secondsPerChannel); // R
            yield return new WaitForSeconds(pauseBetweenChannels);

            yield return AnimateChannel(1, secondsPerChannel); // G
            yield return new WaitForSeconds(pauseBetweenChannels);

            yield return AnimateChannel(2, secondsPerChannel); // B

            if (loop)
                yield return new WaitForSeconds(1.2f);
        } while (loop);
    }

    private void ClearCanvas()
    {
        for (int i = 0; i < _canvasPixels.Length; i++)
            _canvasPixels[i] = new Color(0f, 0f, 0f, _sourcePixels[i].a);

        _canvas.SetPixels(_canvasPixels);
        _canvas.Apply(false);
    }

    private IEnumerator AnimateChannel(int channelIndex, float duration)
    {
        int w = _readableSource.width;
        int h = _readableSource.height;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            UpdateBrushPosition(progress);

            for (int y = 0; y < h; y++)
            {
                float ny = h > 1 ? y / (float)(h - 1) : 0f;
                for (int x = 0; x < w; x++)
                {
                    float nx = w > 1 ? x / (float)(w - 1) : 0f;
                    float mask = ComputeRevealMask(nx, ny, progress);

                    int idx = y * w + x;
                    Color src = _sourcePixels[idx];
                    Color dst = _canvasPixels[idx];

                    float targetChannel = channelIndex == 0 ? src.r : (channelIndex == 1 ? src.g : src.b);
                    float currentChannel = channelIndex == 0 ? dst.r : (channelIndex == 1 ? dst.g : dst.b);

                    // Keep the highest revealed value so the pass stays drawn
                    float nextVal = Mathf.Max(currentChannel, targetChannel * mask);

                    if (channelIndex == 0) dst.r = nextVal;
                    else if (channelIndex == 1) dst.g = nextVal;
                    else dst.b = nextVal;

                    dst.a = src.a;
                    _canvasPixels[idx] = dst;
                }
            }

            _canvas.SetPixels(_canvasPixels);
            _canvas.Apply(false);
            yield return null;
        }
    }

    private void UpdateBrushPosition(float progress)
    {
        if (brushImage == null)
            return;

        Vector2 normalizedPosition;
        switch (revealMode)
        {
            case RevealMode.TopToBottom:
                normalizedPosition = new Vector2(0.5f, 1f - progress);
                break;
            case RevealMode.RadialSweep:
                float angle = progress * Mathf.PI * 2f - Mathf.PI;
                normalizedPosition = new Vector2(
                    0.5f + Mathf.Cos(angle) * 0.5f,
                    0.5f + Mathf.Sin(angle) * 0.5f);
                break;
            default:
                normalizedPosition = new Vector2(progress, 0.5f);
                break;
        }

        if (revealMode != RevealMode.TopToBottom)
            normalizedPosition.y = Mathf.InverseLerp(-1f, 1f, _brushBobOffset);

        RectTransform imageTransform = _rawImage.rectTransform;
        Rect imageRect = imageTransform.rect;
        Vector3 localPosition = new Vector3(
            imageRect.xMin + normalizedPosition.x * imageRect.width,
            imageRect.yMin + normalizedPosition.y * imageRect.height,
            0f);

        brushImage.rectTransform.position = imageTransform.TransformPoint(localPosition);
        brushImage.enabled = true;
    }

    private float ComputeRevealMask(float nx, float ny, float progress)
    {
        float coord;
        switch (revealMode)
        {
            case RevealMode.TopToBottom:
                coord = 1f - ny;
                break;
            case RevealMode.RadialSweep:
                float angle = Mathf.Atan2(ny - 0.5f, nx - 0.5f) + Mathf.PI; // [0..2PI]
                coord = angle / (Mathf.PI * 2f);
                break;
            default: // LeftToRight
                coord = nx;
                break;
        }
        float edge = Mathf.Clamp01((progress - coord + edgeSoftness) / (edgeSoftness * 2f));
        return edge;
        // return Mathf.SmoothStep(progress - edgeSoftness, progress + edgeSoftness, 1f - Mathf.Abs(coord - progress) * 0f - (coord > progress ? 1f : 0f))
        // + (coord <= progress ? 1f - Mathf.Clamp01((progress - coord) / Mathf.Max(0.0001f, edgeSoftness)) * 0f : 0f);
    }

    private void OnDestroy()
    {
        if (_brushBobTween != null)
            _brushBobTween.Kill();
        if (_canvas != null) Destroy(_canvas);
        if (_readableSource != null) Destroy(_readableSource);
    }
}