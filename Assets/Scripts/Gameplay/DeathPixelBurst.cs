using UnityEngine;

/// <summary>A small, reusable burst of square sprites for the player's death.</summary>
internal sealed class DeathPixelBurst
{
    private const int PixelCount = 12;
    private static readonly Color32[] Greens =
    {
        new Color32(180, 247, 83, 255),
        new Color32(110, 220, 65, 255),
        new Color32(62, 177, 64, 255),
        new Color32(220, 255, 145, 255)
    };

    private readonly GameObject root;
    private readonly Sprite square;
    private readonly SpriteRenderer[] pixels = new SpriteRenderer[PixelCount];
    private Vector3 origin;

    public DeathPixelBurst(Transform owner, SpriteRenderer source)
    {
        root = new GameObject("Death Pixel Burst");
        root.transform.SetParent(owner, true);
        root.SetActive(false);
        square = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 1f, 1f),
            new Vector2(0.5f, 0.5f), 1f);
        for (int i = 0; i < pixels.Length; i++)
        {
            var pixel = new GameObject("Death Pixel").AddComponent<SpriteRenderer>();
            pixel.transform.SetParent(root.transform, false);
            pixel.sprite = square;
            if (source != null)
            {
                pixel.sortingLayerID = source.sortingLayerID;
                pixel.sortingOrder = source.sortingOrder + 2;
            }
            pixels[i] = pixel;
        }
    }

    public void Show(Vector3 position)
    {
        origin = position;
        Update(0f);
        root.SetActive(true);
    }

    public void Update(float progress)
    {
        progress = Mathf.Clamp01(progress);
        float motion = 1f - (1f - progress) * (1f - progress);
        float fade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.43f, 1f, progress));
        for (int i = 0; i < pixels.Length; i++)
        {
            float angle = (i + 0.3f) * 2f * Mathf.PI / PixelCount;
            var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle));
            float distance = 0.26f + (1.35f + i % 4 * 0.34f) * motion;
            Vector3 position = origin + direction * distance;
            position.y -= 0.30f * progress * progress;
            float spin = i % 2 == 0 ? 68f : -68f;
            SpriteRenderer pixel = pixels[i];
            pixel.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, progress * spin));
            float size = (0.24f + i % 3 * 0.055f) * Mathf.Lerp(1f, 0.45f, progress);
            pixel.transform.localScale = new Vector3(size, size, 1f);
            Color color = Greens[i % Greens.Length];
            color.a = fade;
            pixel.color = color;
        }
    }

    public void Hide()
    {
        root.SetActive(false);
    }

    public void Dispose()
    {
        Object.Destroy(square);
    }
}
