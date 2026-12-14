using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>Controls the level intro, pause menu, finish trigger, and scene transitions.</summary>
[DefaultExecutionOrder(-50)]
[UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "", sourceAssembly: "Assembly-CSharp", sourceClassName: "LevelJamFlow")]
public class LevelFlowController : MonoBehaviour
{
    [Header("Victory Screen")]
    [Tooltip("İndirdiğin Pixelify Sans (.ttf) fontunu buraya sürükle (Boş bırakırsan Player üzerindeki HUD fontunu otomatik alır!).")]
    public Font customPixelFont;
    [SerializeField] private Sprite forestMotif;
    [SerializeField] private Texture2D woodlandButtons;
    [SerializeField] private Texture2D woodlandFrame;
    [SerializeField] private Texture2D woodlandPausePanel;

    [Tooltip("Bölüm bittiğinde ekranda yazacak ana tebrik başlığı.")]
    public string victoryTitle = "BÖLÜM TAMAMLANDI!";

    [Tooltip("Ana başlığın hemen altındaki alt başlık.")]
    public string victorySubtitle = "Harika Düşüştü Baba!";

    [Tooltip("The scene to load when the player returns to the main menu.")]
    public string mainMenuSceneName = "MainMenu";

    [Tooltip("Eğer 2. bir bölüm sahnen varsa ve doğrudan oraya geçsin istersen adını buraya yazabilirsin.")]
    public string optionalNextLevelSceneName = "";

    [Header("Finish Trigger")]
    [Tooltip("Bitiş objesinin hitbox'ı görselin yüzde kaçını kaplasın? (0.75 = Oyuncu objenin tam içine değdiğinde tetiklenir).")]
    [Range(0.2f, 1.2f)]
    public float finishHitboxTightness = 0.75f;

    [Header("Level Intro")]
    [Tooltip("Sadece bölüm sonu ekranı istiyorsan bunu KAPALI (False) bırak. Açarsan bölüm başında da başlangıç ekranı çıkar.")]
    public bool showStartScreenOnLoad = false;
    public string levelTitle = "BÖLÜM 1";
    public string levelSubtitle = "Yerçekimini Değiştir • Düşerek İlerle";

    private enum StageState
    {
        WaitingForStartInteraction,
        Playing,
        Paused,
        Resuming,
        Completed
    }

    private const float ResumeCountdownSeconds = 3f;
    private static LevelFlowController pauseOwner;
    private static float totalPausedTime;

    public static bool IsGameplayPaused => pauseOwner != null;
    public static float GameplayUnscaledTime =>
        (IsGameplayPaused ? pauseOwner.pauseStartedAt : Time.unscaledTime) - totalPausedTime;
    public static float GameplayUnscaledDeltaTime => IsGameplayPaused ? 0f : Time.unscaledDeltaTime;

    private StageState currentState = StageState.Playing;
    private float pauseStartedAt;
    private float resumeAt;
    private float timeScaleBeforePause;
    private bool audioPausedBeforePause;
    private float introFadeAlpha = 0f;
    private float outroFadeAlpha = 0f;
    private float playTimer = 0f;
    private float finalCompletionTime = 0f;
    private int finalDeathCount = 0;
    private float stateTimer = 0f;
    private bool sceneLoadRequested;

    private readonly float[] buttonHoverProgress = new float[2];
    private readonly FloatingButtonLabel resumeLabel = new FloatingButtonLabel(new Rect(91f, 148f, 178f, 48f));
    private readonly FloatingButtonLabel mainMenuLabel = new FloatingButtonLabel(new Rect(91f, 219f, 178f, 48f));
    private GUIStyle pauseLabelStyle;
    private int lastPauseLabelFrame = -1;
    private GravityPlayerController cachedPlayer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetPauseState()
    {
        pauseOwner = null;
        totalPausedTime = 0f;
    }

    private void OnDisable()
    {
        RestoreGameplayAfterPause();
    }

    private void Awake()
    {
        SetupFinishTriggerCollider();
    }

    private void Start()
    {
        cachedPlayer = FindFirstObjectByType<GravityPlayerController>();

        // Eğer Inspector'dan font atanmadıysa Player üzerindeki HUD fontunu otomatik çek
        if (customPixelFont == null && cachedPlayer != null && cachedPlayer.hudPixelFont != null)
        {
            customPixelFont = cachedPlayer.hudPixelFont;
        }

        if (showStartScreenOnLoad)
        {
            EnterStartScreenState();
        }
        else
        {
            currentState = StageState.Playing;
            introFadeAlpha = 0f;
        }
    }

