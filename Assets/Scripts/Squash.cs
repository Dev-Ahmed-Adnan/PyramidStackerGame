using UnityEngine;

/// <summary>Flattens a block for a moment, then springs it back to its real size.</summary>
public class Squash : MonoBehaviour
{
    private const float Duration = 0.15f;

    private Vector3 fullSize;
    private float elapsed;

    private void Awake()
    {
        fullSize = transform.localScale;
        Apply(0f);
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        float progress = Mathf.Clamp01(elapsed / Duration);
        Apply(progress);
        if (progress >= 1f) Destroy(this);
    }

    private void Apply(float progress)
    {
        float wide = Mathf.Lerp(1.08f, 1f, progress);
        float tall = Mathf.Lerp(0.7f, 1f, progress);
        transform.localScale = new Vector3(fullSize.x * wide, fullSize.y * tall, fullSize.z * wide);
    }
}
