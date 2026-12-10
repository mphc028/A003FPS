using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// In-game HUD for a co-op survival shooter, built entirely from code (no prefabs, sprites or fonts required):
///   bottom-left   player health (+ temporary health) and teammates
///   bottom-right  weapon, ammo, magazine bar and inventory slots (primary / secondary / grenades)
///   center        dynamic crosshair, reload ring, hit markers, damage direction indicators, low-ammo prompt
///   top-center    objective and announcements      top-right  kill feed
///   bottom-center interaction prompt                full screen damage / low health / death effects
///
/// If the scene has a PlayerController but no GameHUD, one is created automatically when the game starts.
/// Add it yourself (Tools > FPS > Add HUD To Scene) to customise the theme, sounds and objective.
///
/// From code:
///   GameHUD.SetObjective("Reach the safe room");
///   GameHUD.Announce("HORDE INCOMING!", 3f, urgent: true);
///   GameHUD.PushFeed("Louis", "Pills", "Zoey");
/// </summary>
[DefaultExecutionOrder(500)] // after weapons/player so the HUD shows this frame's values
[DisallowMultipleComponent]
public class GameHUD : MonoBehaviour
{
    public static GameHUD Instance { get; private set; }
    /// <summary>Set to false (e.g. in a main menu bootstrap) to stop the HUD being created automatically.</summary>
    public static bool AutoCreate = true;

    [Header("Player")]
    [Tooltip("Found automatically if empty.")]
    [SerializeField] private PlayerController player;
    [Tooltip("Name shown for the local player (kill feed / status). A TeamMember on the player overrides it.")]
    [SerializeField] private string playerName = "You";
    [Tooltip("Adds a PlayerHealth to the player if it has none, so health is shown and damage is received.")]
    [SerializeField] private bool addPlayerHealthIfMissing = true;

    [Header("Look")]
    [SerializeField] private HUDTheme theme = new HUDTheme();
    [SerializeField] private Vector2 referenceResolution = new Vector2(1920f, 1080f);
    [Tooltip("Edge margin in reference pixels.")]
    [SerializeField] private Vector2 margin = new Vector2(48f, 40f);
    [SerializeField] private int sortingOrder = 100;

    [Header("Elements")]
    [SerializeField] private bool showCrosshair = true;
    [SerializeField] private bool showHitMarkers = true;
    [SerializeField] private bool showDamageIndicators = true;
    [SerializeField] private bool showKillFeed = true;
    [SerializeField] private bool showTeammates = true;
    [SerializeField] private bool hideCrosshairWhenAiming = true;

    [Header("Objective")]
    [SerializeField] private string startingObjective = "Reach the safe room";

    [Header("Sounds (optional)")]
    [SerializeField] private AudioClip hitMarkerSound;
    [SerializeField] private AudioClip killConfirmSound;
    [SerializeField] private AudioClip damageTakenSound;
    [Tooltip("Loops while health is critical.")]
    [SerializeField] private AudioClip lowHealthHeartbeat;
    [SerializeField] private AudioClip announcementSound;
    [SerializeField] private AudioClip deathSound;
    [SerializeField, Range(0f, 1f)] private float hudVolume = 0.8f;

    // ---- Runtime references for widgets ----
    public HUDTheme Theme => theme;
    public PlayerController Player => player;
    public WeaponManager Weapons { get; private set; }
    public PlayerHealth Health { get; private set; }
    public PlayerInteractor Interactor { get; private set; }
    public GameInputs Inputs { get; private set; }
    public Camera ViewCamera => player != null ? player.PlayerCam : Camera.main;
    public RectTransform Root { get; private set; }
    public Vector2 Margin => margin;
    public bool HideCrosshairWhenAiming => hideCrosshairWhenAiming;
    public string LocalPlayerName
    {
        get
        {
            TeamMember member = player != null ? player.GetComponentInParent<TeamMember>() : null;
            return member != null ? member.DisplayName : playerName;
        }
    }

