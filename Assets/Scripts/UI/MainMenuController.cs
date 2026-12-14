using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>A subdued forest menu with interactive, colliding letter particles.</summary>
public class MainMenuController : MonoBehaviour
{
    [Header("Scene Navigation")]
    public string firstLevelSceneName = "Level01";
    public bool loadByBuildIndex = false;
    public int firstLevelBuildIndex = 1;

    [Header("Menu Appearance and Font")]
    public bool showBuiltInPixelMenu = true;
    public Font customPixelFont;
    public string gameTitle = "Bok Böceğinin Boku";
    public string gameSubtitle = "Düşmeye Devam Baba";

    [Header("Background Camera Motion")]
    public bool animateCameraGently = true;
    public float cameraSwayAmount = 1.2f;
    public float cameraSwaySpeed = 0.6f;

    [Header("Button Appearance")]
    public float buttonHoverSmoothSpeed = 12f;
    [SerializeField] private Sprite forestMotif;
    [SerializeField] private Texture2D woodlandButtons;
    [SerializeField] private Texture2D woodlandFrame;

    [Header("Letter Physics")]
    [Tooltip("Harflerin yukarı doğru ivmesi (menü pikseli / saniye kare).")]
    [Min(0f)] public float letterUpwardGravity = 160f;
    [Tooltip("Harflerin yuvalarına dönüşteki yay kuvveti.")]
    [Min(1f)] public float letterReturnSpring = 115f;
    [Tooltip("Düşük değer daha çok sekme, yüksek değer daha sakin dönüş sağlar.")]
    [Min(1f)] public float letterReturnDamping = 15f;

    private const float ReferenceWidth = 1280f;
    private const float ReferenceHeight = 720f;
    private enum MenuPage { Home, Help, Levels }

    private static readonly string[] ButtonLabels =
    {
        "OYUNA BAŞLA", "BÖLÜMLER", "NASIL OYNANIR", "OYUNDAN ÇIK",
        "GERİ DÖN", "01  KÖK MAĞARASI", "02  ORMAN GEÇİDİ", "GERİ DÖN"
    };

    private readonly FloatingButtonLabel[] buttons =
    {
        new FloatingButtonLabel(new Rect(92f, 330f, 258f, 50f)),
        new FloatingButtonLabel(new Rect(92f, 392f, 258f, 50f)),
        new FloatingButtonLabel(new Rect(92f, 454f, 258f, 50f)),
        new FloatingButtonLabel(new Rect(92f, 516f, 258f, 50f)),
        new FloatingButtonLabel(new Rect(112f, 567f, 208f, 44f)),
        new FloatingButtonLabel(new Rect(115f, 369f, 326f, 50f)),
        new FloatingButtonLabel(new Rect(115f, 432f, 326f, 50f)),
        new FloatingButtonLabel(new Rect(115f, 495f, 208f, 44f))
    };
    private Vector3 initialCamPos;
    private Camera mainCam;
    private MenuPage page;
    private bool hasFocus = true;
    private int pressedButton = -1;
    private int capturedControl;
    private Texture2D menuShade;
    private GUIStyle letterStyle;
    private GUIStyle titleStyle;
    private GUIStyle subtitleStyle;
    private GUIStyle controlsStyle;
    private GUIStyle controlsKeyStyle;
    private Font styledFont;

    private float MenuScale => Mathf.Max(0.01f,
        Mathf.Min(Screen.width / ReferenceWidth, Screen.height / ReferenceHeight));
    private Vector2 MenuOffset => new Vector2(
        (Screen.width - ReferenceWidth * MenuScale) * 0.5f,
        (Screen.height - ReferenceHeight * MenuScale) * 0.5f);

    private void Awake()
    {
        Time.timeScale = 1f;
        mainCam = Camera.main;
        if (mainCam != null) initialCamPos = mainCam.transform.position;
        GenerateMenuShade();
    }

