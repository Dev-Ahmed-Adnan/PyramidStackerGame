using UnityEngine;

/// <summary>Coins and skins the player owns, saved on the device.</summary>
public static class PlayerProgress
{
    private const string CoinsKey = "Coins";
    private const string SkinKey = "SelectedSkin";
    private const string OwnedPrefix = "Skin_";

    public static int Coins
    {
        get { return PlayerPrefs.GetInt(CoinsKey, 0); }
    }

    public static void AddCoins(int amount)
    {
        PlayerPrefs.SetInt(CoinsKey, Coins + amount);
        PlayerPrefs.Save();
    }

    public static BlockSkin SelectedSkin
    {
        get { return BlockSkins.Find(PlayerPrefs.GetString(SkinKey, "")); }
    }

    public static bool Owns(BlockSkin skin)
    {
        return skin.Price == 0 || PlayerPrefs.GetInt(OwnedPrefix + skin.Id, 0) == 1;
    }

    /// <summary>Returns false when the player cannot afford it.</summary>
    public static bool Buy(BlockSkin skin)
    {
        if (Owns(skin)) return true;
        if (Coins < skin.Price) return false;

        PlayerPrefs.SetInt(CoinsKey, Coins - skin.Price);
        PlayerPrefs.SetInt(OwnedPrefix + skin.Id, 1);
        PlayerPrefs.Save();
        return true;
    }

    public static void Select(BlockSkin skin)
    {
        if (!Owns(skin)) return;
        PlayerPrefs.SetString(SkinKey, skin.Id);
        PlayerPrefs.Save();
    }
}
