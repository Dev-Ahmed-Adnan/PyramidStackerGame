using UnityEngine;

/// <summary>Short vibrations for each drop. GameUI adds this for you.</summary>
[RequireComponent(typeof(StackGame))]
public class Haptics : MonoBehaviour
{
    private StackGame game;

    private void Awake()
    {
        game = GetComponent<StackGame>();
    }

    private void OnEnable()
    {
        game.Dropped += OnDropped;
    }

    private void OnDisable()
    {
        game.Dropped -= OnDropped;
    }

    private void OnDropped(DropKind kind, Transform block)
    {
        if (!GameSettings.Vibration) return;

        switch (kind)
        {
            case DropKind.Placed: Vibrate(10, 60, false); break;
            case DropKind.Cut: Vibrate(15, 90, false); break;
            case DropKind.Perfect: Vibrate(25, 160, false); break;
            case DropKind.Capstone: Vibrate(80, 255, true); break;
            case DropKind.Miss: Vibrate(120, 200, true); break;
        }
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    private AndroidJavaObject vibrator;

    private void Vibrate(long milliseconds, int strength, bool important)
    {
        try
        {
            if (vibrator == null)
            {
                using (AndroidJavaClass player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                    vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
            }

            using (AndroidJavaClass effects = new AndroidJavaClass("android.os.VibrationEffect"))
            using (AndroidJavaObject effect = effects.CallStatic<AndroidJavaObject>("createOneShot", milliseconds, strength))
                vibrator.Call("vibrate", effect);
        }
        catch (AndroidJavaException)
        {
            // Using Handheld.Vibrate also makes Unity add the VIBRATE permission.
            if (important) Handheld.Vibrate();
        }
    }
#elif UNITY_IOS && !UNITY_EDITOR
    private void Vibrate(long milliseconds, int strength, bool important)
    {
        // Unity only offers one long buzz on iOS, so keep it for big moments.
        if (important) Handheld.Vibrate();
    }
#else
    private void Vibrate(long milliseconds, int strength, bool important) { }
#endif
}
