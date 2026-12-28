using System;
using UnityEngine;
using UnityEngine.InputSystem;

public enum DropKind { Placed, Cut, Perfect, Capstone, Miss }

/// <summary>Runs the game: input, building pyramids, slicing, score and restart.</summary>
public class StackGame : MonoBehaviour
{
    public enum GameState { Ready, Playing, Celebrating, GameOver }

    [Header("Setup")]
    [SerializeField] private GameObject blockPrefab;

    [Header("Block")]
    [SerializeField] private float baseSize = 4f;
    [SerializeField] private float blockHeight = 0.6f;

    [Header("Pyramid")]
    [SerializeField] private int firstPyramidLayers = 8;
    [SerializeField] private int extraLayersPerPyramid = 2;
    [SerializeField] private int maxLayers = 16;
    [SerializeField] private float topBlockSize = 1.2f;
    [SerializeField] private float capstoneHeight = 0.9f;
    [SerializeField] private int capstoneBonus = 5;
    [SerializeField] private float celebrationTime = 1.8f;
    [SerializeField] private float siteSpacing = 16f;

    [Header("Difficulty")]
    [SerializeField] private float startSpeed = 4f;
    [SerializeField] private float speedPerBlock = 0.08f;
    [SerializeField] private float maxSpeed = 10f;
    [SerializeField] private float travel = 5.5f;
    [SerializeField] private float speedPerPyramid = 0.25f;
    [SerializeField] private int hourglassPasses = 3;
    [SerializeField] private int lateHourglassPasses = 2;  // from pyramid 9

    [Header("Perfect drops")]
    [SerializeField] private float perfectTolerance = 0.12f;
    [SerializeField] private int perfectsToGrow = 3;
    [SerializeField] private float growAmount = 0.3f;

    [Header("Colours")]
    [SerializeField] private Color sand = new Color(0.93f, 0.79f, 0.52f);
    [SerializeField] private Color terracotta = new Color(0.78f, 0.42f, 0.25f);
    [SerializeField] private Color gold = new Color(1f, 0.78f, 0.15f);
    [SerializeField] private Color ground = new Color(0.96f, 0.88f, 0.7f);
    [SerializeField] private Color warning = new Color(0.9f, 0.12f, 0.08f);

    [Header("Testing (Editor only)")]
    [Tooltip("Start from this pyramid to try later twists. Ignored in real builds.")]
    [SerializeField] private int testStartPyramid = 1;

    private const string BestKey = "BestPyramidScore";
    private const float RestartDelay = 0.5f;
    private const float GroundSize = 300f;
    private const int MaxPerfectPoints = 6;

    // Bottom layer, top layer and ground for later sites. The first site uses the Inspector colours.
    private static readonly Color[][] LaterSites =
    {
        new[] { new Color(0.98f, 0.72f, 0.55f), new Color(0.72f, 0.28f, 0.36f), new Color(0.99f, 0.84f, 0.74f) }, // dawn
        new[] { new Color(0.86f, 0.66f, 0.36f), new Color(0.50f, 0.30f, 0.18f), new Color(0.84f, 0.70f, 0.48f) }, // storm
        new[] { new Color(0.62f, 0.84f, 0.80f), new Color(0.12f, 0.45f, 0.52f), new Color(0.88f, 0.90f, 0.78f) }, // oasis
        new[] { new Color(0.68f, 0.66f, 0.92f), new Color(0.30f, 0.24f, 0.58f), new Color(0.36f, 0.38f, 0.60f) }  // night
    };
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    // Direction that looks like "right" on screen with our 45 degree camera.
    private static readonly Vector3 ScreenRight = new Vector3(0.7071f, 0f, -0.7071f);

    /// <summary>Raised after every drop. Sound, effects and camera shake listen to this.</summary>
    public event Action<DropKind, Transform> Dropped;

    public GameState State { get; private set; }
    public int Score { get; private set; }
    public int Best { get; private set; }
    public int Combo { get; private set; }
    public int PyramidNumber { get; private set; }
    public int Layers { get; private set; }        // layers in this pyramid, without the capstone
    public int LayersPlaced { get; private set; }
    public float TopY { get; private set; }
    public Vector3 Site { get; private set; }      // where this pyramid stands
    public Twist ActiveTwist { get; private set; }
    public int PassesLeft { get; private set; }    // only used by the Hourglass twist
    public Color Sand { get { return lowColor; } }
    public Color Gold { get { return gold; } }

