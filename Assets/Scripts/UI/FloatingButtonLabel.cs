using System.Collections.Generic;
using UnityEngine;

/// <summary>Pointer-driven letter motion and spring return shared by menu buttons.</summary>
internal sealed class FloatingButtonLabel
{
    private sealed class Letter
    {
        public string text;
        public Vector2 home;
        public Vector2 position;
        public Vector2 velocity;
        public float angle;
        public float angularVelocity;
        public float radius;
        public float phase;
        public float returnDelay;
    }

    private readonly System.Random random = new System.Random();
    private Letter[] letters;
    private GUIStyle layoutStyle;
    private bool active;
    private bool moving;
    private float gustTime;
    private float returnTime;

    public FloatingButtonLabel(Rect bounds)
    {
        Bounds = bounds;
    }

    public Rect Bounds { get; }
    public float Hover { get; private set; }
    public bool IsInitialized => letters != null;

    public void SetText(string text, GUIStyle style, bool centered)
    {
        if (letters != null && layoutStyle == style) return;

        layoutStyle = style;
        float left = centered ? -style.CalcSize(new GUIContent(text)).x * 0.5f : 34f - Bounds.width * 0.5f;
        var layout = new List<Letter>();
        for (int i = 0; i < text.Length; i++)
        {
            if (char.IsWhiteSpace(text[i])) continue;
            string glyph = text[i].ToString();
            float width = style.CalcSize(new GUIContent(glyph)).x;
            float end = style.CalcSize(new GUIContent(text.Substring(0, i + 1))).x;
            var home = new Vector2(left + end - width * 0.5f, 0f);
            layout.Add(new Letter
            {
                text = glyph, home = home, position = home,
                radius = Mathf.Clamp(width * 0.46f, 5f, 11f)
            });
        }

        letters = layout.ToArray();
        Reset();
    }

    public void Reset()
    {
        active = false;
        moving = false;
        Hover = 0f;
        if (letters == null) return;
        foreach (Letter letter in letters)
        {
            letter.position = letter.home;
            letter.velocity = Vector2.zero;
            letter.angle = 0f;
            letter.angularVelocity = 0f;
        }
    }

    public void Step(bool hovered, float elapsed, float hoverSpeed = 12f,
        float upwardGravity = 160f, float spring = 115f, float damping = 15f)
    {
        if (letters == null) return;

        if (hovered && !active) Scatter();
        if (!hovered && active) BeginReturn();
        active = hovered;
        elapsed = Mathf.Min(elapsed, 0.1f);
        Hover = Mathf.MoveTowards(Hover, active ? 1f : 0f, elapsed * Mathf.Max(1f, hoverSpeed));
        if (!moving) return;

        // Short steps keep contacts and springs stable even when gameplay time is frozen.
        int steps = Mathf.Max(1, Mathf.CeilToInt(elapsed / (1f / 120f)));
        for (int step = 0; step < steps; step++)
            SimulateLetters(elapsed / steps, upwardGravity, spring, damping);
    }

    public void Draw(Vector2 origin, GUIStyle style, Color color)
    {
        foreach (Letter letter in letters)
        {
            Vector2 center = origin + letter.position;
            Matrix4x4 matrix = GUI.matrix;
            // Rotate in reference space before scaling the canvas.
            GUI.matrix = matrix * Matrix4x4.TRS(new Vector3(center.x, center.y, 0f),
                Quaternion.Euler(0f, 0f, letter.angle), Vector3.one) *
                Matrix4x4.Translate(new Vector3(-center.x, -center.y, 0f));
            var rect = new Rect(center.x - 22f, center.y - 19f, 44f, 38f);
            style.normal.textColor = ForestUi.Fade(ForestUi.Shadow, color.a * 0.8f);
            GUI.Label(new Rect(rect.x + 1f, rect.y + 2f, rect.width, rect.height), letter.text, style);
            style.normal.textColor = color;
            GUI.Label(rect, letter.text, style);
            GUI.matrix = matrix;
        }
    }

