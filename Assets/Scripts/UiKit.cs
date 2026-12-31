using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Small helpers that build UI pieces from code, a bit like Flutter widgets.
/// Positions are measured from the anchor, on a 1080 x 1920 design.
/// </summary>
public class UiKit
{
    public static readonly Color Dark = new Color(0.20f, 0.12f, 0.08f, 0.82f);
    public static readonly Color Card = new Color(0.23f, 0.14f, 0.10f, 0.95f);
    public static readonly Color Cream = new Color(1f, 0.96f, 0.88f, 1f);
    public static readonly Color Gold = new Color(1f, 0.78f, 0.25f, 1f);
    public static readonly Color Red = new Color(0.94f, 0.30f, 0.30f, 1f);
    public static readonly Color Green = new Color(0.20f, 0.58f, 0.40f, 1f);
    public static readonly Color Muted = new Color(0.45f, 0.33f, 0.25f, 1f);

    public static readonly Vector2 Top = new Vector2(0.5f, 1f);
    public static readonly Vector2 TopLeft = new Vector2(0f, 1f);
    public static readonly Vector2 TopRight = new Vector2(1f, 1f);
    public static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);
    public static readonly Vector2 Bottom = new Vector2(0.5f, 0f);

    private readonly Font font;
    private readonly FontStyle fontStyle;
    private readonly Sprite rounded;
    private readonly Sprite heart;
    private readonly Sprite circle;

    public UiKit(Font font)
    {
        if (font == null) font = Resources.Load<Font>("GameFont");
        fontStyle = font != null ? FontStyle.Normal : FontStyle.Bold; // GameFont is already heavy
        this.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        rounded = CreateRoundedSprite(64, 28);
        heart = CreateHeartSprite(96);
        circle = CreateRoundedSprite(64, 32);
    }

    /// <summary>Empty box. The anchor is also its pivot, so (0, -30) at Top means 30 below the top edge.</summary>
    public RectTransform Box(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
    {
        RectTransform box = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        box.SetParent(parent, false);
        box.anchorMin = anchor;
        box.anchorMax = anchor;
        box.pivot = anchor;
        box.anchoredPosition = position;
        box.sizeDelta = size;
        return box;
    }

    /// <summary>Empty box that fills its parent.</summary>
    public RectTransform Fill(Transform parent, string name)
    {
        RectTransform box = Box(parent, name, Middle, Vector2.zero, Vector2.zero);
        box.anchorMin = Vector2.zero;
        box.anchorMax = Vector2.one;
        return box;
    }

    public Image Panel(RectTransform box, Color color, bool blocksTaps)
    {
        Image image = box.gameObject.AddComponent<Image>();
        image.sprite = rounded;
        image.type = Image.Type.Sliced;
        image.color = color;
        image.raycastTarget = blocksTaps;
        return image;
    }

    public Text Label(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, int fontSize, Color color)
    {
        Text label = Box(parent, name, anchor, position, size).gameObject.AddComponent<Text>();
        label.font = font;
        label.fontSize = fontSize;
        label.fontStyle = fontStyle;
        label.alignment = TextAnchor.MiddleCenter;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.color = color;
        label.raycastTarget = false;
        return label;
    }

    public Image Heart(Transform parent, Vector2 anchor, Vector2 position, float size)
    {
        Image image = Box(parent, "Heart", anchor, position, new Vector2(size, size)).gameObject.AddComponent<Image>();
        image.sprite = heart;
        image.raycastTarget = false;
        return image;
    }

    /// <summary>Dark pill with a coin and a number. Returns the number's label.</summary>
    public Text CoinCounter(Transform parent, Vector2 anchor, Vector2 position)
    {
        RectTransform pill = Box(parent, "Coins", anchor, position, new Vector2(250f, 84f));
        Panel(pill, Dark, false);
        Image coin = Box(pill, "Coin", new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(50f, 50f)).gameObject.AddComponent<Image>();
        coin.sprite = circle;
        coin.color = Gold;
        coin.raycastTarget = false;
        return Label(pill, "Amount", new Vector2(1f, 0.5f), new Vector2(-14f, 0f), new Vector2(165f, 84f), 44, Cream);
    }

    /// <summary>Plain solid rectangle, used to draw simple icons.</summary>
    public void Bar(Transform parent, Vector2 position, Vector2 size, Color color)
    {
        Image image = Box(parent, "Bar", Middle, position, size).gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
    }

    /// <summary>Progress bar. Change the width of the returned box to fill it.</summary>
    public RectTransform Progress(Transform parent, Vector2 anchor, Vector2 position, float width)
    {
        RectTransform track = Box(parent, "Progress Track", anchor, position, new Vector2(width, 18f));
        Image back = track.gameObject.AddComponent<Image>();
        back.color = Muted;
        back.raycastTarget = false;

        RectTransform fill = Box(track, "Progress", new Vector2(0f, 0.5f), Vector2.zero, new Vector2(0f, 18f));
        Image front = fill.gameObject.AddComponent<Image>();
        front.color = Gold;
        front.raycastTarget = false;
        return fill;
    }

    /// <summary>Returns the button's label, so its text can change later.</summary>
    public Text Button(Transform parent, string text, Vector2 anchor, Vector2 position, Vector2 size, Color color, Color textColor, UnityAction onClick)
    {
        RectTransform box = Box(parent, text + " Button", anchor, position, size);
        Image image = Panel(box, color, true);

        Button button = box.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(() =>
        {
            // Otherwise pressing Space later would press this button again.
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            onClick();
        });

        Text label = Label(box, "Label", Middle, Vector2.zero, size, Mathf.RoundToInt(size.y * 0.38f), textColor);
        label.text = text;
        return label;
    }

    private static Sprite CreateHeartSprite(int size)
    {
        const int samples = 4; // checks 4 x 4 points per pixel for a smooth edge
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int inside = 0;
                for (int i = 0; i < samples * samples; i++)
                {
                    float u = ((x + (i % samples + 0.5f) / samples) / size - 0.5f) * 2.4f;
                    float v = ((y + (i / samples + 0.5f) / samples) / size - 0.5f) * 2.4f + 0.12f;
                    float a = u * u + v * v - 1f;
                    if (a * a * a - u * u * v * v * v <= 0f) inside++; // the classic heart curve
                }

                texture.SetPixel(x, y, new Color(1f, 1f, 1f, inside / (float)(samples * samples)));
            }
        }

        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), Middle);
    }

    private static Sprite CreateRoundedSprite(int size, int radius)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                // Distance from the nearest corner circle gives a smooth edge.
                float dx = Mathf.Max(radius - x - 0.5f, x + 0.5f - (size - radius), 0f);
                float dy = Mathf.Max(radius - y - 0.5f, y + 0.5f - (size - radius), 0f);
                float alpha = Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        texture.Apply();
        Vector4 border = new Vector4(radius, radius, radius, radius);
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), Middle, 100f, 0, SpriteMeshType.FullRect, border);
    }
}