    /// <summary>Uses an authored finish area or fits a trigger to the legacy finish sprite.</summary>
    private void SetupFinishTriggerCollider()
    {
        CircleCollider2D oldCircle = GetComponent<CircleCollider2D>();
        if (oldCircle != null)
        {
            Destroy(oldCircle);
        }

        if (!TryGetComponent(out BoxCollider2D box))
        {
            box = gameObject.AddComponent<BoxCollider2D>();
            if (TryGetComponent(out SpriteRenderer renderer) && renderer.sprite != null)
                box.size = renderer.sprite.bounds.size * finishHitboxTightness;
        }
        box.isTrigger = true;
    }

    private void EnterStartScreenState()
    {
        currentState = StageState.WaitingForStartInteraction;
        introFadeAlpha = 1f;
        stateTimer = 0f;

        Time.timeScale = 0f;
        if (cachedPlayer != null)
        {
            cachedPlayer.enabled = false;
        }
    }

    private void StartPlayingLevel()
    {
        currentState = StageState.Playing;
        stateTimer = 0f;
        playTimer = 0f;

        Time.timeScale = 1f;
        if (cachedPlayer != null)
        {
            cachedPlayer.enabled = true;
        }
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        stateTimer += dt;

        if (currentState == StageState.WaitingForStartInteraction)
        {
            if (stateTimer > 0.15f && WasStartInteractionPressed())
            {
                StartPlayingLevel();
            }
        }
        else if (currentState == StageState.Playing)
        {
            if (WasPausePressed())
            {
                PauseGameplay();
                return;
            }

            playTimer += Time.deltaTime;

            if (introFadeAlpha > 0f)
            {
                introFadeAlpha = Mathf.MoveTowards(introFadeAlpha, 0f, dt * 3.5f);
            }
        }
        else if (currentState == StageState.Paused)
        {
            if (WasPausePressed() || WasResumePressed()) BeginResumeCountdown();
        }
        else if (currentState == StageState.Resuming)
        {
            if (WasPausePressed())
            {
                currentState = StageState.Paused;
            }
            else if (Time.unscaledTime >= resumeAt)
            {
                RestoreGameplayAfterPause();
            }
        }
        else if (currentState == StageState.Completed)
        {
            outroFadeAlpha = Mathf.MoveTowards(outroFadeAlpha, 1f, dt * 3.2f);

            if (string.IsNullOrEmpty(optionalNextLevelSceneName) && stateTimer > 0.4f && WasQuickRestartPressed())
                RestartOrLoadNextLevel();
        }
    }

    private void PauseGameplay()
    {
        if (currentState != StageState.Playing || IsGameplayPaused) return;

        timeScaleBeforePause = Time.timeScale;
        audioPausedBeforePause = AudioListener.pause;
        pauseStartedAt = Time.unscaledTime;
        pauseOwner = this;
        currentState = StageState.Paused;
        ResetPauseLabels();
        Time.timeScale = 0f;
        AudioListener.pause = true;
    }

    private void BeginResumeCountdown()
    {
        if (currentState != StageState.Paused) return;

        resumeAt = Time.unscaledTime + ResumeCountdownSeconds;
        currentState = StageState.Resuming;
        ResetPauseLabels();
    }

    internal static void ReleaseDeathHitStop()
    {
        // A pause owns the clock until its countdown finishes.
        if (IsGameplayPaused) pauseOwner.timeScaleBeforePause = 1f;
        else Time.timeScale = 1f;
    }

    private void RestoreGameplayAfterPause()
    {
        if (pauseOwner != this) return;

        totalPausedTime += Time.unscaledTime - pauseStartedAt;
        pauseOwner = null;
        currentState = StageState.Playing;
        Time.timeScale = timeScaleBeforePause;
        AudioListener.pause = audioPausedBeforePause;
    }

    private static bool WasPausePressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }

    private static bool WasResumePressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Return);
