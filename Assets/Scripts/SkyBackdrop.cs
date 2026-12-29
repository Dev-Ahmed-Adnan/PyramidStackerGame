using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Gradient sky with a sun or stars, drawn behind everything. StackGame adds this for you.
/// It uses a UI canvas far from the camera, so it needs no extra material.
/// </summary>
[RequireComponent(typeof(StackGame))]
public class SkyBackdrop : MonoBehaviour
{
    private const int Steps = 64;
    private const int StarCount = 45;

    private StackGame game;
    private Texture2D gradient;
    private Texture2D discTexture;
    private Sprite disc;
    private Image sun;
    private CanvasGroup stars;

    private Color top, bottom, targetTop, targetBottom;
    private float targetStars;
    private bool fading;

    private void Awake()
    {
        game = GetComponent<StackGame>();
        Create();
    }

    private void OnEnable()
    {
        game.SiteStarted += OnSiteStarted;
    }

    private void OnDisable()
    {
        game.SiteStarted -= OnSiteStarted;
    }

    private void OnDestroy()
    {
        Destroy(gradient);
        Destroy(disc);
        Destroy(discTexture);
    }

    private void OnSiteStarted(SiteTheme theme, Transform site)
    {
        bool first = targetTop.a <= 0f;
        targetTop = theme.SkyTop;
        targetBottom = theme.SkyBottom;
        targetStars = theme.Look == SiteLook.Night ? 1f : 0f;
        fading = true;
        if (first) Show(1f);
    }

    private void Update()
    {
        if (fading) Show(3f * Time.deltaTime);
    }

    private void Show(float amount)
    {
        top = Color.Lerp(top, targetTop, amount);
        bottom = Color.Lerp(bottom, targetBottom, amount);
        stars.alpha = Mathf.Lerp(stars.alpha, targetStars, amount);

        float difference = Mathf.Abs(top.r - targetTop.r) + Mathf.Abs(top.g - targetTop.g) + Mathf.Abs(top.b - targetTop.b)
            + Mathf.Abs(bottom.r - targetBottom.r) + Mathf.Abs(bottom.g - targetBottom.g) + Mathf.Abs(bottom.b - targetBottom.b)
            + Mathf.Abs(stars.alpha - targetStars);
        if (difference < 0.01f) fading = false;

        for (int i = 0; i < Steps; i++) gradient.SetPixel(0, i, Color.Lerp(bottom, top, i / (Steps - 1f)));
        gradient.Apply();

        Color glow = Color.Lerp(bottom, Color.white, 0.6f);
        sun.color = new Color(glow.r, glow.g, glow.b, 0.75f);
    }

    private void Create()
    {
        GameObject canvasObject = new GameObject("Sky", typeof(Canvas), typeof(CanvasScaler));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = Camera.main;
        canvas.planeDistance = 250f; // CameraFollow draws up to 300
        canvas.sortingOrder = -100;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        gradient = new Texture2D(1, Steps, TextureFormat.RGBA32, false);
        gradient.wrapMode = TextureWrapMode.Clamp;
        RawImage sky = Stretch(canvasObject.transform, "Gradient").gameObject.AddComponent<RawImage>();
        sky.texture = gradient;
        sky.raycastTarget = false;

        disc = CreateDisc(128);
        sun = Dot(canvasObject.transform, "Sun", new Vector2(0.78f, 0.7f), 230f);

        RectTransform starRoot = Stretch(canvasObject.transform, "Stars");
        stars = starRoot.gameObject.AddComponent<CanvasGroup>();
        stars.alpha = 0f;
        for (int i = 0; i < StarCount; i++)
        {
            Vector2 place = new Vector2(Random.value, Random.Range(0.35f, 1f));
            Dot(starRoot, "Star", place, Random.Range(5f, 13f)).color = new Color(1f, 1f, 0.9f, Random.Range(0.4f, 1f));
        }
    }

    private static RectTransform Stretch(Transform parent, string name)
    {
        RectTransform box = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        box.SetParent(parent, false);
        box.anchorMin = Vector2.zero;
        box.anchorMax = Vector2.one;
        box.anchoredPosition = Vector2.zero;
        box.sizeDelta = Vector2.zero;
        return box;
    }

    private Image Dot(Transform parent, string name, Vector2 place, float size)
    {
        RectTransform box = Stretch(parent, name);
        box.anchorMin = place;
        box.anchorMax = place;
        box.sizeDelta = new Vector2(size, size);

        Image image = box.gameObject.AddComponent<Image>();
        image.sprite = disc;
        image.raycastTarget = false;
        return image;
    }

    private Sprite CreateDisc(int size)
    {
        discTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        discTexture.wrapMode = TextureWrapMode.Clamp;
        float radius = size / 2f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - radius;
                float dy = y + 0.5f - radius;
                float alpha = Mathf.Clamp01(radius - 1f - Mathf.Sqrt(dx * dx + dy * dy));
                discTexture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        discTexture.Apply();
        return Sprite.Create(discTexture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
    }
}
