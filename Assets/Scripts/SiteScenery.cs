using UnityEngine;

/// <summary>
/// Builds the island, props and light for each site. StackGame adds this for you.
/// Tall props stay behind the pyramid and the sliding lanes stay empty.
/// </summary>
[RequireComponent(typeof(StackGame))]
public class SiteScenery : MonoBehaviour
{
    private const float GroundY = -0.3f;     // underside of the base block
    private const float IslandWidth = 16f;

    private static readonly Color Trunk = SiteThemes.Hex(0x9A6B42);
    private static readonly Color Leaf = SiteThemes.Hex(0x4F9A4A);
    private static readonly Color DarkLeaf = SiteThemes.Hex(0x2F6B5A);
    private static readonly Color Water = SiteThemes.Hex(0x3CB6C9);
    private static readonly Color Cloth = SiteThemes.Hex(0xC94F4F);
    private static readonly Color Lamp = SiteThemes.Hex(0xFFD36B);

    private StackGame game;
    private Light sun;
    private SiteTheme theme;
    private Transform parent;

    private void Awake()
    {
        game = GetComponent<StackGame>();
        sun = FindAnyObjectByType<Light>();
    }

    private void OnEnable()
    {
        game.SiteStarted += Build;
    }

    private void OnDisable()
    {
        game.SiteStarted -= Build;
    }

    private void Build(SiteTheme newTheme, Transform site)
    {
        theme = newTheme;
        parent = site;
        SetLight();
        BuildIsland();

        switch (theme.Look)
        {
            case SiteLook.Desert: BuildDesert(); break;
            case SiteLook.Dawn: BuildDawn(); break;
            case SiteLook.Storm: BuildStorm(); break;
            case SiteLook.Oasis: BuildOasis(); break;
            case SiteLook.Night: BuildNight(); break;
        }
    }

    private void SetLight()
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = theme.Ambient;
        RenderSettings.reflectionIntensity = 0.2f;

