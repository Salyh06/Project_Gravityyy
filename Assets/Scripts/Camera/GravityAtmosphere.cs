using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Scenery-only dust and leaves that drift with the current gravity direction.</summary>
[RequireComponent(typeof(Camera))]
[DefaultExecutionOrder(100)]
public sealed class GravityAtmosphere : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)] private float opacity = 0.40f;

    private const int Columns = 10;
    private const int Rows = 5;
    private const int MoteCount = Columns * Rows;
    private const float EdgePadding = 0.7f;

    private struct Mote
    {
        public SpriteRenderer renderer;
        public Vector2 position;
        public Vector2 velocity;
        public float fallSpeed;
        public float phase;
        public float size;
        public bool leaf;
    }

    private readonly Mote[] motes = new Mote[MoteCount];
    private Camera view;
    private GravityManager gravity;
    private Vector2 down = Vector2.down;
    private GameObject particleRoot;
    private Texture2D atlas;
    private Sprite dustSprite;
    private Sprite leafSprite;
    private float age;
    private static readonly Color DustColor = new Color32(245, 214, 161, 255);
    private static readonly Color LeafColor = new Color32(232, 172, 120, 255);
    private static readonly Color CoolDustColor = new Color32(164, 201, 222, 255);

    private void OnEnable()
    {
        BindGravity();
        if (particleRoot != null) particleRoot.SetActive(true);
    }

    private void Start()
    {
        view = GetComponent<Camera>();
        BindGravity();
        CreateMotes();
    }

    private void BindGravity()
    {
        var current = GravityManager.Instance;
        if (gravity == current && gravity != null) return;
        if (gravity != null) gravity.OnGravityChanged -= SetDirection;
        gravity = current;
        if (gravity == null) return;

        SetDirection(gravity.CurrentGravityDirection);
        gravity.OnGravityChanged += SetDirection;
    }

    private void SetDirection(Vector2 direction)
    {
        down = direction;
    }

    private void OnDisable()
    {
        if (gravity != null) gravity.OnGravityChanged -= SetDirection;
        gravity = null;
        if (particleRoot != null) particleRoot.SetActive(false);
    }

    private void OnDestroy()
    {
        if (particleRoot != null) Destroy(particleRoot);
        if (dustSprite != null) Destroy(dustSprite);
        if (leafSprite != null) Destroy(leafSprite);
        if (atlas != null) Destroy(atlas);
    }

    private void CreateMotes()
    {
        CreateSprites();
        particleRoot = new GameObject("Atmospheric Motes");
        SceneManager.MoveGameObjectToScene(particleRoot, gameObject.scene);
        var random = new System.Random(8369);
        Vector2 center = view.transform.position;
        Vector2 halfView = HalfView();

        for (int i = 0; i < motes.Length; i++)
        {
            ref Mote mote = ref motes[i];
            mote.leaf = i % 4 == 0;
            mote.renderer = new GameObject(mote.leaf ? "Leaf" : "Dust").AddComponent<SpriteRenderer>();
            mote.renderer.transform.SetParent(particleRoot.transform, false);
            mote.renderer.sprite = mote.leaf ? leafSprite : dustSprite;
            mote.renderer.sortingOrder = -6;

            float x = (i % Columns + 0.12f + (float)random.NextDouble() * 0.76f) / Columns;
            float y = (i / Columns + 0.12f + (float)random.NextDouble() * 0.76f) / Rows;
            mote.position = center + Vector2.Scale(new Vector2(2f * x - 1f, 2f * y - 1f), halfView);
            mote.fallSpeed = 1.7f + (float)random.NextDouble() * 1.5f;
            mote.phase = (float)random.NextDouble() * Mathf.PI * 2f;
            mote.size = (mote.leaf ? 0.52f : 0.34f) + (float)random.NextDouble() * 0.16f;
            mote.velocity = down * mote.fallSpeed;
            DrawMote(i);
        }
    }

    private Vector2 HalfView()
    {
        return new Vector2(view.orthographicSize * view.aspect, view.orthographicSize);
    }

    private void LateUpdate()
    {
        if (particleRoot == null) return;
        if (gravity == null) BindGravity();

        float delta = Time.deltaTime;
        if (delta <= 0f) return;

        age += delta;
        Vector2 center = view.transform.position;
        Vector2 halfView = HalfView() + Vector2.one * EdgePadding;
        var tangent = new Vector2(-down.y, down.x);
        float steering = 1f - Mathf.Exp(-12f * delta);

        for (int i = 0; i < motes.Length; i++)
        {
            ref Mote mote = ref motes[i];
            float sway = Mathf.Sin(age * 1.8f + mote.phase) * (mote.leaf ? 0.55f : 0.22f);
            Vector2 aim = down * mote.fallSpeed + tangent * sway;
            mote.velocity = Vector2.Lerp(mote.velocity, aim, steering);
            mote.position += mote.velocity * delta;
            mote.position.x = Wrap(mote.position.x, center.x, halfView.x);
            mote.position.y = Wrap(mote.position.y, center.y, halfView.y);
            DrawMote(i);
        }
    }

    private static float Wrap(float coordinate, float center, float halfWidth)
    {
        float offset = coordinate - center;
        if (offset >= -halfWidth && offset <= halfWidth) return coordinate;
        return center - halfWidth + Mathf.Repeat(offset + halfWidth, halfWidth * 2f);
    }

    private void DrawMote(int index)
    {
        ref Mote mote = ref motes[index];
        Color color = mote.leaf ? LeafColor : index % 3 == 0 ? CoolDustColor : DustColor;
        float shimmer = 0.79f + 0.21f * Mathf.Sin(age * 1.45f + mote.phase);
        color.a = opacity * shimmer * (mote.leaf ? 1f : 0.82f);
        mote.renderer.color = color;
        Transform visual = mote.renderer.transform;
        float angle = mote.leaf ? Mathf.Sin(age * 1.1f + mote.phase) * 28f : 0f;
        visual.SetPositionAndRotation(mote.position, Quaternion.Euler(0f, 0f, angle));
        visual.localScale = Vector3.one * mote.size;
    }

    private void CreateSprites()
    {
        atlas = new Texture2D(10, 5, TextureFormat.RGBA32, false)
        {
            name = "Atmosphere Pixels",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };

        var pixels = new Color32[50];
        for (int y = 0; y < 5; y++)
        for (int x = 0; x < 5; x++)
        {
            int distance = Mathf.Abs(x - 2) + Mathf.Abs(y - 2);
            byte dust = (byte)(distance == 0 ? 255 : distance == 1 ? 75 : 0);
            pixels[y * 10 + x] = new Color32(255, 255, 255, dust);

            int diagonal = Mathf.Abs(x - y);
            byte leaf = (byte)(diagonal == 0 ? (x == 0 || x == 4 ? 125 : 255)
                : diagonal == 1 && x > 0 && y > 0 ? 125 : 0);
            pixels[y * 10 + x + 5] = new Color32(255, 255, 255, leaf);
        }

        atlas.SetPixels32(pixels);
        atlas.Apply(false, true);
        var pivot = new Vector2(0.5f, 0.5f);
        dustSprite = Sprite.Create(atlas, new Rect(0f, 0f, 5f, 5f), pivot, 5f);
        leafSprite = Sprite.Create(atlas, new Rect(5f, 0f, 5f, 5f), pivot, 5f);
    }
}
