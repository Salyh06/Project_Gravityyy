using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>Lesson progress is independent of momentary ground contact.</summary>
[DisallowMultipleComponent]
public class LevelStartTutorial : MonoBehaviour
{
    public GravityPlayerController player;
    public Font pixelFont;
    [SerializeField] private Texture2D leaves;
    [SerializeField] private GameObject gravityGate, alignmentGate, focusGate, secondFocusGate;
    [SerializeField] private GameObject crossingGate, ridgeGate, glideGate;

    private Rigidbody2D body;
    private Camera view;
    private bool reachedFocus, flewUp, aligned, crossedUp, alignedRidge;
    private float airTime;
    private int lastStone;
    private float savedUntil;
    private float X => player.transform.position.x;
    private float Y => player.transform.position.y;
    private Vector2 Down => GravityManager.Instance == null ? Vector2.down : GravityManager.Instance.CurrentGravityDirection;
    private static bool Closed(GameObject gate) => gate != null && gate.activeSelf;

    public bool CanThrow => (X >= 27f && X < 95f) || (X >= 205f && X < 285f) || X >= 379f;
    public bool CanAlign => (X >= 94f && X < 120f) || (X >= 282f && X < 351f) || X >= 379f;
    public bool CanUseFocus => reachedFocus || X >= 120f;
    public bool ShowFocusLesson => reachedFocus || X >= 119f;

    // Only save the far side of a crossing once its return to the floor was earned.
    public bool CanRemember(int stone)
    {
        if (stone == 2) return !Closed(gravityGate);
        if (stone == 6) return !Closed(crossingGate);
        return true;
    }

    private void Awake()
    {
        if (player == null) player = GetComponent<GravityPlayerController>();
        body = player.GetComponent<Rigidbody2D>();
        if (pixelFont == null) pixelFont = player.hudPixelFont;
        view = Camera.main;
    }

    private void Update()
    {
        if (!player.enabled || LevelFlowController.IsGameplayPaused) return;
        reachedFocus |= X >= 120f;
        if (player.IsRespawning) { ResetAttempt(); return; }
#if ENABLE_INPUT_SYSTEM
        bool retry = Keyboard.current != null && Keyboard.current.tKey.wasPressedThisFrame;
#else
        bool retry = Input.GetKeyDown(KeyCode.T);
#endif
        if (retry)
        {
            ResetAttempt();
            player.RetryTutorialSection();
            return;
        }
        if (player.CurrentCheckpointIndex > lastStone)
        {
            lastStone = player.CurrentCheckpointIndex;
            savedUntil = LevelFlowController.GameplayUnscaledTime + 1.35f;
        }

        bool landed = player.IsGrounded && Down.y < -0.9f && Y < 3f;
        if (Closed(gravityGate))
        {
            flewUp |= X >= 27f && Down.y > 0.8f;
            if (flewUp && X >= 82f && landed) gravityGate.SetActive(false);
        }
        if (Closed(crossingGate))
        {
            crossedUp |= X >= 251f && X < 282f && Y > 18f && Down.y > 0.8f && player.IsGrounded;
            if (crossedUp && X >= 270f && landed) crossingGate.SetActive(false);
        }
        if (Closed(focusGate)) PracticeAirFocus(focusGate, 137, 145);
        else if (Closed(secondFocusGate)) PracticeAirFocus(secondFocusGate, 181, 192);
        else if (Closed(glideGate)) PracticeAirFocus(glideGate, 317, 331);
    }

    private void ResetAttempt()
    {
        airTime = 0;
        aligned = alignedRidge = flewUp = crossedUp = false;
        savedUntil = 0;
    }

    private void PracticeAirFocus(GameObject gate, float edge, float landing)
    {
        if (X < edge && player.IsGrounded) airTime = 0;
        if (X >= edge && X < landing && !player.IsGrounded && player.IsFocusActive && body.linearVelocity.x > 2f)
            airTime += Time.unscaledDeltaTime;
        if (X >= landing && player.IsGrounded && Y < 3f && airTime >= 0.18f)
        {
            gate.SetActive(false);
            airTime = 0;
        }
    }

    public void RecordSurfaceAlignment(Vector2 direction)
    {
        if (X < 120f) CheckSlope(alignmentGate, ref aligned, X - 98f, direction);
        else if (X >= 282f) CheckSlope(ridgeGate, ref alignedRidge, X - 286f, direction);
    }

