using UnityEngine;
using UnityEngine.UI;

/// <summary>Bottom-right: weapon name, fire mode, magazine / reserve, magazine bar, reload progress and inventory slots.</summary>
public class HUDWeaponPanel : HUDWidget
{
    private const float CardWidth = 400f;
    private const float CardHeight = 112f;
    private const float SlotHeight = 40f;
    private const float SlotGap = 8f;
    private const int MaxBulletSegments = 40;

    private RectTransform card;
    private CanvasGroup cardGroup;
    private Text weaponName;
    private Text modeLabel;
    private Text ammo;
    private UIShape magBack;
    private UIShape magFill;
    private UIShape stripe;

    private Slot primary;
    private Slot secondary;
    private Slot grenade;

    private Weapon shownWeapon;
    private int shownMag = int.MinValue;
    private int shownReserve = int.MinValue;
    private bool shownReloading;
    private float punch;

    protected override void Build()
    {
        float skew = Theme.skew;
        Vector2 anchor = new Vector2(1f, 0f);
        Vector2 cardPos = new Vector2(-Hud.Margin.x, Hud.Margin.y);

        card = HUDFactory.Rect("Card", Area, anchor, anchor, cardPos, new Vector2(CardWidth, CardHeight));
        cardGroup = card.gameObject.AddComponent<CanvasGroup>();
        cardGroup.interactable = cardGroup.blocksRaycasts = false;

        UIShape bg = HUDFactory.Box("Background", card, Vector2.zero, Vector2.zero, Vector2.zero, card.sizeDelta, Theme.panel, skew);
        bg.BottomTint = new Color(0.65f, 0.65f, 0.65f, 1f);
        stripe = HUDFactory.Box("Stripe", card, anchor, anchor, Vector2.zero, new Vector2(8f + skew, CardHeight), Theme.accent, skew);

        modeLabel = HUDFactory.Label("Mode", card, Theme, 15, Theme.accent, TextAnchor.LowerLeft,
                                     Vector2.zero, Vector2.zero, new Vector2(30f, 82f), new Vector2(160f, 20f));
        weaponName = HUDFactory.Label("Name", card, Theme, 19, Theme.textDim, TextAnchor.LowerRight,
                                      anchor, anchor, new Vector2(-40f, 80f), new Vector2(300f, 24f));
        ammo = HUDFactory.Label("Ammo", card, Theme, 66, Theme.text, TextAnchor.LowerRight,
                                anchor, anchor, new Vector2(-40f, 18f), new Vector2(340f, 72f), FontStyle.BoldAndItalic);
        ammo.rectTransform.pivot = new Vector2(0.85f, 0.25f);
        ammo.rectTransform.anchoredPosition += new Vector2(-340f * 0.15f, 72f * 0.25f);

        var barPos = new Vector2(22f, 12f);
        var barSize = new Vector2(CardWidth - 22f - 40f, 9f);
        magBack = HUDFactory.Box("MagBack", card, Vector2.zero, Vector2.zero, barPos, barSize, Theme.panelLight, 4f);
        magFill = HUDFactory.Box("MagFill", card, Vector2.zero, Vector2.zero, barPos, barSize, Theme.text, 4f);

        // Inventory slots above the card: [1] primary  [2] secondary  [G] grenades
        float slotWidth = (CardWidth - SlotGap * 2f) / 3f;
        float slotY = Hud.Margin.y + CardHeight + 10f;
        GameInputs inputs = Hud.Inputs;
        primary = new Slot(Area, Theme, new Vector2(-Hud.Margin.x - (slotWidth + SlotGap) * 2f, slotY), slotWidth,
                           GameHUD.KeyLabel(inputs != null ? inputs.primaryWeapon : null, "1"));
        secondary = new Slot(Area, Theme, new Vector2(-Hud.Margin.x - (slotWidth + SlotGap), slotY), slotWidth,
                             GameHUD.KeyLabel(inputs != null ? inputs.secondaryWeapon : null, "2"));
        grenade = new Slot(Area, Theme, new Vector2(-Hud.Margin.x, slotY), slotWidth,
                           GameHUD.KeyLabel(inputs != null ? inputs.grenade : null, "G"));
    }

    private void LateUpdate()
    {
        float dt = Time.unscaledDeltaTime;
        WeaponManager manager = Hud.Weapons;
        Weapon weapon = ActiveWeapon;

        cardGroup.alpha = Mathf.MoveTowards(cardGroup.alpha, weapon != null ? 1f : 0.35f, dt * 4f);

        if (weapon != shownWeapon)
        {
            shownWeapon = weapon;
            shownMag = shownReserve = int.MinValue;
            HUDFactory.SetText(weaponName, weapon != null ? weapon.Data.displayName.ToUpperInvariant() : "UNARMED");
            HUDFactory.SetText(modeLabel, weapon != null ? ModeName(weapon.Data) : string.Empty);
            int segments = weapon != null && weapon.Data.magazineSize <= MaxBulletSegments ? weapon.Data.magazineSize : 1;
            float gap = segments > 20 ? 2f : 3f;
            magBack.Segments = magFill.Segments = segments;
            magBack.SegmentGap = magFill.SegmentGap = gap;
            punch = 0.6f;
        }

        if (weapon != null) UpdateAmmo(weapon, dt);
        else
        {
            HUDFactory.SetText(ammo, "<size=40>--</size>");
            magFill.Fill = 0f;
        }

        // Slots
        Weapon p = manager != null ? manager.GetWeapon(WeaponSlot.Primary) : null;
        Weapon s = manager != null ? manager.GetWeapon(WeaponSlot.Secondary) : null;
        primary.Set(p != null ? p.Data.displayName : null, p != null && p == weapon, Theme, dt);
        secondary.Set(s != null ? s.Data.displayName : null, s != null && s == weapon, Theme, dt);
        int grenades = manager != null ? manager.Grenades : 0;
        string grenadeName = manager != null && manager.GrenadeType != null ? manager.GrenadeType.displayName : "Throwable";
        grenade.Set(grenades > 0 ? $"{Shorten(grenadeName.ToUpperInvariant(), 9)} x{grenades}" : null, false, Theme, dt);
    }