    public AudioClip HitMarkerSound => hitMarkerSound;
    public AudioClip KillConfirmSound => killConfirmSound;
    public AudioClip DamageTakenSound => damageTakenSound;
    public AudioClip LowHealthHeartbeat => lowHealthHeartbeat;
    public AudioClip DeathSound => deathSound;

    private HUDObjective objective;
    private HUDKillFeed killFeed;
    private AudioSource audioSource;
    private AudioSource loopSource;
    private bool built;

    // ------------------------------------------------------------------ Static API

    public static void SetObjective(string text) { if (Instance != null && Instance.objective != null) Instance.objective.SetObjective(text); }

    public static void Announce(string text, float duration = 3f, bool urgent = false)
    {
        if (Instance == null || Instance.objective == null) return;
        Instance.objective.Announce(text, duration, urgent);
        Instance.PlayOneShot(Instance.announcementSound);
    }

    /// <summary>Adds a line to the kill feed: "left [middle] right".</summary>
    public static void PushFeed(string left, string middle, string right, Color? leftColor = null, Color? rightColor = null)
    {
        if (Instance == null || Instance.killFeed == null) return;
        Instance.killFeed.Push(left, middle, right, leftColor ?? Instance.theme.ally, rightColor ?? Instance.theme.enemy, false);
    }

    // ------------------------------------------------------------------ Bootstrap

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        CreateIfNeeded();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => CreateIfNeeded();

    private static void CreateIfNeeded()
    {
        if (!AutoCreate || Instance != null) return;
        if (FindAnyObjectByType<GameHUD>(FindObjectsInactive.Include) != null) return;
        if (FindAnyObjectByType<PlayerController>() == null) return;
        new GameObject("HUD (auto)").AddComponent<GameHUD>();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
        AutoCreate = true;
    }

    // ------------------------------------------------------------------ Unity

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Start()
    {
        if (player == null) player = PlayerController.Instance != null ? PlayerController.Instance : FindAnyObjectByType<PlayerController>();
        if (player == null)
        {
            Debug.LogWarning("[HUD] No PlayerController found; the HUD is disabled.", this);
            enabled = false;
            return;
        }

        Weapons = player.GetComponent<WeaponManager>();
        Interactor = player.GetComponent<PlayerInteractor>();
        Inputs = player.GetComponent<GameInputs>();
        Health = player.GetComponent<PlayerHealth>();
        if (Health == null && addPlayerHealthIfMissing)
        {
            Health = player.gameObject.AddComponent<PlayerHealth>();
            Debug.Log("[HUD] Added a PlayerHealth to the player (add it in the editor to tune it: Tools > FPS > Setup Player).", player);
        }

        Build();
    }

    private void Update()
    {
        if (!built) return;
        UpdateHeartbeat();
    }

    // ------------------------------------------------------------------ Build

    private void Build()
    {
        gameObject.layer = 5; // UI
        if (!TryGetComponent(out Canvas canvas)) canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;
        canvas.pixelPerfect = false;

        if (!TryGetComponent(out CanvasScaler scaler)) scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = referenceResolution;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        Root = HUDFactory.Stretch("Root", transform);

        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;
        loopSource = gameObject.AddComponent<AudioSource>();
        loopSource.playOnAwake = false;
        loopSource.loop = true;
        loopSource.spatialBlend = 0f;

        // Order = draw order (later on top).
        Add<HUDScreenEffects>("ScreenEffects");
        if (showDamageIndicators) Add<HUDDamageIndicators>("DamageIndicators");
        if (showCrosshair) Add<HUDCrosshair>("Crosshair");
        if (showHitMarkers) Add<HUDHitMarker>("HitMarker");
        Add<HUDHealthPanel>("Health").ShowTeammates = showTeammates;
        Add<HUDWeaponPanel>("Weapon");
        Add<HUDInteractionPrompt>("Interaction");
        objective = Add<HUDObjective>("Objective");
        if (showKillFeed) killFeed = Add<HUDKillFeed>("KillFeed");

        built = true;
        if (!string.IsNullOrEmpty(startingObjective)) objective.SetObjective(startingObjective);
    }

