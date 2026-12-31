using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// All screens: main menu, in-game HUD, pause and game over.
/// Built from code, so there is nothing to connect. Put this on the Game object.
/// </summary>
[RequireComponent(typeof(StackGame))]
[RequireComponent(typeof(Haptics))]
public class GameUI : MonoBehaviour
{
    [Tooltip("Optional. Leave empty to use GameFont from the Resources folder.")]
    [SerializeField] private Font font;
    [SerializeField] private float gameOverDelay = 0.7f;

    private const float BarWidth = 480f;
    private const float GoalBarWidth = 780f;

    private StackGame game;
    private UiKit kit;
    private RectTransform safeArea;
    private Rect shownSafeArea;

    private GameObject menu, hud, pause, gameOver, message, continuePrompt;
    private Text menuBest, tapToStart, menuCoins, goalTitle, goalText;
    private RectTransform goalProgress;
    private SkinShop shop;
    private GoalTracker goals;
    private GameAudio sounds;
    private AdService ads;
    private RectTransform gameOverCard;
    private GameObject continueButton, privacyButton;
    private bool gameOverShown, offerContinue;
    private Text score, pyramid, twist, messageText;
    private RectTransform progress;
    private Image[] hearts;
    private Text finalScore, finalBest, finalPyramids;
    private Text[] soundLabels, vibrationLabels;

    private string shownKey = "";
    private float gameOverTime;

    private void Awake()
    {
        game = GetComponent<StackGame>();
        kit = new UiKit(font);
        GameSettings.Apply();
    }

    private void Start()
    {
        // Found here, not in Awake, because StackGame adds some of these in its own Awake.
        goals = GetComponent<GoalTracker>();
        sounds = GetComponent<GameAudio>();
        ads = GetComponent<AdService>();

        CreateEventSystem();
        Transform canvas = CreateCanvas();

        // Order matters: later items are drawn on top and receive taps first.
        CreateTapArea(canvas);
        safeArea = kit.Fill(canvas, "Safe Area");
        hud = CreateHud();
        menu = CreateMenu();
        gameOver = CreateGameOver();
        shop = new SkinShop(kit, safeArea, CloseShop, () => { if (sounds != null) sounds.PlayReward(); });
        pause = CreatePause(canvas);

        RefreshSettings();
        FitSafeArea();
        Refresh();
    }

    private void Update()
    {
        if (Screen.safeArea != shownSafeArea) FitSafeArea();
        Vector3 pulse = Vector3.one * (1f + 0.05f * Mathf.Sin(Time.unscaledTime * 4f));
        if (menu.activeSelf) tapToStart.transform.localScale = pulse;
        if (continuePrompt.activeSelf) continuePrompt.transform.localScale = pulse;
        // Back button closes the shop.
        if (shop.IsOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) CloseShop();
        Refresh();
    }

    private void OpenShop()
    {
        shop.Open();
        shownKey = "";
    }

    private void CloseShop()
    {
        shop.Close();
        game.GoToMenu(); // rebuilds the menu's pyramid with the new skin
        shownKey = "";
    }

    // ---------- Leaving the game over screen ----------

    // Buttons only: a stray tap must not throw away the extra life offer.
    private void OnTap()
    {
        if (game.State != StackGame.GameState.GameOver) game.Tap();
    }

    private void PlayAgain()
    {
        if (ads.IsShowing) return;
        ads.RunFinished(adShown =>
        {
            if (adShown) game.RestartAndWait();
            else game.Restart();
        });
    }

    private void LeaveToMenu()
    {
        if (!ads.IsShowing) ads.RunFinished(adShown => game.GoToMenu());
    }

    private void WatchAdForLife()
    {
        if (ads.IsShowing) return;
        ads.ShowRewarded(earned =>
        {
            offerContinue = false;
            shownKey = "";
            if (earned) game.ContinueRun();
        });
    }

    // ---------- Showing the right screen ----------