    private static void CheckSlope(GameObject gate, ref bool onSlope, float offset, Vector2 direction)
    {
        if (!Closed(gate)) return;
        if (offset >= 0f && offset <= 12.3f && Mathf.Abs(direction.x) > 0.25f && direction.y < -0.65f)
            onSlope = true;
        if (onSlope && offset > 12.3f && direction.y < -0.97f) gate.SetActive(false);
    }

    private struct Tip
    {
        public readonly string title, message;
        public readonly string[] keys;
        public Tip(string title, string message, params string[] keys)
        {
            this.title = title;
            this.message = message;
            this.keys = keys;
        }
    }

    private static readonly Tip Move = new Tip("01   Kök Mağarası", "A ve D ile yürü. Boşluğa yaklaşınca zıpla.", "A", "D", "SPACE");
    private static readonly Tip Jump = new Tip("01   Sıçra", "Kenara yaklaşınca sağa doğru zıpla.", "D", "SPACE");
    private static readonly Tip Brake = new Tip("01   İniş", "Havada A ile frenle. Sonra ikinci boşluğu aş.", "A", "D", "SPACE");
    private static readonly Tip ThrowUp = new Tip("02   Yerçekimi", "Tam yukarı nişan al. Küre tavana çarpınca yükselirsin.", "SOL TIK");
    private static readonly Tip Ceiling = new Tip("02   Tavan yolu", "Tavanda da sağa gidebilirsin. Dikenleri geride bırak.", "D");
    private static readonly Tip ReturnDown = new Tip("02   Dönüş", "Altında düz zemin varken küreyi aşağı fırlat.", "SOL TIK");
    private static readonly Tip Slope = new Tip("03   Yüzeye tutun", "Eğimdeyken R veya sağ tık ile rampaya tutun.", "R", "SAĞ TIK");
    private static readonly Tip LevelOut = new Tip("03   Denge", "Düzlüğe çık. Tekrar R ile çekimi aşağı çevir.", "D", "R");
    private static readonly Tip Slow = new Tip("04   Zamanı yavaşlat", "Shift'i basılı tut. Yerde bırakınca enerji dolar.", "SHIFT");
    private static readonly Tip Launch = new Tip("04   Alçak geçit", "İşaretten düz zıpla. Düşerken Shift ve D'ye bas.", "SPACE");
    private static readonly Tip Duck = new Tip("04   Süzül", "Düşerken zamanı yavaşlat ve dikenlerin altından geç.", "SHIFT", "D");
    private static readonly Tip Steer = new Tip("05   Hava dümeni", "Zıpla. Havada Shift ile hızlan, A ile inişini kısalt.", "SPACE", "SHIFT", "D");
    private static readonly Tip Invert = new Tip("06   Ters geçit", "Küreyi tavana at. Yukarıda bir engel seni bekliyor.", "SOL TIK");
    private static readonly Tip ReverseJump = new Tip("06   Ters sıçrayış", "Turuncu işarette zıpla. Shift ile dikenleri aş.", "D", "SPACE", "SHIFT");
    private static readonly Tip ReturnToRidge = new Tip("06   İniş alanı", "Tavanda sağa ilerle. Taşın üstünde dur ve aşağı at.", "D", "SOL TIK");
    private static readonly Tip Ridge = new Tip("07   Son yokuş", "Rampaya tutun. Yukarıda düz zemine yeniden hizalan.", "D", "R");
    private static readonly Tip Glide = new Tip("08   Uzun uçuş", "Kenardan zıpla. Havada Shift ve D ile uzağa süzül.", "SPACE", "SHIFT", "D");
    private static readonly Tip Finish = new Tip("09   Ormana doğru", "Geçit açıldı. Fenerli kemerden geç.", "D");
    private static readonly Tip RetryGap = new Tip("Bir daha dene", "Son taşa dön. Çukuru havada Shift kullanarak geç.", "T");
    private static readonly Tip RetryCeiling = new Tip("Tekrar dene", "Son taşa dön. Dikenlerin ötesinde tavana tutun.", "T");
    private static readonly Tip RetrySlope = new Tip("Rampaya dön", "Biraz geri git. Eğime dokunurken R tuşuna bas.", "A", "R");
    private static readonly Tip PrepareDrop = new Tip("02   Dönüş", "Taşın üstünde dur. Küreyi aşağı atmaya hazırlan.", "D");
    private static readonly Tip PrepareRidge = new Tip("06   Tavan yolu", "Tavana in. Shift ile yavaşla, taşın üstünde dur.", "D");
    private static readonly Tip Apex = new Tip("04   Sıçra", "Düşüş başlar başlamaz iki tuşa birlikte bas.", "SHIFT", "D");
    private static readonly Tip Mushroom = new Tip("09   Yaylı mantar", "Mantarın şapkasına zıpla. Seni yukarı fırlatır.", "D", "SPACE");
    private static readonly Tip Bounce = new Tip("09   Sıçrama", "Yükselirken sağa süzül ve duvarı aş.", "SHIFT", "D");
    private static readonly Tip RetryBounce = new Tip("09   Bir adım geri", "Mantarın üstüne zıpla ya da T ile tekrar dene.", "A", "SPACE", "T");
    private static readonly Tip LandRidge = new Tip("06   Dönüş", "Çekim değişiyor. İnişte sağdaki rampaya yönel.", "D");
    private static readonly Tip Land = new Tip("02   İniş", "Kayıt taşının yanında yere in.", "D");