    private void UpdateAmmo(Weapon weapon, float dt)
    {
        WeaponData data = weapon.Data;
        bool reloading = weapon.IsReloading;
        int mag = weapon.Magazine;
        int reserve = weapon.Reserve;

        if (mag != shownMag || reserve != shownReserve || reloading != shownReloading)
        {
            if (mag < shownMag && shownMag != int.MinValue) punch = Mathf.Min(1f, punch + 0.35f);
            shownMag = mag;
            shownReserve = reserve;
            shownReloading = reloading;

            float fraction = (float)mag / Mathf.Max(1, data.magazineSize);
            Color magColor = mag == 0 ? Theme.danger : fraction <= 0.25f ? Theme.healthMid : Theme.text;
            string reserveText = data.infiniteReserveAmmo ? "INF" : reserve.ToString();
            Color reserveColor = !data.infiniteReserveAmmo && reserve == 0 ? Theme.danger : Theme.textDim;
            HUDFactory.SetText(ammo,
                $"<color=#{HUDTheme.Hex(magColor)}>{mag}</color><size=30><color=#{HUDTheme.Hex(reserveColor)}>  / {reserveText}</color></size>");
            HUDFactory.SetText(modeLabel, reloading ? "RELOADING" : ModeName(data));
        }

        if (reloading)
        {
            magFill.Segments = 1;
            magFill.Fill = weapon.ReloadProgress;
            magFill.color = Theme.accent;
        }
        else
        {
            int segments = data.magazineSize <= MaxBulletSegments ? data.magazineSize : 1;
            magFill.Segments = segments;
            float fraction = (float)weapon.Magazine / Mathf.Max(1, data.magazineSize);
            magFill.Fill = fraction;
            magFill.color = fraction <= 0.25f ? (weapon.Magazine == 0 ? Theme.danger : Theme.healthMid) : Theme.text;
        }
        stripe.color = reloading ? Color.Lerp(Theme.accent, Theme.text, Mathf.PingPong(Time.unscaledTime * 3f, 1f)) : Theme.accent;

        punch = Mathf.MoveTowards(punch, 0f, dt * 5f);
        ammo.rectTransform.localScale = Vector3.one * (1f + punch * 0.12f);
    }

    private static string ModeName(WeaponData data)
    {
        switch (data.fireMode)
        {
            case FireMode.FullAuto: return "AUTO";
            case FireMode.Burst: return $"BURST x{data.burstCount}";
            default: return data.pelletsPerShot > 1 ? "PUMP" : "SEMI";
        }
    }

    private static string Shorten(string s, int max) => s.Length <= max ? s : s.Substring(0, max - 1) + ".";

    // ------------------------------------------------------------------ Slot

    private sealed class Slot
    {
        private readonly UIShape background;
        private readonly UIShape underline;
        private readonly UIShape keyCap;
        private readonly Text key;
        private readonly Text label;
        private readonly CanvasGroup group;
        private float active;

        public Slot(RectTransform parent, HUDTheme theme, Vector2 position, float width, string keyText)
        {
            Vector2 anchor = new Vector2(1f, 0f);
            RectTransform root = HUDFactory.Rect("Slot " + keyText, parent, anchor, anchor, position, new Vector2(width, SlotHeight));
            group = root.gameObject.AddComponent<CanvasGroup>();
            group.interactable = group.blocksRaycasts = false;

            background = HUDFactory.Box("Background", root, Vector2.zero, Vector2.zero, Vector2.zero, root.sizeDelta, theme.panel, 8f);
            underline = HUDFactory.Box("Underline", root, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(width, 3f), theme.accent, 0.6f);
            keyCap = HUDFactory.Box("KeyCap", root, Vector2.zero, Vector2.zero, new Vector2(10f, 8f), new Vector2(26f, 24f), theme.panelLight, 2f);
            key = HUDFactory.Label("Key", keyCap.transform, theme, 15, theme.text, TextAnchor.MiddleCenter,
                                   new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(1f, 0f), new Vector2(26f, 24f),
                                   FontStyle.Bold, false);
            key.text = keyText.Length > 3 ? keyText.Substring(0, 3) : keyText;
            label = HUDFactory.Label("Label", root, theme, 15, theme.textDim, TextAnchor.MiddleLeft,
                                     Vector2.zero, Vector2.zero, new Vector2(44f, 0f), new Vector2(width - 50f, SlotHeight));
        }

        public void Set(string name, bool isActive, HUDTheme theme, float dt)
        {
            bool empty = string.IsNullOrEmpty(name);
            HUDFactory.SetText(label, empty ? "-" : Shorten(name.ToUpperInvariant(), 14));
            active = Mathf.MoveTowards(active, isActive ? 1f : 0f, dt * 8f);

            group.alpha = empty ? 0.45f : Mathf.Lerp(0.8f, 1f, active);
            background.color = Color.Lerp(theme.panel, HUDFactory.WithAlpha(theme.accent, 0.28f), active);
            underline.color = HUDFactory.WithAlpha(theme.accent, active);
            keyCap.color = Color.Lerp(theme.panelLight, theme.accent, active);
            key.color = Color.Lerp(theme.text, Color.black, active);
            label.color = Color.Lerp(theme.textDim, theme.text, active);
        }
    }
}