    private Transform pyramid;
    private Transform groundBlock;
    private Mesh capstoneMesh;
    private MaterialPropertyBlock colorBlock;

    private MovingBlock current;
    private Vector2 currentSize;   // x = width on X, y = depth on Z
    private bool currentIsCapstone;
    private Color currentColor;
    private bool moveOnX;

    private Vector3 topCenter;
    private Vector2 topSize;
    private int blocksPlaced;      // whole run, drives the speed
    private float stateTime;

    private Color lowColor;
    private Color highColor;
    private Color groundColor;
    private Color shownGroundColor;

    private void Awake()
    {
        // Phones default to 30 FPS, which makes timing games feel bad.
        Application.targetFrameRate = 60;
        colorBlock = new MaterialPropertyBlock();
        capstoneMesh = CapstoneMesh.Create();
        Best = PlayerPrefs.GetInt(BestKey, 0);
    }

    private void Start()
    {
        if (blockPrefab == null)
        {
            Debug.LogError("StackGame: drag the Block prefab into the Block Prefab field.", this);
            enabled = false;
            return;
        }

        PrepareRun();
        SetState(GameState.Ready);
    }

    private void OnDestroy()
    {
        Destroy(capstoneMesh);
    }

    private void Update()
    {
        float timeInState = Time.time - stateTime;
        FadeGround();

        if (State == GameState.Celebrating)
        {
            if (timeInState >= celebrationTime) StartNextPyramid();
            return;
        }

        if (!TapPressed())
        {
            if (State == GameState.Playing && HasTwist(Twist.Hourglass)) CheckHourglass();
            return;
        }

        if (State == GameState.Ready)
        {
            BeginRun();
        }
        else if (State == GameState.Playing)
        {
            if (currentIsCapstone) DropCapstone();
            else DropBlock();
        }
        else if (timeInState >= RestartDelay) // Game over. The delay ignores a late tap.
        {
            PrepareRun();
            BeginRun();
        }
    }

    private static bool TapPressed()
    {
        bool pointer = Pointer.current != null && Pointer.current.press.wasPressedThisFrame;
        bool space = Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
        return pointer || space;
    }

    private void SetState(GameState next)
    {
        State = next;
        stateTime = Time.time;
    }

    // ---------- Run and pyramid flow ----------

    private void PrepareRun()
    {
        if (pyramid != null) Destroy(pyramid.gameObject);

        Score = 0;
        Combo = 0;
        blocksPlaced = 0;
        PyramidNumber = Application.isEditor ? Mathf.Max(1, testStartPyramid) : 1;
        ActiveTwist = Twist.None;
        BuildBase();
    }

    private void BeginRun()
    {
        SetState(GameState.Playing);
        SpawnNext();
    }

    private void StartNextPyramid()
    {
        Destroy(pyramid.gameObject, 2f); // stays visible while the camera moves away
        Site += ScreenRight * siteSpacing;
        PyramidNumber++;
        BuildBase();
        BeginRun();
    }

    private void BuildBase()
    {
        pyramid = new GameObject("Pyramid " + PyramidNumber).transform;
        ActiveTwist = SiteTwists.ForPyramid(PyramidNumber, ActiveTwist, UnityEngine.Random.Range(0, 1000));
        ChooseColors();
        Layers = Mathf.Min(firstPyramidLayers + (PyramidNumber - 1) * extraLayersPerPyramid, maxLayers);
        LayersPlaced = 0;
        moveOnX = true;
        topSize = new Vector2(baseSize, baseSize);
        topCenter = Site;
        TopY = topCenter.y;

        CreateBlock("Base", topCenter, ToScale(topSize), lowColor);
        PlaceGround();
    }