        if (sun == null) return;
        sun.color = theme.SunLight;
        sun.intensity = 1.15f;
        // Lights the left side of every block more than the right, so shapes read clearly.
        sun.transform.rotation = Quaternion.Euler(50f, 70f, 0f);
    }

    private void BuildIsland()
    {
        const float thickness = 0.8f;
        GameObject top = Prop(LowPoly.IslandTop(), 0f, 0f, -thickness / 2f, new Vector3(IslandWidth, thickness, IslandWidth), 0f, theme.Island);
        top.GetComponent<Collider>().enabled = true; // offcuts land on it
        Prop(LowPoly.IslandRock(), 0f, 0f, -thickness, new Vector3(IslandWidth, 6f, IslandWidth), 0f, theme.Rock);
    }

    // ---------- Sites. x and z are measured from the pyramid: +x +z is behind it, x = -z is beside it. ----------

    private void BuildDesert()
    {
        Palm(3.3f, 5.6f, 1.15f, 200f, Leaf);
        Palm(4.3f, 4.6f, 0.85f, 20f, Leaf);
        Palm(5.9f, 3.1f, 1f, 300f, Leaf);
        Dune(-3.6f, 5.0f, 1.7f, 0.5f);
        Dune(5.2f, -3.7f, 1.6f, 0.45f);
        Rock(3.0f, -3.1f, 0.35f);
        Rock(-3.2f, 3.0f, 0.28f);
        Rock(-3.4f, -4.4f, 0.4f);
        Cloud(7.5f, 10.5f, 0.5f, 0.8f);
        Cloud(10.8f, 7.6f, 5f, 1f);
    }

    private void BuildDawn()
    {
        Obelisk(3.2f, 5.6f, 1.05f);
        Obelisk(5.6f, 3.2f, 1.05f);
        Dune(-3.8f, 4.8f, 1.6f, 0.45f);
        Dune(4.8f, -3.8f, 1.6f, 0.45f);
        Rock(-3.1f, 3.0f, 0.3f);
        Rock(-4.2f, -3.4f, 0.35f);
        Reeds(3.0f, -3.1f, 1f, Leaf);
        Cloud(7.5f, 10.5f, 0.5f, 0.8f);
        Cloud(10.8f, 7.6f, 5f, 1f);
    }

    private void BuildStorm()
    {
        Column(3.2f, 5.7f, 1.35f);
        Column(4.4f, 4.5f, 0.75f);
        Column(5.8f, 3.2f, 1.2f);
        Dune(-3.9f, 4.4f, 1.9f, 0.7f);
        Dune(4.6f, -4.0f, 1.8f, 0.65f);
        Dune(-4.0f, -4.0f, 1.5f, 0.4f);
        Rock(3.0f, -3.0f, 0.38f);
        Rock(-3.0f, 3.0f, 0.3f);
    }

    private void BuildOasis()
    {
        Prop(LowPoly.Pool(), 4.7f, 4.7f, 0f, new Vector3(2.1f, 1f, 1.7f), 45f, Water);
        Palm(3.0f, 6.2f, 1.15f, 190f, Leaf);
        Palm(6.4f, 2.9f, 1.05f, 330f, Leaf);
        Palm(5.9f, 4.9f, 0.8f, 90f, DarkLeaf);
        Reeds(3.0f, 4.3f, 1.2f, DarkLeaf);
        Reeds(4.4f, 2.9f, 1f, DarkLeaf);
        Bush(3.1f, -3.2f, 0.5f);
        Bush(-3.3f, 3.1f, 0.42f);
        Bush(-4.3f, -3.5f, 0.45f);
        Rock(-3.6f, 4.2f, 0.35f);
        Cloud(7.5f, 10.5f, 0.5f, 0.8f);
        Cloud(10.8f, 7.6f, 5f, 1f);
    }

    private void BuildNight()
    {
        Tent(3.4f, 5.4f, 1.15f);
        Tent(5.5f, 3.3f, 0.95f);
        Palm(5.0f, 5.4f, 1.1f, 160f, DarkLeaf);
        LampPost(3.0f, -3.0f);
        LampPost(-3.0f, 3.0f);
        Dune(-4.2f, 4.7f, 1.4f, 0.4f);
        Dune(5.0f, -4.0f, 1.4f, 0.4f);
        Rock(-3.6f, -4.0f, 0.35f);
    }

    // ---------- Props ----------

    private void Palm(float x, float z, float size, float turn, Color leaves)
    {
        Prop(LowPoly.PalmTrunk(), x, z, 0f, Vector3.one * size, turn, Trunk);

        // The leaves sit on the tip of the leaning trunk.
        Vector3 tip = Quaternion.Euler(0f, turn, 0f) * new Vector3(LowPoly.PalmLean, 0f, 0f) * size;
        Prop(LowPoly.PalmLeaves(), x + tip.x, z + tip.z, LowPoly.PalmHeight * size, Vector3.one * size, turn, leaves);
    }

    private void Obelisk(float x, float z, float size)
    {
        Prop(LowPoly.Obelisk(), x, z, 0f, Vector3.one * size, 0f, theme.LowBlock);
        Prop(LowPoly.Point(), x, z, 2.7f * size, new Vector3(0.24f, 0.4f, 0.24f) * size, 0f, game.Gold);
    }

    private void Column(float x, float z, float height)
    {
        Prop(LowPoly.Column(), x, z, 0f, new Vector3(1.1f, height, 1.1f), x * 40f, theme.LowBlock);
    }

    private void Tent(float x, float z, float size)
    {
        Prop(LowPoly.Point(), x, z, 0f, new Vector3(1.15f, 1.3f, 1.15f) * size, 0f, Cloth);
        Prop(LowPoly.Dome(), x, z, 1.25f * size, Vector3.one * 0.1f, 0f, Lamp);
    }

    private void LampPost(float x, float z)
    {
        Prop(LowPoly.Column(), x, z, 0f, new Vector3(0.35f, 0.45f, 0.35f), 0f, Trunk);
        Prop(LowPoly.Dome(), x, z, 0.78f, new Vector3(0.18f, 0.28f, 0.18f), 0f, Lamp);
    }

    private void Dune(float x, float z, float size, float height)
    {
        Prop(LowPoly.Dome(), x, z, -0.02f, new Vector3(size, height, size * 0.65f), 45f, theme.Island);
    }

    private void Bush(float x, float z, float size)
    {
        Prop(LowPoly.Dome(), x, z, 0f, Vector3.one * size, x * 50f, Leaf);
        Prop(LowPoly.Dome(), x + size * 0.8f, z - size * 0.8f, 0f, Vector3.one * size * 0.7f, z * 50f, DarkLeaf);
    }

    private void Rock(float x, float z, float size)
    {
        Prop(LowPoly.Boulder(), x, z, 0f, new Vector3(size, size * 0.8f, size), x * 70f, theme.Rock);
    }

    private void Reeds(float x, float z, float size, Color color)
    {
        Prop(LowPoly.Reeds(), x, z, 0f, Vector3.one * size, x * 60f, color);
    }

    private void Cloud(float x, float z, float y, float size)
    {
        Color color = Color.Lerp(theme.SkyBottom, Color.white, 0.7f);
        Prop(LowPoly.Dome(), x, z, y, new Vector3(1.5f, 0.8f, 1f) * size, 135f, color);
        Prop(LowPoly.Dome(), x - 1.1f * size, z + 1.1f * size, y, new Vector3(1f, 0.5f, 0.8f) * size, 135f, color);
        Prop(LowPoly.Dome(), x + 1.1f * size, z - 1.1f * size, y, new Vector3(1.1f, 0.6f, 0.8f) * size, 135f, color);
    }

    private GameObject Prop(Mesh mesh, float x, float z, float y, Vector3 scale, float turn, Color color)
    {
        Vector3 position = game.Site + new Vector3(x, GroundY + y, z);
        return game.CreateProp(mesh, position, Quaternion.Euler(0f, turn, 0f), scale, color, parent);
    }
}
