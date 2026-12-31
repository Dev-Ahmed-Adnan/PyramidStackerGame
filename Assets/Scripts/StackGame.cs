using System;
using UnityEngine;
using UnityEngine.InputSystem;

public enum DropKind { Placed, Cut, Perfect, Capstone, Miss }

/// <summary>Runs the game: input, building pyramids, slicing, score and restart.</summary>
public class StackGame : MonoBehaviour
{
    public enum GameState { Ready, WaitingForTap, Playing, Celebrating, LifeLost, GameOver }

    [Header("Setup")]
    [SerializeField] private GameObject blockPrefab;

    [Header("Lives")]
    [SerializeField] private int startLives = 3;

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
    [SerializeField] private int coinsPerPyramid = 5;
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
    [SerializeField] private Color gold = new Color(1f, 0.78f, 0.15f);
    [SerializeField] private Color warning = new Color(0.9f, 0.12f, 0.08f);

    [Header("Testing (Editor only)")]
    [Tooltip("Start from this pyramid to try later twists. Ignored in real builds.")]
    [SerializeField] private int testStartPyramid = 1;

    private const string BestKey = "BestPyramidScore";
    private const float RestartDelay = 0.8f;
    private const float ResumeDelay = 0.3f;   // ignores the touch that closed an ad
    private const int MaxPerfectPoints = 6;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");

    // Direction that looks like "right" on screen with our 45 degree camera.
    private static readonly Vector3 ScreenRight = new Vector3(0.7071f, 0f, -0.7071f);

    /// <summary>Raised after every drop. Sound, effects and camera shake listen to this.</summary>
    public event Action<DropKind, Transform> Dropped;

    /// <summary>Raised when a new site is ready for its island, props and sky.</summary>
    public event Action<SiteTheme, Transform> SiteStarted;

    public GameState State { get; private set; }
    public int Score { get; private set; }
    public int Best { get; private set; }
    public int Combo { get; private set; }
    public int Lives { get; private set; }
    public int MaxLives { get { return startLives; } }
    public bool GainedLife { get; private set; }   // the last capstone earned a life back
    public int PyramidCoins { get; private set; }  // earned by the last capstone
    public int RunCoins { get; private set; }
    public bool CanContinue { get { return State == GameState.GameOver && !continueUsed; } }
    public bool IsPaused { get; private set; }
    public bool IsNewBest { get; private set; }
    public int PyramidNumber { get; private set; }
    public int Layers { get; private set; }        // layers in this pyramid, without the capstone
    public int LayersPlaced { get; private set; }
    public float TopY { get; private set; }
    public Vector3 Site { get; private set; }      // where this pyramid stands
    public Twist ActiveTwist { get; private set; }
    public int PassesLeft { get; private set; }    // only used by the Hourglass twist
    public Color Sand { get { return theme.LowBlock; } }
    public Color Gold { get { return gold; } }

    private Transform pyramid;
    private SiteTheme theme;
    private BlockSkin skin;
    private int perfectsThisPyramid;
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
    private bool continueUsed;     // one extra life from an ad per run

    // What a retry goes back to, so replaying a pyramid cannot farm points.
    private int scoreAtPyramidStart;
    private int blocksAtPyramidStart;

    private void Awake()
    {
        // Phones default to 30 FPS, which makes timing games feel bad.
        Application.targetFrameRate = 60;
        colorBlock = new MaterialPropertyBlock();
        capstoneMesh = CapstoneMesh.Create();
        Best = PlayerPrefs.GetInt(BestKey, 0);

        // Added here so there is nothing to set up in the Inspector.
        if (GetComponent<SiteScenery>() == null) gameObject.AddComponent<SiteScenery>();
        if (GetComponent<SkyBackdrop>() == null) gameObject.AddComponent<SkyBackdrop>();
        if (GetComponent<GoalTracker>() == null) gameObject.AddComponent<GoalTracker>();
        if (GetComponent<AdService>() == null) gameObject.AddComponent<AdService>();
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
        Time.timeScale = 1f;
    }

    private void Update()
    {
        ReadKeyboard();
        if (IsPaused) return;

        if (State == GameState.Celebrating && Time.time - stateTime >= celebrationTime) StartNextPyramid();
        else if (State == GameState.Playing && HasTwist(Twist.Hourglass)) CheckHourglass();
    }

