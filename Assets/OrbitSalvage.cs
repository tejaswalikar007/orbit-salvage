using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class OrbitSalvage : MonoBehaviour
{
    private const string BestKey = "OrbitSalvage.Best";
    private readonly List<SalvageItem> items = new();
    private readonly Sprite[] sprites = new Sprite[4];
    private readonly Color[] colors = { new(0.25f, 1f, 0.83f), new(1f, 0.75f, 0.32f), new(1f, 0.34f, 0.44f) };
    private readonly SpriteRenderer[] starfield = new SpriteRenderer[160];
    private Sprite glowSprite;
    private Rigidbody2D ship;
    private SpriteRenderer hull;
    private SpriteRenderer exhaust;
    private AudioSource sound;
    private AudioClip pickupSound;
    private AudioClip damageSound;
    private AudioClip launchSound;
    private AudioClip gameOverSound;
    private AudioSource engine;
    private float steering;
    private float feedbackUntil;
    private Vector2 feedbackPoint;
    private string feedbackText;
    private Color feedbackColor;
    private Camera view;
    private int score, best, lives;
    private float spawnTimer;
    private bool started;
    private float HalfWidth => view.orthographicSize * view.aspect;

    private void Start()
    {
        view = Camera.main;
        view.backgroundColor = new Color(0.025f, 0.045f, 0.10f);
        glowSprite = CreateGlowSprite();
        best = PlayerPrefs.GetInt(BestKey);
        lives = 3;
        for (int i = 0; i < sprites.Length; i++)
            sprites[i] = CreateSprite(i);

        var stars = new System.Random(126);
        for (int i = 0; i < starfield.Length; i++)
        {
            var star = new GameObject("Star");
            star.transform.SetParent(transform);
            star.transform.localPosition = new Vector3((float)stars.NextDouble() * 36 - 18, (float)stars.NextDouble() * 10 - 5);
            star.transform.localScale = Vector3.one * (0.075f + (float)stars.NextDouble() * 0.12f);
            var renderer = star.AddComponent<SpriteRenderer>();
            renderer.sprite = sprites[0];
            renderer.color = Color.Lerp(new Color(0.16f, 0.23f, 0.38f), new Color(0.66f, 0.80f, 0.96f), (float)stars.NextDouble());
            renderer.sortingOrder = -2;
            starfield[i] = renderer;
        }

        var player = new GameObject("Salvage ship");
        player.transform.SetParent(transform);
        player.transform.position = new Vector3(0, -view.orthographicSize + 0.85f);
        var shipVisual = new GameObject("Hull");
        shipVisual.transform.SetParent(player.transform, false);
        hull = shipVisual.AddComponent<SpriteRenderer>();
        hull.sprite = sprites[3];
        hull.sortingOrder = 2;
        ship = player.AddComponent<Rigidbody2D>();
        ship.bodyType = RigidbodyType2D.Kinematic;
        player.AddComponent<BoxCollider2D>().size = new Vector2(1.15f, 0.45f);

        var trail = new GameObject("Engine plume");
        trail.transform.SetParent(shipVisual.transform, false);
        trail.transform.localPosition = new Vector3(0, -0.32f);
        exhaust = trail.AddComponent<SpriteRenderer>();
        exhaust.sprite = sprites[0];
        exhaust.sortingOrder = 1;
        sound = player.AddComponent<AudioSource>();
        pickupSound = CreateTone("Pickup", 580f, 1040f, 0.16f);
        damageSound = CreateTone("Debris impact", 235f, 62f, 0.22f, metallic: true);
        launchSound = CreateTone("Launch", 330f, 850f, 0.44f);
        gameOverSound = CreateTone("Game over", 390f, 135f, 0.66f, leadIn: 0.20f);

        engine = player.AddComponent<AudioSource>();
        engine.playOnAwake = false;
        engine.loop = true;
        engine.volume = 0f;
        engine.clip = CreateEngineLoop();
    }

    private void FixedUpdate()
    {
        if (!started || lives == 0) return;
        var keyboard = Keyboard.current;
        float direction = 0;
        if (keyboard != null)
        {
            if (keyboard.leftArrowKey.isPressed || keyboard.aKey.isPressed) direction--;
            if (keyboard.rightArrowKey.isPressed || keyboard.dKey.isPressed) direction++;
        }
        steering = direction;
        float limit = Mathf.Max(0, HalfWidth - 0.65f);
        ship.MovePosition(new Vector2(Mathf.Clamp(ship.position.x + direction * 8.8f * Time.fixedDeltaTime, -limit, limit), ship.position.y));
    }

    private void Update()
    {
        AnimateFlight();
        if (engine.isPlaying)
        {
            engine.volume = Mathf.MoveTowards(engine.volume,
                0.10f + 0.08f * Mathf.Abs(steering), Time.deltaTime * 0.55f);
            engine.pitch = Mathf.MoveTowards(engine.pitch,
                1f + 0.16f * Mathf.Abs(steering), Time.deltaTime);
        }
        if (!started || lives == 0)
        {
            if (Keyboard.current?.enterKey.wasPressedThisFrame == true) StartRun();
            return;
        }

        spawnTimer -= Time.deltaTime;
        if (spawnTimer <= 0)
        {
            Spawn(Random.value < 0.55f ? 0 : Random.value < 0.36f ? 1 : 2,
                Random.Range(-1f, 1f) * Mathf.Max(0, HalfWidth - 0.45f), view.orthographicSize + 0.4f);
            spawnTimer = Mathf.Max(0.36f, 1.05f - score * 0.013f);
        }
        for (int i = items.Count - 1; i >= 0; i--)
        {
            if (items[i].transform.position.y < -view.orthographicSize - 0.55f)
                Remove(items[i]);
        }
    }

    private void StartRun()
    {
        foreach (var item in items)
        {
            item.gameObject.SetActive(false);
            Destroy(item.gameObject);
        }
        items.Clear();
        ship.position = new Vector2(0, ship.position.y);
        feedbackUntil = 0;
        steering = 0;
        score = 0;
        lives = 3;
        spawnTimer = 1.4f;
        started = true;
        sound.Stop();
        sound.PlayOneShot(launchSound, 0.44f);
        engine.volume = 0f;
        engine.pitch = 1f;
        engine.Play();
        float spread = Mathf.Min(2.3f, HalfWidth * 0.55f);
        Spawn(0, 0, view.orthographicSize + 0.3f);
        Spawn(1, -spread, view.orthographicSize + 1.6f);
        Spawn(2, spread, view.orthographicSize + 2.7f);
    }

    private void Spawn(int kind, float x, float y)
    {
        var item = new GameObject(new[] { "Battery", "Satellite part", "Debris" }[kind]);
        item.transform.SetParent(transform);
        item.transform.position = new Vector3(x, y);
        var artwork = new GameObject("Artwork");
        artwork.transform.SetParent(item.transform, false);
        var renderer = artwork.AddComponent<SpriteRenderer>();
        renderer.sprite = sprites[kind];
        renderer.sortingOrder = 2;

        var halo = new GameObject("Glow");
        halo.transform.SetParent(item.transform, false);
        var glow = halo.AddComponent<SpriteRenderer>();
        glow.sprite = glowSprite;
        glow.sortingOrder = 1;
        var collider = item.AddComponent<CircleCollider2D>();
        collider.radius = 0.29f;
        collider.isTrigger = true;
        var body = item.AddComponent<Rigidbody2D>();
        body.gravityScale = 0;
        body.constraints = RigidbodyConstraints2D.FreezeRotation;
        body.linearVelocity = Vector2.down * (2.7f + Mathf.Min(score * 0.09f, 4.8f));
        var salvage = item.AddComponent<SalvageItem>();
        salvage.Configure(kind, ship, Collect, renderer, glow, colors[kind]);
        items.Add(salvage);
    }

    private void Collect(SalvageItem item)
    {
        if (lives == 0 || !items.Contains(item)) return;
        feedbackPoint = view.WorldToScreenPoint(item.transform.position);
        feedbackUntil = Time.time + 0.75f;
        feedbackColor = colors[item.Kind];
        feedbackText = item.Kind == 2 ? "−1 LIFE" : item.Kind == 0 ? "+1" : "+3";
        sound.PlayOneShot(item.Kind == 2 ? damageSound : pickupSound, 0.35f);
        Remove(item);
        if (item.Kind == 2) lives--;
        else
        {
            score += item.Kind == 0 ? 1 : 3;
            if (score > best)
            {
                best = score;
                PlayerPrefs.SetInt(BestKey, best);
                PlayerPrefs.Save();
            }
        }
        Debug.Log($"Score: {score} | Lives: {lives}");
        if (lives == 0)
        {
            engine.Stop();
            sound.PlayOneShot(gameOverSound, 0.48f);
            foreach (var remaining in items)
                remaining.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
        }
    }

    private void Remove(SalvageItem item)
    {
        items.Remove(item);
        item.gameObject.SetActive(false);
        Destroy(item.gameObject);
    }

    private void AnimateFlight()
    {
        float elapsed = Time.time;
        float edge = view.orthographicSize;
        for (int i = 0; i < starfield.Length; i++)
        {
            Transform star = starfield[i].transform;
            Vector3 position = star.localPosition;
            position.y -= (0.20f + i % 3 * 0.40f) * Time.deltaTime;
            if (position.y < -edge) position.y += edge * 2;
            star.localPosition = position;
        }

        float pulse = 0.5f + 0.5f * Mathf.Sin(elapsed * 32f);
        exhaust.transform.localScale = new Vector3(0.38f + 0.13f * pulse, 0.46f + 0.25f * pulse, 1f);
        exhaust.color = new Color(0.35f, 0.70f + 0.22f * pulse, 1f, 0.62f + 0.30f * pulse);
        float hitFlash = feedbackText == "−1 LIFE" ? Mathf.Clamp01((feedbackUntil - elapsed) * 2.4f) : 0f;
        hull.color = Color.Lerp(Color.white, colors[2], hitFlash);
        hull.transform.rotation = Quaternion.Euler(0, 0,
            Mathf.LerpAngle(hull.transform.eulerAngles.z, lives > 0 ? -steering * 10f : 0f, Time.deltaTime * 10f));
    }

    private static AudioClip CreateEngineLoop()
    {
        const int sampleRate = 22050;
        var samples = new float[sampleRate];
        for (int i = 0; i < samples.Length; i++)
        {
            float cycle = 2f * Mathf.PI * i / sampleRate;
            float motor = 0.15f * Mathf.Sin(74f * cycle) + 0.065f * Mathf.Sin(148f * cycle)
                + 0.025f * Mathf.Sin(296f * cycle);
            samples[i] = motor * (0.76f + 0.24f * Mathf.Sin(11f * cycle));
        }
        var clip = AudioClip.Create("Engine hum", samples.Length, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static AudioClip CreateTone(string clipName, float startFrequency, float endFrequency,
        float duration, float leadIn = 0f, bool metallic = false)
    {
        const int sampleRate = 22050;
        int toneSamples = Mathf.RoundToInt(sampleRate * duration);
        int silentSamples = Mathf.RoundToInt(sampleRate * leadIn);
        var samples = new float[silentSamples + toneSamples];
        float phase = 0f;
        for (int i = 0; i < toneSamples; i++)
        {
            float progress = (float)i / toneSamples;
            phase += 2f * Mathf.PI * Mathf.Lerp(startFrequency, endFrequency, progress) / sampleRate;
            float envelope = Mathf.Min(progress * 20f, 1f) * (1f - progress);
            float wave = Mathf.Sin(phase);
            if (metallic)
                wave = wave * 0.7f + Mathf.Sin(phase * 2.43f) * 0.3f;
            samples[silentSamples + i] = wave * envelope * 0.5f;
        }
        var clip = AudioClip.Create(clipName, samples.Length, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static Sprite CreateGlowSprite()
    {
        const int size = 48;
        var texture = new Texture2D(size, size) { filterMode = FilterMode.Bilinear };
        var center = Vector2.one * ((size - 1) / 2f);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float radius = Vector2.Distance(new Vector2(x, y), center) / center.x;
            float alpha = Mathf.Pow(1f - Mathf.Clamp01(radius), 2f);
            texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
        }
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 48f);
    }

    private Sprite CreateSprite(int kind)
    {
        int width = kind == 3 ? 64 : 32;
        var texture = new Texture2D(width, 32) { filterMode = FilterMode.Point };
        for (int y = 0; y < 32; y++)
        for (int x = 0; x < width; x++)
        {
            float dx = Mathf.Abs(x - (width - 1) / 2f);
            float dy = Mathf.Abs(y - 15.5f);
            Color pixel = Color.clear;
            if (kind == 0 && ((dx < 8 && dy < 11) || (dx < 4 && y >= 27 && y <= 29)))
                pixel = dy > 8 || dx > 5 ? colors[0] : new Color(0.08f, 0.51f, 0.49f);
            if (kind == 1 && ((dx < 5 && dy < 11) || (dx < 15 && dy < 5)))
                pixel = dx < 4 ? colors[1] : new Color(0.28f, 0.55f, 0.92f);
            if (kind == 2 && dx + dy * 0.65f < 15 && dy < 12)
                pixel = (x + y * 2) % 9 < 3 ? colors[2] : new Color(0.56f, 0.21f, 0.33f);
            if (kind == 3 && y >= 6 && y < 29 && (dx < (30 - y) * 1.08f || (dy < 6 && dx < 27)))
                pixel = dx < 6 && y > 16 ? colors[0] : y < 10 ? new Color(0.26f, 0.58f, 1f) : new Color(0.76f, 0.88f, 1f);
            texture.SetPixel(x, y, pixel);
        }
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, width, 32), new Vector2(0.5f, 0.5f), 48f);
    }

    private void OnGUI()
    {
        if (view == null) return;
        var heading = new GUIStyle(GUI.skin.label) { fontSize = 25, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        var body = new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.MiddleCenter };
        GUI.Box(new Rect(14, 12, Screen.width - 28, 39), "");
        GUI.Label(new Rect(14, 12, Screen.width - 28, 39), $"SCORE  {score}      BEST  {best}      LIVES  {lives}", body);
        if (started && lives > 0)
        {
            float remaining = feedbackUntil - Time.time;
            if (remaining > 0f)
            {
                var popup = new GUIStyle(heading);
                Color tint = feedbackColor;
                tint.a = Mathf.Clamp01(remaining * 4f);
                popup.normal.textColor = tint;
                float x = Mathf.Clamp(feedbackPoint.x - 65f, 0f, Mathf.Max(0, Screen.width - 130f));
                float y = Screen.height - feedbackPoint.y - 38f - (0.75f - remaining) * 70f;
                GUI.Label(new Rect(x, y, 130f, 36f), feedbackText, popup);
            }
            return;
        }
        float width = Mathf.Min(430, Screen.width - 28);
        var panel = new Rect((Screen.width - width) / 2, (Screen.height - 194) / 2, width, 194);
        GUI.Box(panel, "");
        GUI.Label(new Rect(panel.x, panel.y + 15, width, 39), started ? "Game Over" : "Orbit Salvage", heading);
        GUI.Label(new Rect(panel.x, panel.y + 62, width, 22), started ? $"Final score  {score}     Best  {best}" : "Arrow keys or A / D to steer", body);
        GUI.Label(new Rect(panel.x, panel.y + 88, width, 22), "Battery +1   •   Satellite +3   •   Debris −1 life", body);
        if (GUI.Button(new Rect(panel.center.x - 76, panel.y + 132, 152, 36), started ? "Play Again" : "Start Run"))
            StartRun();
    }
}