    // The rolling oval can lose its ground cast briefly while still on a ledge.
    // Keep the floor prompt through those frames, but respond immediately to Jump().
    private bool OnLessonFloor(float surfaceY)
    {
        if (player.IsJumpInProgress) return false;
        float height = Y - surfaceY;
        return height >= 0f && height <= 1.55f;
    }

    private Tip Hint()
    {
        if (X < 4f) return Move;
        if (X < 14f) return Jump;
        if (X < 27f) return Brake;
        if (X < 94f && Closed(gravityGate))
        {
            if (Down.y < 0.8f) return flewUp && X >= 82f ? Land : ThrowUp;
            return X < 66f ? Ceiling : X < 83f ? PrepareDrop : ReturnDown;
        }
        if (X < 119f && Closed(alignmentGate)) return aligned ? LevelOut : X > 111f ? RetrySlope : Slope;
        if (X < 120f) return default;
        if (X < 129f) return Slow;
        if (Closed(focusGate))
        {
            if (X >= 145f && OnLessonFloor(0f)) return RetryGap;
            if (X < 138f && OnLessonFloor(5f)) return Launch;
            return body.linearVelocity.y > 1f ? Apex : Duck;
        }
        if (Closed(secondFocusGate)) return X >= 192f && OnLessonFloor(0f) ? RetryGap : Steer;
        if (X < 205f) return default;
        if (Closed(crossingGate))
        {
            if (X >= 271f && Y < 3f && !crossedUp) return RetryCeiling;
            if (Down.y < 0.8f) return crossedUp && X >= 270f ? LandRidge : Invert;
            if (X < 252f) return ReverseJump;
            return X < 271f ? PrepareRidge : ReturnToRidge;
        }
        if (Closed(ridgeGate)) return alignedRidge ? LevelOut : X > 299f ? RetrySlope : Ridge;
        if (Closed(glideGate)) return X >= 331f && OnLessonFloor(0f) ? RetryGap : Glide;
        if (X < 377f)
        {
            if (Y > 6.8f || body.linearVelocity.y > 26f) return Bounce;
            return X > 368f ? RetryBounce : Mushroom;
        }
        return Finish;
    }

    private GUIStyle label;
    private string previous;
    private float changedAt;
    private readonly float[] widths = new float[3];

    private static bool Held(string key)
    {
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        var mouse = Mouse.current;
        if (key == "SOL TIK") return mouse != null && mouse.leftButton.isPressed;
        if (key == "SAĞ TIK") return mouse != null && mouse.rightButton.isPressed;
        if (kb == null) return false;
        switch (key)
        {
            case "A": return kb.aKey.isPressed || kb.leftArrowKey.isPressed;
            case "D": return kb.dKey.isPressed || kb.rightArrowKey.isPressed;
            case "SPACE": return kb.spaceKey.isPressed;
            case "SHIFT": return kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
            case "R": return kb.rKey.isPressed;
        }
#else
        if (key == "SOL TIK") return Input.GetMouseButton(0);
        if (key == "SAĞ TIK") return Input.GetMouseButton(1);
        if (key == "SHIFT") return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        return Input.GetKey(key.ToLowerInvariant());
#endif
        return false;
    }