    // Space helps testing in the Editor. Escape is also the Android back button.
    private void ReadKeyboard()
    {
        if (Keyboard.current == null) return;

        if (Keyboard.current.spaceKey.wasPressedThisFrame) Tap();

        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (IsPaused) Resume();
            else Pause();
        }
    }

    // ---------- Called by the UI ----------

    /// <summary>The one gameplay input: start, drop, or try again.</summary>
    public void Tap()
    {
        if (IsPaused) return;

        if (State == GameState.Ready)
        {
            BeginRun();
        }
        else if (State == GameState.WaitingForTap)
        {
            if (Time.time - stateTime >= ResumeDelay) BeginRun();
        }
        else if (State == GameState.Playing)
        {
            if (currentIsCapstone) DropCapstone();
            else DropBlock();
        }
        else if (Time.time - stateTime >= RestartDelay) // the delay ignores a late tap
        {
            if (State == GameState.LifeLost) RetryPyramid();
            else if (State == GameState.GameOver) Restart();
        }
    }

    public void Pause()
    {
        if (State != GameState.Ready && State != GameState.GameOver) SetPaused(true);
    }

    public void Resume()
    {
        SetPaused(false);
    }

    public void Restart()
    {
        SetPaused(false);
        PrepareRun();
        BeginRun();
    }

    /// <summary>One more life for the same pyramid, after a rewarded ad.</summary>
    public void ContinueRun()
    {
        if (!CanContinue) return;
        continueUsed = true;
        Lives = 1;
        ResetPyramid();
        SetState(GameState.WaitingForTap);
    }

    /// <summary>New run that waits for a tap, because the player is coming back from an ad.</summary>
    public void RestartAndWait()
    {
        SetPaused(false);
        PrepareRun();
        SetState(GameState.WaitingForTap);
    }

    public void GoToMenu()
    {
        SetPaused(false);
        PrepareRun();
        SetState(GameState.Ready);
    }

    private void SetPaused(bool paused)
    {
        IsPaused = paused;
        Time.timeScale = paused ? 0f : 1f;
    }

    // Pause by itself when a call comes in or the player switches apps.
    private void OnApplicationPause(bool inBackground)
    {
        if (inBackground) Pause();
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
        Lives = startLives;
        RunCoins = 0;
        continueUsed = false;
        skin = PlayerProgress.SelectedSkin;
        IsNewBest = false;
        PyramidNumber = Application.isEditor ? Mathf.Max(1, testStartPyramid) : 1;
        ActiveTwist = Twist.None;
        PreparePyramid();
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
        PreparePyramid();
        BeginRun();
    }

    // Same pyramid, same twist, same starting score.
    private void RetryPyramid()
    {
        ResetPyramid();
        BeginRun();
    }

    private void ResetPyramid()
    {
        Destroy(pyramid.gameObject);
        Score = scoreAtPyramidStart;
        blocksPlaced = blocksAtPyramidStart;
        BuildBase();
    }

    private void PreparePyramid()
    {
        scoreAtPyramidStart = Score;
        blocksAtPyramidStart = blocksPlaced;
        ActiveTwist = SiteTwists.ForPyramid(PyramidNumber, ActiveTwist, UnityEngine.Random.Range(0, 1000));
        BuildBase();
    }

    private void BuildBase()
    {
        pyramid = new GameObject("Pyramid " + PyramidNumber).transform;
        GainedLife = false;
        PyramidCoins = 0;
        perfectsThisPyramid = 0;
        theme = SiteThemes.For(PyramidNumber);
        Layers = Mathf.Min(firstPyramidLayers + (PyramidNumber - 1) * extraLayersPerPyramid, maxLayers);
        LayersPlaced = 0;
        moveOnX = true;
        topSize = new Vector2(baseSize, baseSize);
        topCenter = Site;
        TopY = topCenter.y;

        CreateBlock("Base", topCenter, ToScale(topSize), skin.ColorFor(0, 0f, theme));
        if (SiteStarted != null) SiteStarted(theme, pyramid);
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
            currentColor = skin.ColorFor(LayersPlaced + 1, (LayersPlaced + 1f) / Layers, theme);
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

    /// <summary>Scenery piece that shares the block material. Its collider starts switched off.</summary>
    public GameObject CreateProp(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale, Color color, Transform parent)
    {
        GameObject prop = Instantiate(blockPrefab, position, rotation, parent);
        prop.name = mesh.name;
        prop.transform.localScale = scale;
        prop.GetComponent<MeshFilter>().sharedMesh = mesh;
        prop.GetComponent<Collider>().enabled = false;
        Paint(prop, color);
        return prop;
    }

    private void Paint(GameObject block, Color color)
    {
        colorBlock.SetColor(BaseColorId, color);
        colorBlock.SetFloat(SmoothnessId, 0.05f); // matte, like painted stone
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
            perfectsThisPyramid++;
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
            GainedLife = Lives < startLives;
            if (GainedLife) Lives++;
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
        PayCoins(perfect);
        SetState(GameState.Celebrating);
        RaiseDropped(DropKind.Capstone, block);
    }

    // Coins are paid only for finished pyramids, so failing on purpose earns nothing.
    private void PayCoins(bool perfectCapstone)
    {
        PyramidCoins = coinsPerPyramid + perfectsThisPyramid + (perfectCapstone ? coinsPerPyramid : 0);
        RunCoins += PyramidCoins;
        PlayerProgress.AddCoins(PyramidCoins);
    }

    // Right-click the StackGame component title in the Inspector to use these while testing.
    [ContextMenu("Test: add 500 coins")]
    private void AddTestCoins()
    {
        PlayerProgress.AddCoins(500);
    }

    [ContextMenu("Test: erase all progress")]
    private void EraseProgress()
    {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
    }

    private void Miss(Transform block)
    {
        Combo = 0;
        MakeFall(block.gameObject);
        Lives--;

        if (Lives > 0)
        {
            SetState(GameState.LifeLost);
        }
        else
        {
            SaveBest();
            SetState(GameState.GameOver);
        }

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
        IsNewBest = true;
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
