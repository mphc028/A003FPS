using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Center: dynamic crosshair whose gap matches the weapon's real spread cone, a reload ring,
/// and a low-ammo / reload prompt under it.
/// </summary>
public class HUDCrosshair : HUDWidget
{
    private const float LineLength = 11f;
    private const float LineThickness = 2f;
    private const float BaseGap = 5f;

    private CanvasGroup group;
    private RectTransform up, down, left, right;
    private Image dot;
    private UIShape reloadBack;
    private UIShape reloadRing;
    private Text prompt;

    private float gap = BaseGap;
    private float kick;
    private Weapon subscribed;
    private string reloadKey = "R";

    protected override void Build()
    {
        RectTransform center = HUDFactory.Rect("Center", Area, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        group = center.gameObject.AddComponent<CanvasGroup>();
        group.interactable = group.blocksRaycasts = false;

        up = Line("Up", center, new Vector2(LineThickness, LineLength));
        down = Line("Down", center, new Vector2(LineThickness, LineLength));
        left = Line("Left", center, new Vector2(LineLength, LineThickness));
        right = Line("Right", center, new Vector2(LineLength, LineThickness));
        dot = HUDFactory.Solid("Dot", center, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2f, 2f), Theme.crosshair);
        HUDFactory.AddOutline(dot, new Color(0f, 0f, 0f, 0.5f), 1f);

        reloadBack = HUDFactory.Ring("ReloadBack", Area, Vector2.zero, 54f, 4f, HUDFactory.WithAlpha(Theme.panel, 0.45f));
        reloadRing = HUDFactory.Ring("ReloadRing", Area, Vector2.zero, 54f, 4f, Theme.accent, 360f, 1, 0f);
        reloadRing.StartAngle = 90f;

        prompt = HUDFactory.Label("Prompt", Area, Theme, 20, Theme.text, TextAnchor.MiddleCenter,
                                  new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -78f), new Vector2(400f, 30f));

        if (Hud.Inputs != null) reloadKey = GameHUD.KeyLabel(Hud.Inputs.reload, "R");
    }

    private RectTransform Line(string name, RectTransform parent, Vector2 size)
    {
        Image image = HUDFactory.Solid(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size, Theme.crosshair);
        HUDFactory.AddOutline(image, new Color(0f, 0f, 0f, 0.5f), 1f);
        return image.rectTransform;
    }

    private void OnDestroy() => Subscribe(null);

    private void Subscribe(Weapon weapon)
    {
        if (subscribed == weapon) return;
        if (subscribed != null) subscribed.Fired -= OnFired;
        subscribed = weapon;
        if (subscribed != null) subscribed.Fired += OnFired;
    }

    private void OnFired(Weapon weapon) => kick = Mathf.Min(kick + 5f, 18f);

    private void LateUpdate()
    {
        float dt = Time.unscaledDeltaTime;
        Weapon weapon = ActiveWeapon;
        Subscribe(weapon);

        bool dead = Hud.Health != null && Hud.Health.IsDead;
        bool armed = weapon != null && weapon.IsVisible;
        float aim = weapon != null ? weapon.AimAmount : 0f;
        bool sprinting = Hud.Player != null && Hud.Player.IsSprinting;

        // Alpha
        float target = dead ? 0f : 1f;
        if (armed && Hud.HideCrosshairWhenAiming) target *= 1f - Mathf.Clamp01(aim * 1.5f);
        if (sprinting) target *= 0.35f;
        group.alpha = Mathf.MoveTowards(group.alpha, target, dt * 8f);

        // Gap from the real spread: pixels = tan(spread) / tan(vFov / 2) * halfHeight
        float spreadPixels = 0f;
        Camera cam = Hud.ViewCamera;
        if (armed && cam != null)
        {
            float halfHeight = Area.rect.height * 0.5f;
            float halfFov = Mathf.Max(1f, cam.fieldOfView * 0.5f) * Mathf.Deg2Rad;
            spreadPixels = Mathf.Tan(weapon.Spread * Mathf.Deg2Rad) / Mathf.Tan(halfFov) * halfHeight;
        }
        kick = Mathf.MoveTowards(kick, 0f, dt * 40f);
        float targetGap = BaseGap + Mathf.Min(spreadPixels, 160f) + kick;
        gap = Mathf.Lerp(gap, targetGap, 1f - Mathf.Exp(-dt * 18f));

        float offset = gap + LineLength * 0.5f;
        up.anchoredPosition = new Vector2(0f, offset);
        down.anchoredPosition = new Vector2(0f, -offset);
        left.anchoredPosition = new Vector2(-offset, 0f);
        right.anchoredPosition = new Vector2(offset, 0f);
        bool lines = armed;
        up.gameObject.SetActive(lines);
        down.gameObject.SetActive(lines);
        left.gameObject.SetActive(lines);
        right.gameObject.SetActive(lines);

        // Reload ring
        bool reloading = weapon != null && weapon.IsReloading && !dead;
        reloadRing.enabled = reloadBack.enabled = reloading;
        if (reloading) reloadRing.Fill = weapon.ReloadProgress;

        UpdatePrompt(weapon, dead);
    }

    private void UpdatePrompt(Weapon weapon, bool dead)
    {
        string text = string.Empty;
        Color color = Theme.text;
        if (!dead && weapon != null && weapon.IsVisible && !weapon.IsReloading)
        {
            WeaponData data = weapon.Data;
            bool noReserve = !data.infiniteReserveAmmo && weapon.Reserve <= 0;
            float fraction = (float)weapon.Magazine / Mathf.Max(1, data.magazineSize);
            if (weapon.Magazine == 0 && noReserve)
            {
                text = "NO AMMO";
                color = Theme.danger;
            }
            else if (fraction <= 0.25f && !noReserve)
            {
                text = $"<color=#{HUDTheme.Hex(Theme.accent)}>[{reloadKey}]</color>  RELOAD";
                color = weapon.Magazine == 0 ? Theme.danger : Theme.text;
            }
            else if (fraction <= 0.25f)
            {
                text = "LOW AMMO";
                color = Theme.healthMid;
            }
        }
        HUDFactory.SetText(prompt, text);
        if (text.Length > 0) prompt.color = HUDFactory.WithAlpha(color, 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f)));
    }
}
