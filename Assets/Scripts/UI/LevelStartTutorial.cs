using UnityEngine;

/// <summary>Introduces one cave mechanic at a time and opens the matching practice gate.</summary>
[DisallowMultipleComponent]
public class LevelStartTutorial : MonoBehaviour
{
    public GravityPlayerController player;
    public Font pixelFont;
    [SerializeField] private GameObject gravityGate;
    [SerializeField] private GameObject alignmentGate;
    [SerializeField] private GameObject focusGate;
    [SerializeField] private GameObject secondFocusGate;

    private static readonly Vector2[] Waypoints =
    {
        new Vector2(5f, 12.5f), new Vector2(32f, 9f), new Vector2(73f, 14f),
        new Vector2(99f, 11f), new Vector2(112f, 12f),
        new Vector2(130f, 14f), new Vector2(155f, 9f),
        new Vector2(176f, 11f), new Vector2(198f, 8f)
    };

    private static readonly string[] Keys =
    {
        "A / D  ·  SPACE", "SOL TIK", "SOL TIK", "R / SAĞ TIK",
        "R / SAĞ TIK", "SPACE  ·  SHIFT + D", "SHIFT + D",
        "SPACE  ·  SHIFT + A / D", "SHIFT + D"
    };

    private static readonly string[] Prompts =
    {
        "Hareket et ve boşlukların üzerinden zıpla",
        "Tavana nişan al ve küreyi fırlat",
        "Sağda güvenli zemin görünce aşağı nişan al",
        "Rampaya dokun ve yerçekimini ona hizala",
        "Düzlüğe çıkınca yerçekimini yeniden hizala",
        "Turuncu işaretten düz zıpla. Düşerken Shift + D ile ilerle",
        "Geçidi açmak için çukuru havada Shift kullanarak geç",
        "Zıpla, havada Shift ile yönünü sağdaki geniş platforma düzelt",
        "Çukuru geçerken havada Shift ile sağa yön ver"
    };

    private Camera view;
    private Rigidbody2D body;
    private GUIStyle keyStyle;
    private GUIStyle promptStyle;
    private bool reachedGravityLesson;
    private bool reachedFocusLesson;
    private bool flewUp;
    private bool alignedOnRamp;
    private float airborneFocus;

    private float PlayerX => player.transform.position.x;
    public bool CanThrow => (reachedGravityLesson || PlayerX >= 29f) && PlayerX < 94f;
    public bool CanAlign => PlayerX >= 95f && PlayerX < 120f;
    // Unlock the input by lesson progress. Ground contact only affects the practice goal.
    public bool CanUseFocus => reachedFocusLesson || PlayerX >= 120f;
    public bool ShowFocusLesson => reachedFocusLesson || PlayerX >= 118f;

    private void Awake()
    {
        if (player == null) player = GetComponent<GravityPlayerController>();
        body = player.GetComponent<Rigidbody2D>();
        if (pixelFont == null) pixelFont = player.hudPixelFont;
        view = Camera.main;
    }

    private void Update()
    {
        if (LevelFlowController.IsGameplayPaused) return;
        reachedGravityLesson |= PlayerX >= 29f;
        reachedFocusLesson |= PlayerX >= 120f;
        if (player.IsRespawning)
        {
            airborneFocus = 0f;
            return;
        }

        Vector2 down = GravityManager.Instance != null ? GravityManager.Instance.CurrentGravityDirection : Vector2.down;
        if (gravityGate != null && gravityGate.activeSelf && CanThrow)
        {
            flewUp |= down.y > 0.8f;
            if (flewUp && PlayerX >= 82f && player.transform.position.y < 3f && player.IsGrounded && down.y < -0.9f)
                gravityGate.SetActive(false);
        }

        if (focusGate != null && focusGate.activeSelf)
            PracticeAirFocus(focusGate, 137f, 147f, 163f);
        else if (secondFocusGate != null && secondFocusGate.activeSelf)
            PracticeAirFocus(secondFocusGate, 181f, 192f, 204f);
    }

    private void PracticeAirFocus(GameObject gate, float gapStart, float landing, float gateX)
    {
        if (PlayerX < gapStart && player.IsGrounded) airborneFocus = 0f;
        if (PlayerX >= gapStart && PlayerX < landing && !player.IsGrounded && player.IsFocusActive && body.linearVelocity.x > 2f)
            airborneFocus += Time.unscaledDeltaTime;
        if (PlayerX >= landing && PlayerX < gateX && player.IsGrounded && airborneFocus >= 0.18f)
        {
            gate.SetActive(false);
            airborneFocus = 0f;
        }
    }

    public void RecordSurfaceAlignment(Vector2 direction)
    {
        if (alignmentGate == null || !alignmentGate.activeSelf) return;
        if (PlayerX >= 98f && PlayerX <= 110.3f && Mathf.Abs(direction.x) > 0.25f && direction.y < -0.65f)
            alignedOnRamp = true;
        if (alignedOnRamp && PlayerX > 110.3f && direction.y < -0.97f)
            alignmentGate.SetActive(false);
    }

    private int CurrentHint()
    {
        float x = PlayerX;
        if (x < 25f) return 0;
        if (x < 61f) return 1;
        if (x < 92f) return 2;
        if (x < 118f && alignmentGate != null && alignmentGate.activeSelf)
            return alignedOnRamp ? 4 : 3;
        if (x < 118f) return -1;
        if (x < 149f) return 5;
        if (focusGate != null && focusGate.activeSelf) return 6;
        if (x < 165f) return -1;
        if (x < 191f) return 7;
        return secondFocusGate != null && secondFocusGate.activeSelf ? 8 : -1;
    }

    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || view == null || LevelFlowController.IsGameplayPaused) return;
        int hint = CurrentHint();
        if (hint < 0) return;
        if (keyStyle == null)
        {
            keyStyle = new GUIStyle(GUI.skin.label)
            {
                font = pixelFont != null ? pixelFont : GUI.skin.font,
                alignment = TextAnchor.MiddleCenter, padding = new RectOffset(), richText = false
            };
            promptStyle = new GUIStyle(keyStyle);
        }

        Vector3 position = view.WorldToScreenPoint(Waypoints[hint]);
        if (position.z <= 0f) return;
        float size = Mathf.Clamp(Screen.height / (view.orthographicSize * 2f) * 1.52f, 16f, 50f);
        keyStyle.fontSize = Mathf.RoundToInt(size);
        promptStyle.fontSize = Mathf.RoundToInt(size * 0.65f);
        float width = Mathf.Min(Screen.width - 12f, size * 22f);
        float x = Mathf.Clamp(position.x - width * 0.5f, 6f, Screen.width - width - 6f);
        float y = Screen.height - position.y;
        int depth = GUI.depth;
        Color color = GUI.color;
        GUI.depth = 5;
        GUI.color = Color.white;
        DrawLabel(new Rect(x, y - size, width, size * 1.15f), Keys[hint], keyStyle, ForestUi.Copper);
        DrawLabel(new Rect(x, y + size * 0.18f, width, size), Prompts[hint], promptStyle, ForestUi.Paper);
        GUI.depth = depth;
        GUI.color = color;
    }

    private static void DrawLabel(Rect area, string text, GUIStyle style, Color color)
    {
        style.normal.textColor = ForestUi.Shadow;
        GUI.Label(new Rect(area.x + 1f, area.y + 2f, area.width, area.height), text, style);
        style.normal.textColor = color;
        GUI.Label(area, text, style);
    }
}