    private T Add<T>(string name) where T : HUDWidget
    {
        RectTransform rt = HUDFactory.Stretch(name, Root);
        T widget = rt.gameObject.AddComponent<T>();
        widget.Initialize(this, rt);
        return widget;
    }

    // ------------------------------------------------------------------ Audio

    public void PlayOneShot(AudioClip clip, float volume = 1f)
    {
        if (clip != null && audioSource != null) audioSource.PlayOneShot(clip, volume * hudVolume);
    }

    private void UpdateHeartbeat()
    {
        if (loopSource == null) return;
        bool critical = Health != null && !Health.IsDead && Health.Total < theme.midThreshold;
        if (critical && lowHealthHeartbeat != null)
        {
            if (!loopSource.isPlaying || loopSource.clip != lowHealthHeartbeat)
            {
                loopSource.clip = lowHealthHeartbeat;
                loopSource.volume = hudVolume;
                loopSource.Play();
            }
        }
        else if (loopSource.isPlaying)
        {
            loopSource.Stop();
        }
    }

    // ------------------------------------------------------------------ Helpers for widgets

    /// <summary>Short display string for the key bound to an action, e.g. "E" or "R".</summary>
    public static string KeyLabel(InputAction action, string fallback)
    {
        if (action == null) return fallback;
        string label = action.GetBindingDisplayString(InputBinding.DisplayStringOptions.DontIncludeInteractions);
        if (string.IsNullOrEmpty(label)) return fallback;
        int separator = label.IndexOf(" | ", System.StringComparison.Ordinal); // keyboard first, skip gamepad
        if (separator > 0) label = label.Substring(0, separator);
        return label.ToUpperInvariant();
    }

    // ------------------------------------------------------------------ Testing (right-click the component in Play mode)

    [ContextMenu("Test/Damage From Random Direction")]
    private void TestDamage()
    {
        if (Health == null || player == null) return;
        Vector3 from = player.transform.position + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * 5f;
        Health.TakeDamage(new DamageInfo
        {
            Amount = 15f,
            Type = DamageType.Other,
            Point = player.transform.position,
            Direction = (player.transform.position - from).normalized,
            SourceName = "Test"
        });
    }

    [ContextMenu("Test/Give Painkillers (+50 temp)")]
    private void TestPills() { if (Health != null) Health.AddTemporaryHealth(50f); }

    [ContextMenu("Test/Heal Fully")]
    private void TestHeal() { if (Health != null) { if (Health.IsDead) Health.Revive(); else Health.Heal(Health.Max); } }

    [ContextMenu("Test/Kill Feed Entry")]
    private void TestFeed() { if (killFeed != null) killFeed.Push(LocalPlayerName, "M4", "Infected", theme.ally, theme.enemy, true); }

    [ContextMenu("Test/Announcement")]
    private void TestAnnounce() => Announce("HORDE INCOMING!", 3f, urgent: true);
}

/// <summary>Base class of the HUD parts. Each one builds its own UI under a full-screen RectTransform.</summary>
public abstract class HUDWidget : MonoBehaviour
{
    protected GameHUD Hud { get; private set; }
    protected HUDTheme Theme => Hud.Theme;
    /// <summary>Full-screen RectTransform this widget builds under.</summary>
    protected RectTransform Area { get; private set; }

    public void Initialize(GameHUD hud, RectTransform rect)
    {
        Hud = hud;
        Area = rect;
        Build();
    }

    protected abstract void Build();

    /// <summary>Weapon currently in hands (null when none / holstered).</summary>
    protected Weapon ActiveWeapon => Hud.Weapons != null ? Hud.Weapons.ActiveWeapon : null;
}
