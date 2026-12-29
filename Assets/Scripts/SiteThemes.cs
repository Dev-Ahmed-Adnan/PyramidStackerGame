using UnityEngine;

public enum SiteLook { Desert, Dawn, Storm, Oasis, Night }

/// <summary>Colours and light for one building site.</summary>
public class SiteTheme
{
    public SiteLook Look;
    public Color LowBlock, HighBlock;   // bottom and top layers of the pyramid
    public Color Island, Rock;
    public Color SkyTop, SkyBottom;
    public Color SunLight, Ambient;
}

/// <summary>The five looks, in the order the player meets them.</summary>
public static class SiteThemes
{
    private static readonly SiteTheme[] All =
    {
        new SiteTheme
        {
            Look = SiteLook.Desert,
            LowBlock = Hex(0xEDC985), HighBlock = Hex(0xC96B40),
            Island = Hex(0xF2D9A0), Rock = Hex(0xB07A4E),
            SkyTop = Hex(0x5DB7DE), SkyBottom = Hex(0xFBE7C0),
            SunLight = Hex(0xFFF1D6), Ambient = Hex(0x7F7C86)
        },
        new SiteTheme
        {
            Look = SiteLook.Dawn,
            LowBlock = Hex(0xFBC19A), HighBlock = Hex(0xB8485C),
            Island = Hex(0xF6C9A4), Rock = Hex(0x9A5A5C),
            SkyTop = Hex(0x7A6BB5), SkyBottom = Hex(0xFFB38A),
            SunLight = Hex(0xFFDCC0), Ambient = Hex(0x8A7488)
        },
        new SiteTheme
        {
            Look = SiteLook.Storm,
            LowBlock = Hex(0xE3B469), HighBlock = Hex(0x85492B),
            Island = Hex(0xD9B06C), Rock = Hex(0x805232),
            SkyTop = Hex(0x5F7F85), SkyBottom = Hex(0xE8D3A0),
            SunLight = Hex(0xFFE0AC), Ambient = Hex(0x857463)
        },
        new SiteTheme
        {
            Look = SiteLook.Oasis,
            LowBlock = Hex(0xF3DFB0), HighBlock = Hex(0xE5734F),
            Island = Hex(0xA9C76B), Rock = Hex(0x9A7448),
            SkyTop = Hex(0x35A7B8), SkyBottom = Hex(0xD8F3DC),
            SunLight = Hex(0xFFF6DC), Ambient = Hex(0x76858A)
        },
        new SiteTheme
        {
            Look = SiteLook.Night,
            LowBlock = Hex(0xC3BDF2), HighBlock = Hex(0x6A55BE),
            Island = Hex(0x565C94), Rock = Hex(0x3E3C66),
            SkyTop = Hex(0x12163A), SkyBottom = Hex(0x4B4A8C),
            SunLight = Hex(0xD5DCFF), Ambient = Hex(0x6E70A0)
        }
    };

    public static SiteTheme For(int pyramidNumber)
    {
        return All[(pyramidNumber - 1) % All.Length];
    }

    public static Color Hex(int rgb)
    {
        return new Color((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f);
    }
}