    private void GenerateMenuShade()
    {
        const int width = 128;
        menuShade = new Texture2D(width, 1, TextureFormat.RGBA32, false)
            { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        for (int x = 0; x < width; x++)
        {
            float amount = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.11f, 0.67f, x / (width - 1f)));
            menuShade.SetPixel(x, 0, ForestUi.Fade(ForestUi.Shadow, amount * 0.92f));
        }
        menuShade.Apply(false, true);
    }

    private void Update()
    {
        if (animateCameraGently && mainCam != null)
        {
            float x = Mathf.Sin(Time.unscaledTime * cameraSwaySpeed) * cameraSwayAmount;
            float y = Mathf.Cos(Time.unscaledTime * cameraSwaySpeed * 0.7f) * cameraSwayAmount * 0.4f;
            mainCam.transform.position = initialCamPos + new Vector3(x, y, 0f);
        }

        if (!showBuiltInPixelMenu) return;
        Vector2 pointer = (PointerPosition() - MenuOffset) / MenuScale;
        for (int i = 0; i < buttons.Length; i++)
        {
            FloatingButtonLabel button = buttons[i];
            bool visible = page == MenuPage.Home ? i < 4 : page == MenuPage.Help ? i == 4 : i >= 5;
            bool hovered = hasFocus && visible && button.Bounds.Contains(pointer);
            bool active = hovered || (hasFocus && visible && pressedButton == i && PointerHeld());
            button.Step(active, Time.unscaledDeltaTime, buttonHoverSmoothSpeed,
                letterUpwardGravity, letterReturnSpring, letterReturnDamping);
        }

        if (hasFocus && page == MenuPage.Home && pressedButton < 0 && WasQuickStartPressed())
            StartGameButton();
        if (hasFocus && page != MenuPage.Home && WasBackPressed()) SetPage(MenuPage.Home);
    }

    private static Vector2 PointerPosition()
    {
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current == null) return Vector2.one * -10000f;
        Vector2 point = Mouse.current.position.ReadValue();
#else
        Vector2 point = Input.mousePosition;
#endif
        return new Vector2(point.x, Screen.height - point.y);
    }

    private static bool PointerHeld()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null && Mouse.current.leftButton.isPressed;
#else
        return Input.GetMouseButton(0);
#endif
    }

    private static bool WasQuickStartPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null &&
            (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame);
#else
        return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space);
