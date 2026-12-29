using UnityEngine;

/// <summary>
/// Angled view that rises with the pyramid, pulls back to show it when it is
/// finished or lost, and shakes on impact. Put this on the Main Camera.
/// </summary>
[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    [SerializeField] private StackGame game;
    [SerializeField] private float smoothTime = 0.25f;
    [SerializeField] private float distance = 20f;
    [SerializeField] private float halfWidth = 4.5f;  // world units visible left/right of centre
    [SerializeField] private float minSize = 6f;

    [Header("Shake")]
    [SerializeField] private float cutShake = 0.06f;
    [SerializeField] private float missShake = 0.35f;
    [SerializeField] private float capstoneShake = 0.2f;
    [SerializeField] private float shakeFade = 6f;

    private Camera cam;
    private Vector3 focus;
    private Vector3 focusVelocity;
    private float size;
    private float sizeVelocity;
    private float shake;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        cam.orthographic = true;
        cam.farClipPlane = 300f;
        transform.rotation = Quaternion.Euler(30f, 45f, 0f);
    }

    private void OnEnable()
    {
        if (game != null) game.Dropped += OnDropped;
    }

    private void OnDisable()
    {
        if (game != null) game.Dropped -= OnDropped;
    }

    private void OnDropped(DropKind kind, Transform block)
    {
        if (kind == DropKind.Miss) shake = missShake;
        else if (kind == DropKind.Capstone) shake = capstoneShake;
        else if (kind == DropKind.Cut) shake = cutShake;
    }

    private void LateUpdate()
    {
        if (game == null) return;

        // Keep the same width visible on narrow and wide screens.
        float targetSize = Mathf.Max(minSize, halfWidth / cam.aspect);
        float focusHeight = game.TopY;

        bool showAll = game.State == StackGame.GameState.Celebrating
            || game.State == StackGame.GameState.LifeLost
            || game.State == StackGame.GameState.GameOver;
        if (showAll)
        {
            focusHeight = game.TopY / 2f;
            targetSize = Mathf.Max(targetSize, game.TopY / 2f + 5f);

            // Aim lower after a loss, so the pyramid sits above the game over card.
            if (game.State == StackGame.GameState.GameOver) focusHeight -= targetSize * 0.35f;
        }

        if (size <= 0f) size = targetSize; // first frame: no zoom-in
        size = Mathf.SmoothDamp(size, targetSize, ref sizeVelocity, smoothTime);
        cam.orthographicSize = size;

        Vector3 targetFocus = game.Site + Vector3.up * focusHeight;
        focus = Vector3.SmoothDamp(focus, targetFocus, ref focusVelocity, smoothTime);

        shake = Mathf.Lerp(shake, 0f, shakeFade * Time.deltaTime);
        Vector3 jitter = Random.insideUnitSphere * shake;

        transform.position = focus - transform.forward * distance + jitter;
    }
}
