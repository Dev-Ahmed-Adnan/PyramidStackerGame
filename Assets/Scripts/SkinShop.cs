using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Shop screen: one card per skin, with a small pyramid drawn in its colours.</summary>
public class SkinShop
{
    private readonly GameObject root;
    private readonly Text coins;
    private readonly Text[] buttonLabels;
    private readonly Image[] buttonImages;
    private readonly Action onBought;

    public bool IsOpen { get { return root.activeSelf; } }

    public SkinShop(UiKit kit, Transform parent, Action onClose, Action onBought)
    {
        this.onBought = onBought;
        RectTransform screen = kit.Fill(parent, "Skin Shop");
        root = screen.gameObject;

        // Bigger than the safe area, so it also covers the space around the camera cutout.
        RectTransform background = kit.Fill(screen, "Background");
        background.sizeDelta = new Vector2(400f, 800f);
        kit.Panel(background, UiKit.Card, true);

        kit.Label(screen, "Title", UiKit.TopLeft, new Vector2(50f, -30f), new Vector2(560f, 84f), 62, UiKit.Gold).text = "Block skins";
        coins = kit.CoinCounter(screen, UiKit.TopRight, new Vector2(-30f, -30f));

        BlockSkin[] skins = BlockSkins.All;
        buttonLabels = new Text[skins.Length];
        buttonImages = new Image[skins.Length];
        for (int i = 0; i < skins.Length; i++) CreateCard(kit, screen, i);

        kit.Button(screen, "Back", UiKit.Bottom, new Vector2(0f, 60f), new Vector2(700f, 120f), UiKit.Muted, UiKit.Cream, () => onClose());
        root.SetActive(false);
    }

    public void Open()
    {
        root.SetActive(true);
        Refresh();
    }

    public void Close()
    {
        root.SetActive(false);
    }

    private void CreateCard(UiKit kit, Transform screen, int index)
    {
        BlockSkin skin = BlockSkins.All[index];
        float x = index % 2 == 0 ? -245f : 245f;
        float y = -160f - index / 2 * 465f;

        RectTransform card = kit.Box(screen, skin.Name, UiKit.Top, new Vector2(x, y), new Vector2(470f, 445f));
        kit.Panel(card, UiKit.Dark, false);
        DrawPyramid(kit, card, skin);
        kit.Label(card, "Name", UiKit.Top, new Vector2(0f, -255f), new Vector2(450f, 50f), 42, UiKit.Cream).text = skin.Name;

        Text label = kit.Button(card, "Choose", UiKit.Bottom, new Vector2(0f, 25f), new Vector2(400f, 100f), UiKit.Gold, UiKit.Card, () => Choose(skin));
        buttonLabels[index] = label;
        buttonImages[index] = label.transform.parent.GetComponent<Image>();
    }

    private static void DrawPyramid(UiKit kit, Transform card, BlockSkin skin)
    {
        const int layers = 6;
        SiteTheme site = SiteThemes.For(1);
        for (int i = 0; i < layers; i++)
        {
            Vector2 position = new Vector2(0f, 5f + i * 30f);
            kit.Bar(card, position, new Vector2(330f - i * 46f, 30f), skin.ColorFor(i, i / (layers - 1f), site));
        }

        kit.Bar(card, new Vector2(0f, 5f + layers * 30f - 4f), new Vector2(36f, 22f), UiKit.Gold);
    }

    // Buys the skin if needed, then puts it on.
    private void Choose(BlockSkin skin)
    {
        bool owned = PlayerProgress.Owns(skin);
        if (!PlayerProgress.Buy(skin)) return;

        PlayerProgress.Select(skin);
        if (!owned) onBought();
        Refresh();
    }

    private void Refresh()
    {
        coins.text = PlayerProgress.Coins.ToString();
        BlockSkin selected = PlayerProgress.SelectedSkin;

        for (int i = 0; i < BlockSkins.All.Length; i++)
        {
            BlockSkin skin = BlockSkins.All[i];
            bool owned = PlayerProgress.Owns(skin);
            bool affordable = PlayerProgress.Coins >= skin.Price;

            string text = skin.Price + " coins";
            if (skin == selected) text = "Selected";
            else if (owned) text = "Use";

            bool active = skin != selected && (owned || affordable);
            buttonLabels[i].text = text;
            buttonLabels[i].color = active ? UiKit.Card : UiKit.Cream;
            buttonImages[i].color = active ? UiKit.Gold : UiKit.Muted;
        }
    }
}
