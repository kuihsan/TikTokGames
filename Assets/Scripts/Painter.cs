using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(RawImage))]
public class RgbUiPainter : MonoBehaviour, IPointerDownHandler, IDragHandler
{
    public enum Channel { Red, Green, Blue }

    [Header("Canvas & Brush")]
    [SerializeField] private int width = 512;
    [SerializeField] private int height = 512;
    [SerializeField] private int brushRadius = 18;
    [Range(0f, 1f)]
    [SerializeField] private float brushStrength = 1f;
    [SerializeField] private Channel activeChannel = Channel.Red;

    private RawImage _rawImage;
    private Texture2D _texture;
    private Color[] _pixels;

    private void Awake()
    {
        _rawImage = GetComponent<RawImage>();

        _texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        _pixels = new Color[width * height];
        ClearCanvas();

        _rawImage.texture = _texture;
    }

    private void Update()
    {
        // Quick workflow: paint R (1), then G (2), then B (3)
        if (Input.GetKeyDown(KeyCode.Alpha1)) activeChannel = Channel.Red;
        if (Input.GetKeyDown(KeyCode.Alpha2)) activeChannel = Channel.Green;
        if (Input.GetKeyDown(KeyCode.Alpha3)) activeChannel = Channel.Blue;
        if (Input.GetKeyDown(KeyCode.C)) ClearCanvas();
    }

    public void SetChannelRed() => activeChannel = Channel.Red;
    public void SetChannelGreen() => activeChannel = Channel.Green;
    public void SetChannelBlue() => activeChannel = Channel.Blue;

    public void ClearCanvas()
    {
        for (int i = 0; i < _pixels.Length; i++)
            _pixels[i] = new Color(0f, 0f, 0f, 1f); // Black RGB, opaque alpha

        _texture.SetPixels(_pixels);
        _texture.Apply(false);
    }

    public void OnPointerDown(PointerEventData eventData) => PaintAtPointer(eventData);
    public void OnDrag(PointerEventData eventData) => PaintAtPointer(eventData);

    private void PaintAtPointer(PointerEventData eventData)
    {
        RectTransform rect = _rawImage.rectTransform;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                rect, eventData.position, eventData.pressEventCamera, out Vector2 localPoint))
            return;

        // Convert local UI coordinates to normalized [0..1] UV
        Rect r = rect.rect;
        float u = (localPoint.x - r.x) / r.width;
        float v = (localPoint.y - r.y) / r.height;

        if (u < 0f || u > 1f || v < 0f || v > 1f) return;

        int cx = Mathf.FloorToInt(u * width);
        int cy = Mathf.FloorToInt(v * height);

        PaintCircle(cx, cy);
        _texture.SetPixels(_pixels);
        _texture.Apply(false);
    }

    private void PaintCircle(int cx, int cy)
    {
        int rSq = brushRadius * brushRadius;

        int minX = Mathf.Max(0, cx - brushRadius);
        int maxX = Mathf.Min(width - 1, cx + brushRadius);
        int minY = Mathf.Max(0, cy - brushRadius);
        int maxY = Mathf.Min(height - 1, cy + brushRadius);

        for (int y = minY; y <= maxY; y++)
        {
            int dy = y - cy;
            for (int x = minX; x <= maxX; x++)
            {
                int dx = x - cx;
                int distSq = dx * dx + dy * dy;
                if (distSq > rSq) continue;

                // Soft falloff so overlapping R/G/B strokes blend nicely
                float falloff = 1f - Mathf.Sqrt(distSq) / brushRadius;
                float add = falloff * brushStrength;

                int idx = y * width + x;
                Color c = _pixels[idx];

                switch (activeChannel)
                {
                    case Channel.Red: c.r = Mathf.Clamp01(c.r + add); break;
                    case Channel.Green: c.g = Mathf.Clamp01(c.g + add); break;
                    case Channel.Blue: c.b = Mathf.Clamp01(c.b + add); break;
                }

                c.a = 1f;
                _pixels[idx] = c;
            }
        }
    }

    private void OnDestroy()
    {
        if (_texture != null) Destroy(_texture);
    }

    public void PaintAtPixel(int cx, int cy)
    {
        PaintCircle(cx, cy);
        _texture.SetPixels(_pixels);
        _texture.Apply(false);
    }

    public void PaintLine(Vector2Int start, Vector2Int end, int steps = 0)
    {
        int dist = Mathf.CeilToInt(Vector2Int.Distance(start, end));
        int count = Mathf.Max(1, steps > 0 ? steps : dist / Mathf.Max(1, brushRadius / 3));

        for (int i = 0; i <= count; i++)
        {
            float t = i / (float)count;
            int x = Mathf.RoundToInt(Mathf.Lerp(start.x, end.x, t));
            int y = Mathf.RoundToInt(Mathf.Lerp(start.y, end.y, t));
            PaintCircle(x, y);
        }

        _texture.SetPixels(_pixels);
        _texture.Apply(false);
    }

    public int Width => width;
    public int Height => height;
}