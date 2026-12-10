using UnityEngine;
using UnityEngine.UI;

/// <summary>Center: X-shaped hit marker when the player damages something (red and bigger on a kill).</summary>
public class HUDHitMarker : HUDWidget
{
    private const float HitDuration = 0.22f;
    private const float KillDuration = 0.5f;

    private RectTransform root;
    private Image[] lines;
    private float timer;
    private float duration = HitDuration;
    private bool kill;
    private int lastHitFrame = -1;
    private int lastKillFrame = -1;

    protected override void Build()
    {
        root = HUDFactory.Rect("Marker", Area, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        lines = new Image[4];
        for (int i = 0; i < 4; i++)
        {
            float angle = 45f + 90f * i;
            Vector2 dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            Image line = HUDFactory.Solid("Line" + i, root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                                          dir * 15f, new Vector2(2.5f, 11f), Theme.hitMarker);
            line.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle - 90f);
            HUDFactory.AddOutline(line, new Color(0f, 0f, 0f, 0.55f), 1f);
            lines[i] = line;
        }
        root.gameObject.SetActive(false);
        CombatEvents.DamageApplied += OnDamage;
    }

    private void OnDestroy() => CombatEvents.DamageApplied -= OnDamage;

    private void OnDamage(DamageReport report)
    {
        if (Hud.Player == null || report.Info.Instigator != Hud.Player.gameObject) return;
        if (report.Target == Hud.Player.gameObject) return; // own grenade

        int frame = Time.frameCount;
        if (report.Killed)
        {
            kill = true;
            duration = KillDuration;
            timer = KillDuration;
            if (lastKillFrame != frame) Hud.PlayOneShot(Hud.KillConfirmSound);
            lastKillFrame = frame;
        }
        else if (!kill || timer <= 0f)
        {
            kill = false;
            duration = HitDuration;
            timer = HitDuration;
            if (lastHitFrame != frame) Hud.PlayOneShot(Hud.HitMarkerSound, 0.7f); // shotguns: one tick per shot
        }
        lastHitFrame = frame;
        root.gameObject.SetActive(true);
    }

    private void LateUpdate()
    {
        if (timer <= 0f) return;
        timer -= Time.unscaledDeltaTime;
        float t = 1f - Mathf.Clamp01(timer / duration); // 0 -> 1

        float scale = (kill ? 1.35f : 1f) * Mathf.Lerp(1.5f, 1f, Mathf.Clamp01(t * 6f));
        root.localScale = Vector3.one * scale;
        Color c = kill ? Theme.killMarker : Theme.hitMarker;
        c.a *= 1f - t * t;
        foreach (Image line in lines) line.color = c;

        if (timer <= 0f)
        {
            kill = false;
            root.gameObject.SetActive(false);
        }
    }
}