    private void PlaceGround()
    {
        if (groundBlock == null)
        {
            groundBlock = CreateBlock("Ground", Site, Vector3.one, groundColor).transform;
            shownGroundColor = groundColor;
            groundBlock.SetParent(null);
            groundBlock.localScale = new Vector3(GroundSize, 1f, GroundSize);
        }

        groundBlock.position = Site + Vector3.down * (blockHeight / 2f + 0.5f);
    }

    private void ChooseColors()
    {
        int site = (PyramidNumber - 1) % (LaterSites.Length + 1);
        lowColor = site == 0 ? sand : LaterSites[site - 1][0];
        highColor = site == 0 ? terracotta : LaterSites[site - 1][1];
        groundColor = site == 0 ? ground : LaterSites[site - 1][2];
    }

    private void FadeGround()
    {
        shownGroundColor = Color.Lerp(shownGroundColor, groundColor, 5f * Time.deltaTime);
        Paint(groundBlock.gameObject, shownGroundColor);
    }

    // ---------- Twists ----------

    private bool HasTwist(Twist twist)
    {
        return (ActiveTwist & twist) != 0;
    }

    private int PassLimit()
    {
        return PyramidNumber >= 9 ? lateHourglassPasses : hourglassPasses;
    }

    // The block gets redder with every pass, then falls on its own.
    private void CheckHourglass()
    {
        int limit = PassLimit();
        int left = limit - current.Passes;
        if (left == PassesLeft) return;

        PassesLeft = left;
        if (left <= 0)
        {
            current.Stop();
            Miss(current.transform);
            return;
        }

        Paint(current.gameObject, Color.Lerp(currentColor, warning, (float)current.Passes / (limit - 1)));
    }

    // ---------- Spawning ----------

    private void SpawnNext()
    {
        currentIsCapstone = LayersPlaced == Layers;
        Vector3 center = topCenter;
        GameObject block;

        if (currentIsCapstone)
        {
            currentSize = topSize;
            center.y += (blockHeight + capstoneHeight) / 2f;
            currentColor = gold;
            block = CreateBlock("Capstone", center, new Vector3(currentSize.x, capstoneHeight, currentSize.y), currentColor);
            block.GetComponent<MeshFilter>().sharedMesh = capstoneMesh;
        }
        else
        {
            int layersLeft = Layers - LayersPlaced;
            currentSize.x = SliceMath.NextLayerSize(topSize.x, topBlockSize, layersLeft);
            currentSize.y = SliceMath.NextLayerSize(topSize.y, topBlockSize, layersLeft);
            center.y += blockHeight;
            currentColor = Color.Lerp(lowColor, highColor, (LayersPlaced + 1f) / Layers);
            block = CreateBlock("Layer " + (LayersPlaced + 1), center, ToScale(currentSize), currentColor);
        }

        float speed = Mathf.Min(startSpeed + blocksPlaced * speedPerBlock + (PyramidNumber - 1) * speedPerPyramid, maxSpeed);
        Vector3 direction = moveOnX ? Vector3.right : Vector3.forward;
        if (HasTwist(Twist.ShiftingSands) && UnityEngine.Random.value < 0.5f) direction = -direction;

        PassesLeft = PassLimit();
        current = block.AddComponent<MovingBlock>();
        current.Launch(center, direction, travel, speed, ActiveTwist);
    }

    private GameObject CreateBlock(string blockName, Vector3 center, Vector3 scale, Color color)
    {
        GameObject block = Instantiate(blockPrefab, center, Quaternion.identity, pyramid);
        block.name = blockName;
        block.transform.localScale = scale;
        Paint(block, color);
        return block;
    }

    /// <summary>Small loose cube for effects. It has no collider and disappears with the pyramid.</summary>
    public GameObject CreateChip(Vector3 position, float size, Color color)
    {
        GameObject chip = CreateBlock("Chip", position, Vector3.one * size, color);
        chip.GetComponent<Collider>().enabled = false;
        return chip;
    }

    private void Paint(GameObject block, Color color)
    {
        colorBlock.SetColor(BaseColorId, color);
        block.GetComponent<Renderer>().SetPropertyBlock(colorBlock);
    }

    // ---------- Dropping ----------