#endif
    }

    private static bool WasBackPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }

    public void StartGameButton()
    {
        Time.timeScale = 1f;
        if (loadByBuildIndex) SceneManager.LoadScene(firstLevelBuildIndex);
        else if (!string.IsNullOrEmpty(firstLevelSceneName)) SceneManager.LoadScene(firstLevelSceneName);
    }

    public void ToggleHowToPlayButton()
    {
        SetPage(page == MenuPage.Help ? MenuPage.Home : MenuPage.Help);
    }

    public void LoadSecondLevelButton()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("Level02");
    }

    private void SetPage(MenuPage destination)
    {
        page = destination;
        ReleaseCapture();
    }

    public void QuitGameButton()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    private void EnsureStyles()
    {
        if (letterStyle != null && styledFont == customPixelFont && buttons[0].IsInitialized) return;
        styledFont = customPixelFont;
        letterStyle = MakeStyle(23, TextAnchor.MiddleCenter, ForestUi.Paper);
        titleStyle = MakeStyle(68, TextAnchor.MiddleLeft, ForestUi.Paper);
        subtitleStyle = MakeStyle(22, TextAnchor.MiddleLeft, ForestUi.SoftPaper);
        controlsStyle = MakeStyle(16, TextAnchor.MiddleLeft, ForestUi.Paper);
        controlsKeyStyle = MakeStyle(15, TextAnchor.MiddleLeft, ForestUi.Mist);
        for (int i = 0; i < buttons.Length; i++) buttons[i].SetText(ButtonLabels[i], letterStyle, false);
    }

    private GUIStyle MakeStyle(int size, TextAnchor alignment, Color color)
    {
        var style = new GUIStyle(GUI.skin.label)
        {
            font = customPixelFont != null ? customPixelFont : GUI.skin.font,
            fontSize = size, fontStyle = FontStyle.Bold, alignment = alignment,
            padding = new RectOffset(), margin = new RectOffset(), richText = false
        };
        style.normal.textColor = color;
        return style;
    }

    private void OnGUI()
    {
        if (!showBuiltInPixelMenu) return;
        EnsureStyles();
        Matrix4x4 oldMatrix = GUI.matrix;
        Color oldColor = GUI.color;
        GUI.color = Color.white;
        if (menuShade != null) GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), menuShade, ScaleMode.StretchToFill, true);
        Vector2 offset = MenuOffset;
        GUI.matrix = oldMatrix * Matrix4x4.TRS(new Vector3(offset.x, offset.y, 0f), Quaternion.identity,
            new Vector3(MenuScale, MenuScale, 1f));

        DrawHeader();
        if (page == MenuPage.Help) DrawHowToPlayWindow();
        else if (page == MenuPage.Levels) DrawLevelSelect();
        else
        {
            if (DrawForestButton(0, true)) StartGameButton();
            if (DrawForestButton(1)) SetPage(MenuPage.Levels);
            if (DrawForestButton(2)) ToggleHowToPlayButton();
            if (DrawForestButton(3)) QuitGameButton();
        }

        GUI.matrix = oldMatrix;
        GUI.color = oldColor;
    }

    private void DrawHeader()
    {
        ForestUi.DrawSprite(forestMotif, new Rect(91f, 113f, 40f, 40f), 1f);
        DrawText(new Rect(88f, 163f, 510f, 91f), gameTitle, titleStyle);
        DrawText(new Rect(93f, 251f, 420f, 30f), gameSubtitle, subtitleStyle);
        ForestUi.Fill(new Rect(93f, 307f, 76f, 1f), ForestUi.Fade(ForestUi.Rule, 0.75f));
    }

    private bool DrawForestButton(int index, bool primary = false)
    {
        FloatingButtonLabel button = buttons[index];
        // Hit areas stay fixed even when the face lifts and letters leave their slots.
        int control = GUIUtility.GetControlID(0x47524156 + index, FocusType.Passive, button.Bounds);
        Event current = Event.current;
        bool clicked = false;
        switch (current.GetTypeForControl(control))
        {
            case EventType.MouseDown:
                if (current.button == 0 && button.Bounds.Contains(current.mousePosition) && GUIUtility.hotControl == 0)
                {
                    GUIUtility.hotControl = control;
                    capturedControl = control;
                    pressedButton = index;
                    current.Use();
                }
                break;
            case EventType.MouseUp:
                if (current.button == 0 && GUIUtility.hotControl == control)
                {
                    clicked = button.Bounds.Contains(current.mousePosition);
                    ReleaseCapture();
                    current.Use();
                }
                break;
            case EventType.Ignore:
                if (GUIUtility.hotControl == control) ReleaseCapture();
                break;
        }

        float hover = Mathf.SmoothStep(0f, 1f, button.Hover);
        Rect face = button.Bounds;
        if (pressedButton == index) face.y += 1f;
        ForestUi.DrawWoodlandButton(woodlandButtons, face, hover, 1f, pressedButton == index, primary);
        button.Draw(face.center, letterStyle, Color.Lerp(ForestUi.Paper, ForestUi.Copper, hover * 0.45f));
        return clicked;
    }

    private void DrawHowToPlayWindow()
    {
        Rect sheet = new Rect(92f, 302f, 570f, 328f);
        ForestUi.DrawSheet(woodlandFrame, sheet, 1f);
        DrawText(new Rect(112f, 316f, 490f, 33f), "NASIL OYNANIR", subtitleStyle);

        DrawControl(354f, "SOL TIK", "Yerçekimi küresi fırlat");
        DrawControl(395f, "W A S D", "Yürü ve havada yön ver");
        DrawControl(436f, "SPACE", "Yerçekiminin tersine zıpla");
        DrawControl(477f, "R / SAĞ TIK", "Yerçekimini yüzeye hizala");
        DrawControl(518f, "SHIFT", "Odak barıyla zamanı yavaşlat");
        if (DrawForestButton(4)) ToggleHowToPlayButton();
    }

    private void DrawLevelSelect()
    {
        ForestUi.DrawSheet(woodlandFrame, new Rect(92f, 302f, 570f, 256f), 1f);
        DrawText(new Rect(115f, 317f, 460f, 36f), "BÖLÜMLER", subtitleStyle);
        if (DrawForestButton(5, true)) StartGameButton();
        if (DrawForestButton(6)) LoadSecondLevelButton();
        if (DrawForestButton(7)) SetPage(MenuPage.Home);
    }

    private void DrawControl(float y, string key, string action)
    {
        DrawText(new Rect(113f, y, 134f, 30f), key, controlsKeyStyle);
        DrawText(new Rect(265f, y, 365f, 30f), action, controlsStyle);
        ForestUi.Fill(new Rect(113f, y + 29f, 422f, 1f), ForestUi.Fade(ForestUi.Rule, 0.3f));
    }

    private static void DrawText(Rect rect, string text, GUIStyle style)
    {
        Color color = style.normal.textColor;
        style.normal.textColor = new Color(0.005f, 0.015f, 0.02f, 0.8f);
        GUI.Label(new Rect(rect.x + 1f, rect.y + 2f, rect.width, rect.height), text, style);
        style.normal.textColor = color;
        GUI.Label(rect, text, style);
    }

    private void ReleaseCapture()
    {
        if (capturedControl != 0 && GUIUtility.hotControl == capturedControl) GUIUtility.hotControl = 0;
        capturedControl = 0;
        pressedButton = -1;
    }

    private void OnApplicationFocus(bool focused)
    {
        hasFocus = focused;
        if (!focused) ReleaseCapture();
    }

    private void OnDisable()
    {
        ReleaseCapture();
        foreach (FloatingButtonLabel button in buttons) button.Reset();
    }

    private void OnDestroy()
    {
        if (menuShade != null) Destroy(menuShade);
    }
}
