using System;
using UnityEngine;

public sealed class SalvageItem : MonoBehaviour
{
    public int Kind { get; private set; }
    private Rigidbody2D ship;
    private Action<SalvageItem> onCatch;
    private SpriteRenderer artwork;
    private SpriteRenderer glow;
    private Color accent;
    private float phase;
    private float age;
    private float spin;

    public void Configure(int kind, Rigidbody2D player, Action<SalvageItem> handler,
        SpriteRenderer itemArtwork, SpriteRenderer itemGlow, Color itemAccent)
    {
        Kind = kind;
        ship = player;
        onCatch = handler;
        artwork = itemArtwork;
        glow = itemGlow;
        accent = itemAccent;
        phase = UnityEngine.Random.Range(0f, 2f * Mathf.PI);
        spin = (UnityEngine.Random.value < 0.5f ? -1f : 1f) * UnityEngine.Random.Range(105f, 155f);
        Animate();
    }

    private void Update()
    {
        age += Time.deltaTime;
        Animate();
    }

    private void Animate()
    {
        float pulse = 0.5f + 0.5f * Mathf.Sin(age * 7f + phase);
        float angle;
        float brightness;

        switch (Kind)
        {
            case 0:
                angle = Mathf.Sin(age * 4f + phase) * 12f;
                brightness = 0.5f + 0.5f * pulse;
                break;
            case 1:
                angle = Mathf.Sin(age * 5f + phase) * 27f;
                brightness = 0.35f + 0.65f * Mathf.Pow(pulse, 6f);
                break;
            default:
                angle = age * spin + phase * Mathf.Rad2Deg;
                brightness = 0.32f + 0.4f * pulse;
                break;
        }

        artwork.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        artwork.color = Color.Lerp(new Color(0.78f, 0.78f, 0.84f), Color.white, brightness);
        glow.color = new Color(accent.r, accent.g, accent.b, brightness * 0.66f);
        glow.transform.localScale = Vector3.one * (1.28f + 0.40f * brightness);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.attachedRigidbody == ship) onCatch(this);
    }
}