    private void DropBlock()
    {
        current.Stop();
        Transform block = current.transform;

        SliceResult cut = moveOnX
            ? SliceMath.Slice(block.position.x, currentSize.x, topCenter.x, topSize.x, perfectTolerance)
            : SliceMath.Slice(block.position.z, currentSize.y, topCenter.z, topSize.y, perfectTolerance);

        if (cut.Missed)
        {
            Miss(block);
            return;
        }

        Vector3 newCenter = topCenter + Vector3.up * blockHeight;
        Vector2 newSize = currentSize;

        if (moveOnX) { newCenter.x = cut.Center; newSize.x = cut.Size; }
        else         { newCenter.z = cut.Center; newSize.y = cut.Size; }

        DropKind kind = DropKind.Placed;

        if (cut.Perfect)
        {
            kind = DropKind.Perfect;
            Combo++;
            if (Combo % perfectsToGrow == 0) newSize = Grow(newSize);
        }
        else
        {
            Combo = 0;
            if (cut.CutSize > 0f)
            {
                kind = DropKind.Cut;
                SpawnOffcut(cut, newCenter);
            }
        }

        block.position = newCenter;
        block.localScale = ToScale(newSize);
        Paint(block.gameObject, currentColor); // clears the hourglass warning

        topCenter = newCenter;
        topSize = newSize;
        TopY = newCenter.y;
        LayersPlaced++;
        blocksPlaced++;
        Score += cut.Perfect ? Mathf.Min(1 + Combo, MaxPerfectPoints) : 1; // streaks: 2, 3, 4, 5, 6
        moveOnX = !moveOnX;

        RaiseDropped(kind, block);
        SpawnNext();
    }

    private void DropCapstone()
    {
        current.Stop();
        Transform block = current.transform;

        float offset = moveOnX ? block.position.x - topCenter.x : block.position.z - topCenter.z;
        float supportSize = moveOnX ? topSize.x : topSize.y;

        // It balances as long as its middle is above the top layer.
        if (Mathf.Abs(offset) > supportSize / 2f)
        {
            Miss(block);
            return;
        }

        bool perfect = Mathf.Abs(offset) <= perfectTolerance;
        if (perfect)
        {
            Combo++;
            block.position = new Vector3(topCenter.x, block.position.y, topCenter.z);
        }
        else
        {
            Combo = 0;
        }

        Paint(block.gameObject, currentColor);
        TopY = block.position.y;
        blocksPlaced++;
        Score += capstoneBonus * PyramidNumber * (perfect ? 2 : 1);
        SaveBest();
        SetState(GameState.Celebrating);
        RaiseDropped(DropKind.Capstone, block);
    }

    private void Miss(Transform block)
    {
        Combo = 0;
        MakeFall(block.gameObject);
        SaveBest();
        SetState(GameState.GameOver);
        RaiseDropped(DropKind.Miss, block);
    }

    // A streak wins back lost width, but a layer never gets wider than the one below it.
    private Vector2 Grow(Vector2 size)
    {
        return new Vector2(
            Mathf.Min(size.x + growAmount, topSize.x),
            Mathf.Min(size.y + growAmount, topSize.y));
    }

    private void SpawnOffcut(SliceResult cut, Vector3 keptCenter)
    {
        Vector3 center = keptCenter;
        Vector2 size = currentSize;

        if (moveOnX) { center.x = cut.CutCenter; size.x = cut.CutSize; }
        else         { center.z = cut.CutCenter; size.y = cut.CutSize; }

        MakeFall(CreateBlock("Offcut", center, ToScale(size), currentColor));
    }

    private static void MakeFall(GameObject piece)
    {
        piece.AddComponent<Rigidbody>();
        Destroy(piece, 3f);
    }

    private void SaveBest()
    {
        if (Score <= Best) return;
        if (Application.isEditor && testStartPyramid > 1) return; // test runs do not count
        Best = Score;
        PlayerPrefs.SetInt(BestKey, Best);
        PlayerPrefs.Save();
    }

    private void RaiseDropped(DropKind kind, Transform block)
    {
        if (Dropped != null) Dropped(kind, block);
    }

    private Vector3 ToScale(Vector2 size)
    {
        return new Vector3(size.x, blockHeight, size.y);
    }
}