    private void Refresh()
    {
        if (game.State != StackGame.GameState.GameOver) gameOverTime = Time.unscaledTime;
        bool showGameOver = game.State == StackGame.GameState.GameOver && Time.unscaledTime - gameOverTime >= gameOverDelay;

        // Decided once per game over, so buttons never move under the player's finger.
        if (showGameOver && !gameOverShown) offerContinue = game.CanContinue && ads.RewardedReady;
        gameOverShown = showGameOver;

        // Only rebuild the texts when something visible has changed.
        string key = (int)game.State + "|" + game.IsPaused + "|" + showGameOver + "|" + game.Score + "|"
            + game.PyramidNumber + "|" + game.LayersPlaced + "|" + game.Combo + "|" + game.PassesLeft + "|" + game.Lives + "|" + goals.ShowNotice + "|" + offerContinue + "|" + ads.NeedsPrivacyButton;
        if (key == shownKey) return;
        shownKey = key;

        bool ready = game.State == StackGame.GameState.Ready;
        menu.SetActive(ready && !shop.IsOpen);
        hud.SetActive(!ready && !showGameOver);
        gameOver.SetActive(showGameOver);
        continueButton.SetActive(offerContinue);
        gameOverCard.sizeDelta = new Vector2(860f, offerContinue ? 890f : 740f);
        privacyButton.SetActive(ads.NeedsPrivacyButton);
        pause.SetActive(game.IsPaused);

        menuBest.text = game.Best > 0 ? "Best  " + game.Best : "Build your first pyramid";
        if (ready) ShowGoal();

        score.text = game.Score.ToString();
        pyramid.text = "Pyramid " + game.PyramidNumber;
        twist.text = SiteTwists.Title(game.ActiveTwist);
        progress.sizeDelta = new Vector2(BarWidth * game.LayersPlaced / game.Layers, 18f);

        for (int i = 0; i < hearts.Length; i++) hearts[i].color = i < game.Lives ? UiKit.Red : UiKit.Muted;

        string text = MessageFor();
        message.SetActive(text.Length > 0);
        continuePrompt.SetActive(game.State == StackGame.GameState.WaitingForTap);
        messageText.text = text;

        finalScore.text = game.Score.ToString();
        finalBest.text = game.IsNewBest && game.Score >= game.Best ? "New best!" : "Best  " + game.Best;
        int finished = game.PyramidNumber - 1;
        finalPyramids.text = finished + (finished == 1 ? " pyramid, " : " pyramids, ") + "+" + game.RunCoins + " coins";
    }

    private void ShowGoal()
    {
        DailyGoal.Refresh();
        menuCoins.text = PlayerProgress.Coins.ToString();
        goalTitle.text = DailyGoal.Done ? "Daily goal done!" : "Daily goal: " + DailyGoal.Reward + " coins";
        goalText.text = DailyGoal.Done
            ? "Come back tomorrow for a new one"
            : DailyGoal.Describe() + "   " + DailyGoal.Progress + "/" + DailyGoal.Target;
        goalProgress.sizeDelta = new Vector2(GoalBarWidth * DailyGoal.Progress / DailyGoal.Target, 18f);
    }

    private string MessageFor()
    {
        if (game.State == StackGame.GameState.WaitingForTap) return ""; // the big prompt is showing instead
        if (goals.ShowNotice) return "Daily goal done! +" + DailyGoal.Reward + " coins";
        if (game.State == StackGame.GameState.Celebrating) return (game.GainedLife ? "+1 life and " : "Complete! ") + "+" + game.PyramidCoins + " coins";
        if (game.State == StackGame.GameState.LifeLost) return "Missed! Tap to try again";
        if (game.State != StackGame.GameState.Playing) return "";

        if ((game.ActiveTwist & Twist.Hourglass) != 0 && game.PassesLeft == 1) return "Last pass!";
        if (game.PyramidNumber == 1 && game.LayersPlaced == 0) return "Tap to drop the block";
        if (game.LayersPlaced < 2 && game.ActiveTwist != Twist.None) return SiteTwists.Hint(game.ActiveTwist);
        if (game.LayersPlaced == game.Layers) return game.Lives < game.MaxLives ? "Perfect capstone = +1 life" : "Place the capstone!";
        if (game.Combo > 1) return "Perfect x" + game.Combo;
        return "";
    }

    // ---------- Building the screens ----------