    private float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());

    private void Scatter()
    {
        if (letters == null) return;
        moving = true;
        gustTime = Range(0.12f, 0.35f);
        foreach (Letter letter in letters)
        {
            letter.velocity = new Vector2(Range(-95f, 95f), Range(-155f, -70f));
            letter.angularVelocity = Range(-160f, 160f);
            letter.phase = Range(0f, Mathf.PI * 2f);
        }
    }

    private void BeginReturn()
    {
        returnTime = 0f;
        if (letters == null) return;
        foreach (Letter letter in letters)
        {
            // Preserve momentum; each letter catches its own spring a moment apart.
            letter.returnDelay = Range(0f, 0.1f);
            letter.velocity *= 0.48f;
            letter.angularVelocity *= 0.4f;
        }
    }

    private void SimulateLetters(float dt, float upwardGravity, float spring, float damping)
    {
        if (!active)
        {
            AnimateReturn(dt, spring, damping);
            return;
        }

        gustTime -= dt;
        bool gust = gustTime <= 0f;
        if (gust) gustTime = Range(0.25f, 0.6f);
        float halfWidth = Bounds.width * 0.5f - 22f;
        foreach (Letter letter in letters)
        {
            float sideways = Mathf.Sin(Time.unscaledTime * 2.7f + letter.phase) * 85f;
            letter.velocity += new Vector2(sideways, -upwardGravity) * dt;
            if (gust) letter.velocity.x += Range(-40f, 40f);
            letter.velocity *= Mathf.Exp(-0.24f * dt);
            letter.position += letter.velocity * dt;
            letter.angle = Mathf.Repeat(letter.angle + letter.angularVelocity * dt + 180f, 360f) - 180f;
            KeepInside(letter, halfWidth);
        }

        // Pairwise contact impulses make letters bump and exchange sideways momentum.
        for (int pass = 0; pass < 2; pass++)
        {
            for (int i = 0; i < letters.Length; i++)
            for (int j = i + 1; j < letters.Length; j++)
                ResolveContact(letters[i], letters[j]);
            foreach (Letter letter in letters) KeepInside(letter, halfWidth);
        }
    }

    private void KeepInside(Letter letter, float halfWidth)
    {
        float left = -halfWidth + letter.radius;
        float right = halfWidth - letter.radius;
        float top = -Bounds.height * 0.5f - 26f + letter.radius;
        float bottom = Bounds.height * 0.5f + 7f - letter.radius;
        if (letter.position.x < left || letter.position.x > right)
        {
            letter.position.x = Mathf.Clamp(letter.position.x, left, right);
            letter.velocity.x = letter.position.x <= left ? Mathf.Abs(letter.velocity.x) * 0.8f : -Mathf.Abs(letter.velocity.x) * 0.8f;
            letter.angularVelocity = -letter.angularVelocity * 0.7f;
        }
        if (letter.position.y < top)
        {
            letter.position.y = top;
            // A fresh kick at the ceiling avoids a frozen row after a long hover.
            letter.velocity.y = Mathf.Max(48f, Mathf.Abs(letter.velocity.y) * 0.72f);
            letter.velocity.x += Range(-24f, 24f);
            letter.angularVelocity += Range(-55f, 55f);
        }
        else if (letter.position.y > bottom)
        {
            letter.position.y = bottom;
            letter.velocity.y = -Mathf.Abs(letter.velocity.y) * 0.7f;
        }
        letter.velocity = Vector2.ClampMagnitude(letter.velocity, 240f);
        letter.angularVelocity = Mathf.Clamp(letter.angularVelocity, -200f, 200f);
    }

    private static void ResolveContact(Letter a, Letter b)
    {
        Vector2 delta = b.position - a.position;
        float minimum = a.radius + b.radius;
        float sqrDistance = delta.sqrMagnitude;
        if (sqrDistance >= minimum * minimum) return;
        float distance = Mathf.Sqrt(sqrDistance);
        Vector2 normal = distance > 0.001f ? delta / distance : Vector2.right;
        Vector2 correction = normal * ((minimum - distance) * 0.5f);
        a.position -= correction;
        b.position += correction;
        float closingSpeed = Vector2.Dot(b.velocity - a.velocity, normal);
        if (closingSpeed >= 0f) return;
        Vector2 impulse = normal * (-(1f + 0.72f) * closingSpeed * 0.5f);
        a.velocity -= impulse;
        b.velocity += impulse;
        float spin = (normal.x * impulse.y - normal.y * impulse.x) * 3f + impulse.x * 0.75f;
        a.angularVelocity -= spin;
        b.angularVelocity += spin;
    }

    private void AnimateReturn(float dt, float springForce, float damping)
    {
        returnTime += dt;
        bool settled = true;
        foreach (Letter letter in letters)
        {
            if (returnTime < letter.returnDelay)
            {
                letter.position += letter.velocity * dt;
                letter.angle += letter.angularVelocity * dt;
                settled = false;
                continue;
            }
            Vector2 spring = (letter.home - letter.position) * springForce - letter.velocity * damping;
            letter.velocity += spring * dt;
            letter.position += letter.velocity * dt;
            float angleToHome = Mathf.DeltaAngle(letter.angle, 0f);
            letter.angularVelocity += (angleToHome * springForce - letter.angularVelocity * damping) * dt;
            letter.angle += letter.angularVelocity * dt;
            bool atRest = (letter.home - letter.position).sqrMagnitude < 0.01f &&
                letter.velocity.sqrMagnitude < 0.1f && Mathf.Abs(angleToHome) < 0.15f && Mathf.Abs(letter.angularVelocity) < 0.5f;
            if (!atRest) { settled = false; continue; }
            letter.position = letter.home;
            letter.velocity = Vector2.zero;
            letter.angle = 0f;
            letter.angularVelocity = 0f;
        }
        moving = !settled;
    }
}
