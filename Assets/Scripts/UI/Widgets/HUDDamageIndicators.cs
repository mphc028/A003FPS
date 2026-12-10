using UnityEngine;

/// <summary>Arcs around the crosshair pointing to where damage came from. They follow the source as you turn.</summary>
public class HUDDamageIndicators : HUDWidget
{
    private const int PoolSize = 8;
    private const float Lifetime = 1.6f;
    private const float Arc = 46f;

    private struct Indicator
    {
        public UIShape Shape;
        public GameObject Source;
        public Vector3 Position;
        public float Age;
        public float Intensity;
        public bool Active;
    }

    private readonly Indicator[] pool = new Indicator[PoolSize];

    protected override void Build()
    {
        for (int i = 0; i < PoolSize; i++)
        {
            UIShape arc = HUDFactory.Ring("Indicator" + i, Area, Vector2.zero, 330f, 16f, Theme.danger, Arc, 3, 3f);
            arc.StartAngle = 90f + Arc * 0.5f; // centered on "up" (= in front)
            arc.Clockwise = true;
            arc.enabled = false;
            pool[i].Shape = arc;
        }
        if (Hud.Health != null) Hud.Health.Damaged += OnDamaged;
    }

    private void OnDestroy()
    {
        if (Hud != null && Hud.Health != null) Hud.Health.Damaged -= OnDamaged;
    }

    private void OnDamaged(DamageInfo info, float applied)
    {
        if (Hud.Player == null) return;
        Vector3 playerPos = Hud.Player.transform.position;

        GameObject source = info.Instigator != null && info.Instigator != Hud.Player.gameObject ? info.Instigator : null;
        Vector3 position;
        if (source != null) position = source.transform.position;
        else if (info.Direction.sqrMagnitude > 0.001f) position = playerPos - info.Direction.normalized * 10f;
        else return; // no direction known

        float intensity = Mathf.Clamp01(0.45f + applied / 30f);

        // Same attacker: refresh its indicator instead of stacking.
        int slot = -1;
        if (source != null)
            for (int i = 0; i < PoolSize && slot < 0; i++)
                if (pool[i].Active && pool[i].Source == source) slot = i;
        for (int i = 0; i < PoolSize && slot < 0; i++)
            if (!pool[i].Active) slot = i;
        if (slot < 0)
        {
            slot = 0; // all busy: reuse the oldest
            for (int i = 1; i < PoolSize; i++)
                if (pool[i].Age > pool[slot].Age) slot = i;
        }

        pool[slot].Source = source;
        pool[slot].Position = position;
        pool[slot].Age = 0f;
        pool[slot].Intensity = Mathf.Max(intensity, pool[slot].Active ? pool[slot].Intensity : 0f);
        pool[slot].Active = true;
        pool[slot].Shape.enabled = true;
    }

    private void LateUpdate()
    {
        Camera cam = Hud.ViewCamera;
        float dt = Time.unscaledDeltaTime;
        for (int i = 0; i < PoolSize; i++)
        {
            if (!pool[i].Active) continue;
            pool[i].Age += dt;
            if (pool[i].Age >= Lifetime || cam == null)
            {
                pool[i].Active = false;
                pool[i].Shape.enabled = false;
                continue;
            }
            if (pool[i].Source != null) pool[i].Position = pool[i].Source.transform.position;

            Vector3 local = cam.transform.InverseTransformDirection(pool[i].Position - cam.transform.position);
            float angle = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg; // 0 = in front, + = right
            pool[i].Shape.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -angle);

            float t = pool[i].Age / Lifetime;
            float alpha = pool[i].Intensity * (1f - t * t);
            pool[i].Shape.color = HUDFactory.WithAlpha(Theme.danger, alpha);
            pool[i].Shape.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.9f, 1f, Mathf.Clamp01(pool[i].Age * 8f));
        }
    }
}
