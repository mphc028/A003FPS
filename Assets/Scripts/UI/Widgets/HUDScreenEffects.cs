using UnityEngine;
using UnityEngine.UI;

/// <summary>Full screen: red flash when hurt, pulsing vignette at critical health, green flash when healed, death screen.</summary>
public class HUDScreenEffects : HUDWidget
{
    private RawImage damageVignette;
    private RawImage criticalVignette;
    private RawImage healVignette;
    private CanvasGroup deathGroup;
    private Text deathSubtitle;

    private float damageFlash;
    private float healFlash;
    private float critical;
    private float nextDamageSound;
    private bool shownDead;

    protected override void Build()
    {
        Texture2D texture = HUDFactory.VignetteTexture();
        criticalVignette = Vignette("Critical", texture);
        damageVignette = Vignette("Damage", texture);
        healVignette = Vignette("Heal", texture);

        RectTransform death = HUDFactory.Stretch("Death", Area);
        deathGroup = death.gameObject.AddComponent<CanvasGroup>();
        deathGroup.alpha = 0f;
        deathGroup.interactable = deathGroup.blocksRaycasts = false;
        Image dim = death.gameObject.AddComponent<Image>();
        dim.color = new Color(0.05f, 0f, 0f, 0.7f);
        dim.raycastTarget = false;

        UIShape band = HUDFactory.Box("Band", death, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f),
                                      new Vector2(760f, 150f), Theme.panel, Theme.skew * 2f);
        band.BottomTint = new Color(0.5f, 0.5f, 0.5f, 1f);
        Text title = HUDFactory.Label("Title", death, Theme, 84, Theme.danger, TextAnchor.MiddleCenter,
                                      new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 26f), new Vector2(900f, 100f),
                                      FontStyle.BoldAndItalic);
        title.text = "YOU DIED";
        deathSubtitle = HUDFactory.Label("Subtitle", death, Theme, 22, Theme.textDim, TextAnchor.MiddleCenter,
                                         new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -36f), new Vector2(900f, 30f));
        deathSubtitle.text = "YOUR TEAM WILL HAVE TO CARRY ON WITHOUT YOU";

        if (Hud.Health != null)
        {
            Hud.Health.Damaged += OnDamaged;
            Hud.Health.Healed += OnHealed;
        }
    }

    private RawImage Vignette(string name, Texture texture)
    {
        RectTransform rt = HUDFactory.Stretch(name, Area);
        RawImage image = rt.gameObject.AddComponent<RawImage>();
        image.texture = texture;
        image.raycastTarget = false;
        image.color = Color.clear;
        image.enabled = false;
        return image;
    }

    private void OnDestroy()
    {
        if (Hud == null || Hud.Health == null) return;
        Hud.Health.Damaged -= OnDamaged;
        Hud.Health.Healed -= OnHealed;
    }

    private void OnDamaged(DamageInfo info, float applied)
    {
        damageFlash = Mathf.Clamp01(damageFlash + 0.35f + applied / 40f);
        if (Time.unscaledTime >= nextDamageSound)
        {
            nextDamageSound = Time.unscaledTime + 0.15f;
            Hud.PlayOneShot(Hud.DamageTakenSound);
        }
    }

    private void OnHealed(float amount) => healFlash = Mathf.Clamp01(healFlash + 0.3f + amount / 100f);

    private void LateUpdate()
    {
        float dt = Time.unscaledDeltaTime;
        PlayerHealth health = Hud.Health;
        bool dead = health != null && health.IsDead;
        float total = health != null ? health.Total : 100f;

        damageFlash = Mathf.MoveTowards(damageFlash, 0f, dt * 1.6f);
        healFlash = Mathf.MoveTowards(healFlash, 0f, dt * 1.2f);

        float criticalTarget = dead ? 0f : total < Theme.midThreshold ? 1f : total < Theme.highThreshold ? 0.35f : 0f;
        critical = Mathf.MoveTowards(critical, criticalTarget, dt * 2f);
        float heartbeat = 0.75f + 0.25f * Mathf.Pow(Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3.2f)), 4f);

        Set(damageVignette, Theme.danger, damageFlash * 0.6f);
        Set(criticalVignette, new Color(0.45f, 0f, 0f, 1f), critical * 0.5f * heartbeat);
        Set(healVignette, Theme.healthHigh, healFlash * 0.35f);

        if (dead && !shownDead) Hud.PlayOneShot(Hud.DeathSound);
        shownDead = dead;
        deathGroup.alpha = Mathf.MoveTowards(deathGroup.alpha, dead ? 1f : 0f, dt * (dead ? 0.8f : 3f));
    }

    private static void Set(RawImage image, Color color, float alpha)
    {
        bool visible = alpha > 0.002f;
        if (image.enabled != visible) image.enabled = visible;
        if (visible) image.color = HUDFactory.WithAlpha(color, alpha);
    }
}
