using UnityEngine;

/// <summary>A tiny flying cube that falls, shrinks and removes itself. No physics, so it is cheap.</summary>
public class Chip : MonoBehaviour
{
    private float gravity;
    private Vector3 velocity;
    private Vector3 startScale;
    private float lifetime;
    private float elapsed;

    public void Launch(Vector3 startVelocity, float seconds, float fallSpeed = 12f)
    {
        gravity = fallSpeed;
        velocity = startVelocity;
        lifetime = seconds;
        startScale = transform.localScale;
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        if (elapsed >= lifetime)
        {
            Destroy(gameObject);
            return;
        }

        velocity += Vector3.down * gravity * Time.deltaTime;
        transform.position += velocity * Time.deltaTime;
        transform.localScale = startScale * (1f - elapsed / lifetime);
    }
}