    private GameObject CreateHud()
    {
        RectTransform root = kit.Fill(safeArea, "HUD");

        RectTransform card = kit.Box(root, "Score Card", UiKit.Top, new Vector2(0f, -30f), new Vector2(620f, 280f));
        kit.Panel(card, UiKit.Dark, false);
        score = kit.Label(card, "Score", UiKit.Top, new Vector2(0f, -10f), new Vector2(600f, 120f), 110, UiKit.Cream);
        pyramid = kit.Label(card, "Pyramid", UiKit.Top, new Vector2(0f, -132f), new Vector2(600f, 44f), 36, UiKit.Cream);
        twist = kit.Label(card, "Twist", UiKit.Top, new Vector2(0f, -180f), new Vector2(600f, 40f), 32, UiKit.Gold);

        progress = kit.Progress(card, UiKit.Bottom, new Vector2(0f, 28f), BarWidth);

        Text pauseLabel = kit.Button(root, "Pause", UiKit.TopRight, new Vector2(-30f, -30f), new Vector2(120f, 120f), UiKit.Dark, UiKit.Cream, game.Pause);
        pauseLabel.text = ""; // the icon is drawn, because "II" looks like a Roman numeral
        kit.Bar(pauseLabel.transform.parent, new Vector2(-16f, 0f), new Vector2(16f, 52f), UiKit.Cream);
        kit.Bar(pauseLabel.transform.parent, new Vector2(16f, 0f), new Vector2(16f, 52f), UiKit.Cream);

        const float heartStep = 58f;
        RectTransform lives = kit.Box(root, "Lives", UiKit.TopLeft, new Vector2(20f, -30f), new Vector2(heartStep * game.MaxLives + 22f, 84f));
        kit.Panel(lives, UiKit.Dark, false);
        hearts = new Image[game.MaxLives];
        for (int i = 0; i < hearts.Length; i++)
            hearts[i] = kit.Heart(lives, new Vector2(0f, 0.5f), new Vector2(14f + i * heartStep, 0f), 52f);

        RectTransform bubble = kit.Box(root, "Message", UiKit.Bottom, new Vector2(0f, 260f), new Vector2(800f, 100f));
        kit.Panel(bubble, UiKit.Dark, false);
        messageText = kit.Label(bubble, "Text", UiKit.Middle, Vector2.zero, new Vector2(780f, 100f), 46, UiKit.Gold);
        message = bubble.gameObject;

        RectTransform prompt = kit.Box(root, "Tap To Continue", UiKit.Bottom, new Vector2(0f, 330f), new Vector2(720f, 130f));
        kit.Panel(prompt, UiKit.Gold, false);
        kit.Label(prompt, "Text", UiKit.Middle, Vector2.zero, new Vector2(700f, 130f), 60, UiKit.Card).text = "Tap to continue";
        continuePrompt = prompt.gameObject;

        return root.gameObject;
    }

    private GameObject CreateMenu()
    {
        RectTransform root = kit.Fill(safeArea, "Menu");

        RectTransform card = kit.Box(root, "Title Card", UiKit.Top, new Vector2(0f, -140f), new Vector2(880f, 460f));
        kit.Panel(card, UiKit.Dark, false);
        Text title = kit.Label(card, "Title", UiKit.Top, new Vector2(0f, -40f), new Vector2(860f, 290f), 125, UiKit.Gold);
        title.text = "PYRAMID\nSTACKER";
        menuBest = kit.Label(card, "Best", UiKit.Bottom, new Vector2(0f, 36f), new Vector2(860f, 60f), 46, UiKit.Cream);

        RectTransform start = kit.Box(root, "Tap To Start", UiKit.Bottom, new Vector2(0f, 330f), new Vector2(620f, 130f));
        kit.Panel(start, UiKit.Gold, false);
        tapToStart = kit.Label(start, "Text", UiKit.Middle, Vector2.zero, new Vector2(600f, 130f), 60, UiKit.Card);
        tapToStart.text = "Tap to start";

        RectTransform goal = kit.Box(root, "Daily Goal", UiKit.Bottom, new Vector2(0f, 490f), new Vector2(880f, 180f));
        kit.Panel(goal, UiKit.Dark, false);
        goalTitle = kit.Label(goal, "Title", UiKit.Top, new Vector2(0f, -14f), new Vector2(860f, 46f), 36, UiKit.Gold);
        goalText = kit.Label(goal, "Text", UiKit.Top, new Vector2(0f, -66f), new Vector2(860f, 54f), 42, UiKit.Cream);
        goalProgress = kit.Progress(goal, UiKit.Bottom, new Vector2(0f, 24f), GoalBarWidth);

        menuCoins = kit.CoinCounter(root, UiKit.TopRight, new Vector2(-30f, -30f));

        Text sound = SoundButton(root, -320f, 110f, 300f);
        Text vibration = VibrationButton(root, 0f, 110f, 300f);
        kit.Button(root, "Skins", UiKit.Bottom, new Vector2(320f, 110f), new Vector2(300f, 105f), UiKit.Gold, UiKit.Card, OpenShop);
        privacyButton = kit.Button(root, "Privacy choices", UiKit.Bottom, new Vector2(0f, 20f), new Vector2(420f, 72f), UiKit.Dark, UiKit.Cream, ads.ShowPrivacyChoices)
            .transform.parent.gameObject;
        soundLabels = new[] { sound, null };
        vibrationLabels = new[] { vibration, null };
        return root.gameObject;
    }

