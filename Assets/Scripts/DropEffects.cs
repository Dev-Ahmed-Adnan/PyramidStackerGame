using UnityEngine;

/// <summary>Visual impact for drops: a quick squash plus flying chips. Put this on the Game object.</summary>
[RequireComponent(typeof(StackGame))]
public class DropEffects : MonoBehaviour
{
    [SerializeField] private int cutChips = 6;
    [SerializeField] private int perfectChips = 12;
    [SerializeField] private int capstoneChips = 40;
    [SerializeField] private float windChipsPerSecond = 14f;

    // Points left on screen with our 45 degree camera.
    private static readonly Vector3 WindDirection = new Vector3(-0.7071f, 0f, 0.7071f);

    private float windTimer;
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

    // Blowing sand while the Khamaseen twist is active.
    private void Update()
    {
        if (game.State != StackGame.GameState.Playing || (game.ActiveTwist & Twist.Khamaseen) == 0) return;

        windTimer += Time.deltaTime * windChipsPerSecond;
        while (windTimer >= 1f)
        {
            windTimer -= 1f;
            Vector3 position = game.Site + Vector3.up * (game.TopY + Random.Range(-3f, 5f))
                - WindDirection * Random.Range(1f, 6f);
            GameObject chip = game.CreateChip(position, Random.Range(0.05f, 0.14f), game.Sand);
            chip.AddComponent<Chip>().Launch(WindDirection * Random.Range(7f, 12f), Random.Range(0.6f, 1.1f), 1f);
        }
    }

    private void OnDropped(DropKind kind, Transform block)
    {
        if (kind == DropKind.Miss) return;

        // Read the size first, because the squash changes it.
        Vector3 size = block.localScale;
        block.gameObject.AddComponent<Squash>();

        if (kind == DropKind.Cut) Burst(block.position, size, cutChips, 2f, game.Sand);
        else if (kind == DropKind.Perfect) Burst(block.position, size, perfectChips, 3f, game.Gold);
        else if (kind == DropKind.Capstone) Burst(block.position, size, capstoneChips, 6f, game.Gold);
    }

    // Chips start around the edge of the block and fly outwards.
    private void Burst(Vector3 center, Vector3 size, int count, float force, Color color)
    {
        for (int i = 0; i < count; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            Vector3 outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            Vector3 position = center + new Vector3(outward.x * size.x, 0f, outward.z * size.z) * 0.55f;

            GameObject chip = game.CreateChip(position, Random.Range(0.08f, 0.2f), color);
            Vector3 velocity = outward * force * Random.Range(0.4f, 1f) + Vector3.up * force * Random.Range(0.5f, 1.2f);
            chip.AddComponent<Chip>().Launch(velocity, Random.Range(0.5f, 0.9f));
        }
    }
}
