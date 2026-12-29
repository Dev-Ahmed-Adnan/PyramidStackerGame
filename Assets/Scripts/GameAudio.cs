using UnityEngine;

/// <summary>Plays a sound for each drop. Put this on the Game object and drag in the five clips.</summary>
[RequireComponent(typeof(StackGame))]
[RequireComponent(typeof(AudioSource))]
public class GameAudio : MonoBehaviour
{
    [SerializeField] private AudioClip drop;
    [SerializeField] private AudioClip cut;
    [SerializeField] private AudioClip perfect;
    [SerializeField] private AudioClip capstone;
    [SerializeField] private AudioClip miss;

    // Perfect streaks climb the Hijaz scale (in semitones) for an Egyptian feel.
    private static readonly int[] Hijaz = { 0, 1, 4, 5, 7, 8, 10, 12 };

    private StackGame game;
    private AudioSource source;

    private void Awake()
    {
        game = GetComponent<StackGame>();
        source = GetComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
    }

    private void OnEnable()
    {
        game.Dropped += OnDropped;
    }

    private void OnDisable()
    {
        game.Dropped -= OnDropped;
    }

    /// <summary>Cheerful sound for buying a skin.</summary>
    public void PlayReward()
    {
        if (capstone == null) return;
        source.pitch = 1.2f;
        source.PlayOneShot(capstone);
    }

    private void OnDropped(DropKind kind, Transform block)
    {
        float pitch = 1f;
        AudioClip clip = drop;

        switch (kind)
        {
            case DropKind.Cut:
                clip = cut;
                break;
            case DropKind.Perfect:
                clip = perfect;
                int step = Mathf.Clamp(game.Combo - 1, 0, Hijaz.Length - 1);
                pitch = Mathf.Pow(2f, Hijaz[step] / 12f);
                break;
            case DropKind.Capstone:
                clip = capstone;
                break;
            case DropKind.Miss:
                clip = miss;
                break;
        }

        if (clip == null) return;
        source.pitch = pitch;
        source.PlayOneShot(clip);
    }
}