    private GameObject CreateGameOver()
    {
        RectTransform root = kit.Fill(safeArea, "Game Over");

        // Low on the screen, so the unfinished pyramid stays visible above it.
        RectTransform card = kit.Box(root, "Card", UiKit.Bottom, new Vector2(0f, 70f), new Vector2(860f, 740f));
        gameOverCard = card;
        kit.Panel(card, UiKit.Card, true);
        kit.Label(card, "Title", UiKit.Top, new Vector2(0f, -40f), new Vector2(800f, 70f), 54, UiKit.Cream).text = "Game over";
        finalScore = kit.Label(card, "Score", UiKit.Top, new Vector2(0f, -115f), new Vector2(800f, 170f), 150, UiKit.Gold);
        finalBest = kit.Label(card, "Best", UiKit.Top, new Vector2(0f, -295f), new Vector2(800f, 60f), 48, UiKit.Cream);
        finalPyramids = kit.Label(card, "Pyramids", UiKit.Top, new Vector2(0f, -360f), new Vector2(800f, 50f), 38, UiKit.Cream);

        continueButton = kit.Button(card, "Watch ad for 1 more life", UiKit.Bottom, new Vector2(0f, 320f), new Vector2(700f, 130f), UiKit.Green, UiKit.Cream, WatchAdForLife)
            .transform.parent.gameObject;
        kit.Button(card, "Play again", UiKit.Bottom, new Vector2(0f, 170f), new Vector2(700f, 130f), UiKit.Gold, UiKit.Card, PlayAgain);
        kit.Button(card, "Main menu", UiKit.Bottom, new Vector2(0f, 40f), new Vector2(700f, 105f), UiKit.Muted, UiKit.Cream, LeaveToMenu);
        return root.gameObject;
    }

    private GameObject CreatePause(Transform canvas)
    {
        RectTransform root = kit.Fill(canvas, "Pause");
        root.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f); // also blocks taps behind it

        RectTransform card = kit.Box(root, "Card", UiKit.Middle, Vector2.zero, new Vector2(900f, 820f));
        kit.Panel(card, UiKit.Card, true);
        kit.Label(card, "Title", UiKit.Top, new Vector2(0f, -45f), new Vector2(800f, 90f), 72, UiKit.Cream).text = "Paused";

        kit.Button(card, "Resume", UiKit.Top, new Vector2(0f, -170f), new Vector2(720f, 130f), UiKit.Gold, UiKit.Card, game.Resume);
        kit.Button(card, "New game", UiKit.Top, new Vector2(0f, -325f), new Vector2(720f, 110f), UiKit.Muted, UiKit.Cream, game.Restart);
        kit.Button(card, "Main menu", UiKit.Top, new Vector2(0f, -460f), new Vector2(720f, 110f), UiKit.Muted, UiKit.Cream, game.GoToMenu);

        soundLabels[1] = SoundButton(card, -210f, 60f, 400f);
        vibrationLabels[1] = VibrationButton(card, 210f, 60f, 400f);
        return root.gameObject;
    }

    // ---------- Settings ----------

    private Text SoundButton(Transform parent, float x, float y, float width)
    {
        return kit.Button(parent, "Sound", UiKit.Bottom, new Vector2(x, y), new Vector2(width, 105f), UiKit.Dark, UiKit.Cream, () =>
        {
            GameSettings.Sound = !GameSettings.Sound;
            RefreshSettings();
        });
    }

    private Text VibrationButton(Transform parent, float x, float y, float width)
    {
        return kit.Button(parent, "Vibration", UiKit.Bottom, new Vector2(x, y), new Vector2(width, 105f), UiKit.Dark, UiKit.Cream, () =>
        {
            GameSettings.Vibration = !GameSettings.Vibration;
            RefreshSettings();
        });
    }

    private void RefreshSettings()
    {
        foreach (Text label in soundLabels) ShowSetting(label, "Sound", GameSettings.Sound);
        foreach (Text label in vibrationLabels) ShowSetting(label, "Vibration", GameSettings.Vibration);
    }

    private static void ShowSetting(Text label, string name, bool on)
    {
        label.text = name + (on ? " on" : " off");
        label.color = on ? UiKit.Gold : UiKit.Cream;
    }

    // ---------- Canvas plumbing ----------

    private static void CreateEventSystem()
    {
        if (EventSystem.current != null) return;
        GameObject events = new GameObject("Event System", typeof(EventSystem));
        events.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
    }

    private static Transform CreateCanvas()
    {
        GameObject canvasObject = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        return canvasObject.transform;
    }

    private void CreateTapArea(Transform canvas)
    {
        RectTransform area = kit.Fill(canvas, "Tap Area");
        area.gameObject.AddComponent<Image>().color = Color.clear;
        area.gameObject.AddComponent<TapArea>().Tapped += OnTap;
    }

    // Keeps everything away from the camera cutout and rounded corners.
    private void FitSafeArea()
    {
        shownSafeArea = Screen.safeArea;
        safeArea.anchorMin = new Vector2(shownSafeArea.xMin / Screen.width, shownSafeArea.yMin / Screen.height);
        safeArea.anchorMax = new Vector2(shownSafeArea.xMax / Screen.width, shownSafeArea.yMax / Screen.height);
    }
}
