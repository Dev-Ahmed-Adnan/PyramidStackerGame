using UnityEngine;

/// <summary>Throwaway score display that needs no Canvas. We replace it with real UI when polishing.</summary>
public class PrototypeHud : MonoBehaviour
{
    [SerializeField] private StackGame game;

    private GUIStyle style;

    private void OnGUI()
    {
        if (game == null) return;

        if (style == null)
            style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };

        // Start below the notch. Screen.safeArea measures from the bottom, OnGUI from the top.
        float top = Screen.height - Screen.safeArea.yMax;

        Line(game.Score.ToString(), top + Screen.height * 0.08f, 0.08f);
        Line("Best " + game.Best, top + Screen.height * 0.15f, 0.03f);

        Line("Pyramid " + game.PyramidNumber + "   " + game.LayersPlaced + "/" + game.Layers,
            top + Screen.height * 0.19f, 0.025f);

        string twist = SiteTwists.Title(game.ActiveTwist);
        if (twist.Length > 0) Line(twist, top + Screen.height * 0.225f, 0.022f);

        float messageY = Screen.height * 0.8f;

        if (game.State == StackGame.GameState.Ready)
            Line("Tap to start", messageY, 0.04f);
        else if (game.State == StackGame.GameState.GameOver)
            Line("Game over\nTap to try again", messageY, 0.04f);
        else if (game.State == StackGame.GameState.Celebrating)
            Line("Pyramid complete!", messageY, 0.045f);
        else if ((game.ActiveTwist & Twist.Hourglass) != 0 && game.PassesLeft == 1)
            Line("Last pass!", messageY, 0.04f);
        else if (game.LayersPlaced < 2 && twist.Length > 0)
            Line(SiteTwists.Hint(game.ActiveTwist), messageY, 0.028f);
        else if (game.LayersPlaced == game.Layers)
            Line("Place the capstone!", messageY, 0.035f);
        else if (game.Combo > 0)
            Line("Perfect x" + game.Combo, messageY, 0.035f);
    }

    // centerY is the middle of the text, measured from the top of the screen.
    private void Line(string text, float centerY, float relativeSize)
    {
        style.fontSize = Mathf.RoundToInt(Screen.height * relativeSize);
        float height = style.fontSize * 3f;
        GUI.Label(new Rect(0f, centerY - height / 2f, Screen.width, height), text, style);
    }
}
