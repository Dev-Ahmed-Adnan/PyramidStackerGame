using UnityEngine;

/// <summary>Slides a block back and forth until Stop() is called. StackGame adds this for you.</summary>
public class MovingBlock : MonoBehaviour
{
    private const float GustStrength = 0.45f;  // speed varies by plus or minus 45%
    private const float GustRate = 2.6f;
    private const float MirageInner = 0.25f;   // hidden between these fractions of the path
    private const float MirageOuter = 0.65f;

    private Vector3 center;
    private Vector3 direction;
    private float travel;
    private float speed;
    private bool gusts;
    private bool mirage;

    private float distance;
    private float gustTime;
    private Renderer blockRenderer;

    /// <summary>How many times the block has crossed from one side to the other.</summary>
    public int Passes { get { return Mathf.FloorToInt(distance / (travel * 2f)); } }

    /// <param name="direction">Axis to slide on. Flip its sign to start from the other side.</param>
    public void Launch(Vector3 center, Vector3 direction, float travel, float speed, Twist twist)
    {
        this.center = center;
        this.direction = direction;
        this.travel = travel;
        this.speed = speed;
        gusts = (twist & Twist.Khamaseen) != 0;
        mirage = (twist & Twist.Mirage) != 0;
        gustTime = Random.Range(0f, 10f); // so the gusts cannot be memorised
        distance = 0f;
        blockRenderer = GetComponent<Renderer>();
        Place();
    }

    public void Stop()
    {
        enabled = false;
        blockRenderer.enabled = true;
    }

    private void Update()
    {
        gustTime += Time.deltaTime;
        float gust = gusts ? 1f + GustStrength * Mathf.Sin(gustTime * GustRate) : 1f;
        distance += speed * gust * Time.deltaTime;
        Place();
    }

    private void Place()
    {
        // PingPong goes 0 -> 2*travel -> 0, so subtracting travel gives -travel..travel.
        float offset = Mathf.PingPong(distance, travel * 2f) - travel;
        transform.position = center + direction * offset;

        if (mirage)
        {
            float fromCenter = Mathf.Abs(offset) / travel;
            blockRenderer.enabled = fromCenter < MirageInner || fromCenter > MirageOuter;
        }
    }
}
