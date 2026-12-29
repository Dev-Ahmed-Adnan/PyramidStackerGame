using UnityEngine;

/// <summary>A look for the pyramid's blocks.</summary>
public class BlockSkin
{
    public string Id;        // saved on the device, so never change it after release
    public string Name;
    public int Price;
    public bool UsesSiteColors;
    public bool Striped;     // alternate the two colours instead of fading between them
    public Color Low, High;

    /// <param name="layer">0 is the base block.</param>
    /// <param name="height">0 at the base, 1 at the top.</param>
    public Color ColorFor(int layer, float height, SiteTheme site)
    {
        Color low = UsesSiteColors ? site.LowBlock : Low;
        Color high = UsesSiteColors ? site.HighBlock : High;
        if (Striped) return layer % 2 == 0 ? low : high;
        return Color.Lerp(low, high, height);
    }
}

/// <summary>Everything the skin shop sells, cheapest first.</summary>
public static class BlockSkins
{
    public static readonly BlockSkin[] All =
    {
        new BlockSkin { Id = "site", Name = "Site Stone", Price = 0, UsesSiteColors = true },
        Skin("granite", "Red Granite", 60, 0xE59A8C, 0x8E2F35, false),
        Skin("lapis", "Lapis", 120, 0x7FB0F0, 0x1E3FA0, false),
        Skin("malachite", "Malachite", 200, 0x9FE0B0, 0x0F6B4C, true),
        Skin("obsidian", "Obsidian", 320, 0x6B6480, 0x1B1824, false),
        Skin("pharaoh", "Pharaoh", 500, 0xF7C843, 0x2347A8, true)
    };

    public static BlockSkin Find(string id)
    {
        foreach (BlockSkin skin in All)
            if (skin.Id == id) return skin;
        return All[0];
    }

    private static BlockSkin Skin(string id, string name, int price, int low, int high, bool striped)
    {
        return new BlockSkin
        {
            Id = id, Name = name, Price = price, Striped = striped,
            Low = SiteThemes.Hex(low), High = SiteThemes.Hex(high)
        };
    }
}