#endif
    }

    private bool WasStartInteractionPressed()
    {
#if ENABLE_INPUT_SYSTEM
        bool keyPressed = Keyboard.current != null && (
            Keyboard.current.spaceKey.wasPressedThisFrame ||
            Keyboard.current.enterKey.wasPressedThisFrame ||
            Keyboard.current.wKey.wasPressedThisFrame ||
            Keyboard.current.aKey.wasPressedThisFrame ||
            Keyboard.current.dKey.wasPressedThisFrame);

        bool mousePressed = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        return keyPressed || mousePressed;
#else
        return Input.GetKeyDown(KeyCode.Space) ||
               Input.GetKeyDown(KeyCode.Return) ||
               Input.GetMouseButtonDown(0);
#endif
    }

    private bool WasQuickRestartPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null &&
               (Keyboard.current.rKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame);
#else
        return Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return);
#endif
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (currentState != StageState.Playing) return;

        if (other.TryGetComponent<GravityPlayerController>(out GravityPlayerController player))
        {
            TriggerLevelComplete(player);
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (currentState != StageState.Playing) return;

        if (collision.gameObject.TryGetComponent<GravityPlayerController>(out GravityPlayerController player))
        {
            TriggerLevelComplete(player);
        }
    }

    /// <summary>
    /// Oyuncu bitiş objesine değdiği an çağrılır, süreyi dondurur ve Zafer Ekranını açar!
    /// </summary>
    public void TriggerLevelComplete(GravityPlayerController player)
    {
        if (currentState != StageState.Playing || (player != null && player.IsRespawning)) return;

        currentState = StageState.Completed;
        stateTimer = 0f;
        outroFadeAlpha = 0f;
        finalCompletionTime = playTimer;

        if (player != null)
        {
            finalDeathCount = player.DeathCount;
            if (customPixelFont == null && player.hudPixelFont != null)
            {
                customPixelFont = player.hudPixelFont;
            }

            player.SetFocusAbilityState(false);
            player.showFocusBarUI = false; // Bitiş ekranında üstteki HUD kalabalık yapmasın

            if (player.TryGetComponent<Rigidbody2D>(out Rigidbody2D rb))
            {
                rb.linearVelocity = Vector2.zero;
                rb.simulated = false;
            }
            player.enabled = false;
        }

        if (CameraFollow2D.Instance != null)
        {
            CameraFollow2D.Instance.TriggerScreenShake(0.18f, 0.35f);
        }
    }

    public void RestartOrLoadNextLevel()
    {
        if (sceneLoadRequested) return;
        sceneLoadRequested = true;

        RestoreGameplayAfterPause();
        Time.timeScale = 1f;

        if (!string.IsNullOrEmpty(optionalNextLevelSceneName))
        {
            SceneManager.LoadScene(optionalNextLevelSceneName);
        }
        else
        {
            Scene current = SceneManager.GetActiveScene();
            SceneManager.LoadScene(current.buildIndex);
        }
    }

    public void LoadMainMenu()
    {
        if (sceneLoadRequested) return;
        sceneLoadRequested = true;

        RestoreGameplayAfterPause();
        Time.timeScale = 1f;
        if (!string.IsNullOrEmpty(mainMenuSceneName))
        {
            SceneManager.LoadScene(mainMenuSceneName);
        }
        else
        {
            SceneManager.LoadScene(0);
        }
    }

    private void OnGUI()
    {
        bool showingIntro = currentState == StageState.WaitingForStartInteraction || introFadeAlpha > 0.01f;
        if (currentState == StageState.Playing && !showingIntro) return;

        int previousDepth = GUI.depth;
        Color previousColor = GUI.color;
        Matrix4x4 previousMatrix = GUI.matrix;
        Font previousFont = GUI.skin.font;
        GUI.depth = -100;
        GUI.color = Color.white;
        if (customPixelFont != null) GUI.skin.font = customPixelFont;

        if (currentState == StageState.Paused) DrawPauseMenu();
        else if (currentState == StageState.Resuming) DrawResumeCountdown();
        else if (currentState == StageState.Completed) DrawVictoryScreen(outroFadeAlpha);
        else DrawStartScreenOverlay(introFadeAlpha);

        GUI.matrix = previousMatrix;
        GUI.color = previousColor;
        GUI.skin.font = previousFont;
        GUI.depth = previousDepth;
    }

    private void DrawPauseMenu()
    {
        ForestUi.Fill(new Rect(0f, 0f, Screen.width, Screen.height), ForestUi.Fade(ForestUi.Shadow, 0.13f));
        PlaceSheet(360f, 360f, 1f, isPauseMenu: true);
        DrawText(new Rect(90f, 93f, 180f, 40f), "OYUN DURAKLATILDI", 17, ForestUi.Paper, TextAnchor.MiddleCenter);

        if (pauseLabelStyle == null || pauseLabelStyle.font != GUI.skin.font)
        {
            pauseLabelStyle = new GUIStyle(GUI.skin.label)
            {
                font = GUI.skin.font,
                alignment = TextAnchor.MiddleCenter,
                fontSize = 18,
                fontStyle = FontStyle.Bold,
                padding = new RectOffset(),
                margin = new RectOffset(),
                richText = false
            };
        }

        resumeLabel.SetText("DEVAM ET", pauseLabelStyle, true);
        mainMenuLabel.SetText("ANA MENÜ", pauseLabelStyle, true);
        if (Event.current.type == EventType.Repaint && lastPauseLabelFrame != Time.frameCount)
        {
            lastPauseLabelFrame = Time.frameCount;
            Vector2 pointer = Event.current.mousePosition;
            resumeLabel.Step(resumeLabel.Bounds.Contains(pointer), Time.unscaledDeltaTime);
            mainMenuLabel.Step(mainMenuLabel.Bounds.Contains(pointer), Time.unscaledDeltaTime);
        }

        if (DrawPauseButton(resumeLabel, true))
        {
            BeginResumeCountdown();
            return;
        }
        if (DrawPauseButton(mainMenuLabel, false)) LoadMainMenu();
    }

    private bool DrawPauseButton(FloatingButtonLabel label, bool primary)
    {
        Rect rect = label.Bounds;
        float hover = Mathf.SmoothStep(0f, 1f, label.Hover);
        bool pressed = rect.Contains(Event.current.mousePosition) && GUIUtility.hotControl != 0;
        ForestUi.DrawWoodlandButton(woodlandButtons, rect, hover, 1f, pressed, primary);
        label.Draw(rect.center, pauseLabelStyle, Color.Lerp(ForestUi.Paper, ForestUi.Copper, hover * 0.45f));
        return GUI.Button(rect, GUIContent.none, GUIStyle.none);
    }

    private void ResetPauseLabels()
    {
        resumeLabel.Reset();
        mainMenuLabel.Reset();
        lastPauseLabelFrame = -1;
    }

    private void DrawResumeCountdown()
    {
        if (Event.current.type != EventType.Repaint) return;

        int seconds = Mathf.Clamp(Mathf.CeilToInt(resumeAt - Time.unscaledTime), 1, (int)ResumeCountdownSeconds);
        int numberSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.067f), 32, 64);
        int labelSize = Mathf.Clamp(Mathf.RoundToInt(numberSize * 0.40f), 13, 23);
        float numberHeight = numberSize + 8f;
        float labelHeight = labelSize + 8f;
        const float gap = 4f;
        float top = (Screen.height - numberHeight - labelHeight - gap) * 0.5f;
        DrawText(new Rect(0f, top, Screen.width, numberHeight), seconds.ToString(),
            numberSize, ForestUi.Copper, TextAnchor.MiddleCenter);
        DrawText(new Rect(0f, top + numberHeight + gap, Screen.width, labelHeight),
            "DEVAM EDİYOR", labelSize, ForestUi.Paper, TextAnchor.MiddleCenter);
    }

    private void DrawVictoryScreen(float alpha)
    {
        ForestUi.Fill(new Rect(0f, 0f, Screen.width, Screen.height), ForestUi.Fade(ForestUi.Shadow, alpha * 0.29f));
        PlaceSheet(462f, 316f, alpha);
        ForestUi.DrawSprite(forestMotif, new Rect(24f, 25f, 30f, 30f), alpha);
        DrawText(new Rect(65f, 19f, 372f, 43f), victoryTitle, 25, ForestUi.Fade(ForestUi.Paper, alpha));
        DrawText(new Rect(25f, 66f, 407f, 28f), victorySubtitle, 16, ForestUi.Fade(ForestUi.SoftPaper, alpha));
        ForestUi.Fill(new Rect(25f, 107f, 412f, 1f), ForestUi.Fade(ForestUi.Rule, alpha * 0.6f));

        int minutes = Mathf.FloorToInt(finalCompletionTime / 60f);
        float seconds = finalCompletionTime % 60f;
        string elapsed = minutes > 0 ? $"{minutes:00}:{seconds:00.00}" : $"{seconds:F2} sn";
        DrawText(new Rect(25f, 122f, 198f, 22f), "SÜRE", 13, ForestUi.Fade(ForestUi.Mist, alpha));
        DrawText(new Rect(242f, 122f, 195f, 22f), "ÖLÜM", 13, ForestUi.Fade(ForestUi.Mist, alpha));
        DrawText(new Rect(25f, 145f, 198f, 32f), elapsed, 25, ForestUi.Fade(ForestUi.Paper, alpha));
        DrawText(new Rect(242f, 145f, 195f, 32f), finalDeathCount.ToString(), 25, ForestUi.Fade(ForestUi.Paper, alpha));

        string next = string.IsNullOrEmpty(optionalNextLevelSceneName)
            ? "TEKRAR OYNA [R]"
            : "SONRAKİ BÖLÜM";
        if (DrawMenuButton(0, new Rect(71f, 202f, 320f, 41f), next, true, alpha))
        {
            RestartOrLoadNextLevel();
            return;
        }
        if (DrawMenuButton(1, new Rect(71f, 253f, 320f, 41f), "ANA MENÜ", false, alpha))
            LoadMainMenu();
    }

    private void DrawStartScreenOverlay(float alpha)
    {
        PlaceSheet(438f, 179f, alpha);
        DrawText(new Rect(24f, 19f, 388f, 48f), levelTitle, 32, ForestUi.Fade(ForestUi.Paper, alpha));
        DrawText(new Rect(24f, 73f, 388f, 31f), levelSubtitle, 17, ForestUi.Fade(ForestUi.SoftPaper, alpha));
        ForestUi.Fill(new Rect(24f, 118f, 390f, 1f), ForestUi.Fade(ForestUi.Rule, alpha * 0.6f));
        DrawText(new Rect(24f, 129f, 388f, 27f), "SPACE / SOL TIK  ·  BAŞLA", 14, ForestUi.Fade(ForestUi.Mist, alpha));
    }

    private void PlaceSheet(float width, float height, float alpha, bool isPauseMenu = false)
    {
        float scale = Mathf.Min(1f, Mathf.Min(Screen.width * 0.82f / width, Screen.height * 0.8f / height));
        float left = isPauseMenu ? (Screen.width - width * scale) * 0.5f : Screen.width * 0.075f;
        Vector3 offset = new Vector3(left, (Screen.height - height * scale) * 0.5f);
        GUI.matrix = GUI.matrix * Matrix4x4.TRS(offset, Quaternion.identity, new Vector3(scale, scale, 1f));
        var sheet = new Rect(0f, 0f, width, height);
        if (isPauseMenu && woodlandPausePanel != null)
            GUI.DrawTexture(sheet, woodlandPausePanel, ScaleMode.ScaleToFit, true);
        else
            ForestUi.DrawSheet(isPauseMenu ? null : woodlandFrame, sheet, alpha);
    }

    private bool DrawMenuButton(int index, Rect rect, string label, bool primary, float alpha)
    {
        bool hovered = rect.Contains(Event.current.mousePosition);
        if (Event.current.type == EventType.Repaint)
        {
            float target = hovered ? 1f : 0f;
            buttonHoverProgress[index] = Mathf.MoveTowards(buttonHoverProgress[index], target, Time.unscaledDeltaTime * 12f);
        }

        float hover = buttonHoverProgress[index];
        ForestUi.DrawWoodlandButton(woodlandButtons, rect, hover, alpha, hovered && GUIUtility.hotControl != 0, primary);
        Color text = ForestUi.Fade(Color.Lerp(ForestUi.Paper, ForestUi.Copper, hover * 0.5f), alpha);
        DrawText(rect, label, 18, text, TextAnchor.MiddleCenter);
        return GUI.Button(rect, GUIContent.none, GUIStyle.none);
    }

    private static void DrawText(Rect rect, string text, int size, Color color, TextAnchor alignment = TextAnchor.MiddleLeft)
    {
        var style = new GUIStyle(GUI.skin.label)
        {
            alignment = alignment,
            fontSize = size,
            fontStyle = FontStyle.Bold,
            padding = new RectOffset(),
            richText = false
        };
        style.normal.textColor = ForestUi.Fade(ForestUi.Shadow, color.a);
        GUI.Label(new Rect(rect.x + 1f, rect.y + 1f, rect.width, rect.height), text, style);
        style.normal.textColor = color;
        GUI.Label(rect, text, style);
    }
}