    private void Caption(Rect area, string text, float size, Color colour)
    {
        label.fontSize = Mathf.RoundToInt(size);
        var content = new GUIContent(text);
        float measured = label.CalcSize(content).x;
        if (measured > area.width)
            label.fontSize = Mathf.Max(8, Mathf.FloorToInt(label.fontSize * area.width / measured));
        label.normal.textColor = ForestUi.Shadow;
        GUI.Label(new Rect(area.x, area.y + 2, area.width, area.height), content, label);
        label.normal.textColor = colour;
        GUI.Label(area, content, label);
    }

    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || !player.enabled || player.IsRespawning ||
            view == null || LevelFlowController.IsGameplayPaused) return;
        Tip tip = Hint();
        float time = LevelFlowController.GameplayUnscaledTime;
        if (tip.title != previous) { previous = tip.title; changedAt = time; }
        if (label == null) label = new GUIStyle(GUI.skin.label)
        {
            font = pixelFont != null ? pixelFont : GUI.skin.font,
            alignment = TextAnchor.MiddleCenter, padding = new RectOffset(),
            richText = false, wordWrap = false
        };
        float s = Mathf.Min(Screen.width / 570f, Mathf.Clamp(Screen.height / 800f, 0.75f, 2f));
        float mid = Screen.width * 0.5f;
        int depth = GUI.depth;
        Color tint = GUI.color;
        GUI.depth = 5;
        GUI.color = Color.white;
        if (tip.keys != null)
        {
            float enter = Mathf.SmoothStep(0, 1, (time - changedAt) / 0.18f);
            float y = Screen.height * (Down.y > 0.5f ? 0.58f : 0.245f) + (1 - enter) * 7 * s;
            float w = 540 * s;
            label.fontSize = Mathf.RoundToInt(21 * s);
            float titleHalf = label.CalcSize(new GUIContent(tip.title)).x * 0.5f;
            Caption(new Rect(mid - w/2, y, w, 28*s), tip.title, 21*s, ForestUi.Copper);
            if (leaves != null)
            {
                GUI.DrawTexture(new Rect(mid + titleHalf + 8*s, y + 3*s, 22*s, 22*s), leaves);
                GUI.DrawTextureWithTexCoords(new Rect(mid - titleHalf - 30*s, y + 3*s, 22*s, 22*s),
                    leaves, new Rect(1, 0, -1, 1));
            }
            float total = 0;
            label.fontSize = Mathf.RoundToInt(24*s);
            for (int i = 0; i < tip.keys.Length; i++)
            {
                widths[i] = Mathf.Max(44*s, label.CalcSize(new GUIContent(tip.keys[i])).x + 25*s);
                total += widths[i] + (i > 0 ? 10*s : 0);
            }
            float left = mid - total/2;
            for (int i = 0; i < tip.keys.Length; i++)
            {
                float width = widths[i];
                bool down = Held(tip.keys[i]);
                float top = y + (down ? 38 : 34)*s;
                Color edge = down ? ForestUi.Copper : ForestUi.Mist;
                ForestUi.Fill(new Rect(left, top + 3*s, width, 39*s), ForestUi.Shadow);
                ForestUi.Fill(new Rect(left + 3*s, top, width - 6*s, 40*s), edge);
                ForestUi.Fill(new Rect(left, top + 3*s, width, 34*s), edge);
                ForestUi.Fill(new Rect(left + 2*s, top + 3*s, width - 4*s, 33*s),
                    down ? new Color32(137, 66, 43, 255) : ForestUi.Ink);
                Caption(new Rect(left, top, width, 38*s), tip.keys[i], 24*s, ForestUi.Paper);
                left += width + 10*s;
            }
            Caption(new Rect(mid - w/2, y + 80*s, w, 34*s), tip.message, 23*s, ForestUi.Paper);
        }
        if (lastStone > 0)
        {
            bool saved = savedUntil > time;
            Caption(new Rect(8*s, Screen.height - 39*s, 210*s, 30*s),
                saved ? "İZ KAYDEDİLDİ" : "T   Son taşa dön", 17*s, saved ? ForestUi.Copper : ForestUi.SoftPaper);
        }
        GUI.depth = depth;
        GUI.color = tint;
    }
}
