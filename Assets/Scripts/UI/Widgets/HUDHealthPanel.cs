using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Bottom-left: player health (segmented bar, temporary health, damage trail) and teammates above it.</summary>
public class HUDHealthPanel : HUDWidget
{
    private const float CardWidth = 470f;
    private const float CardHeight = 112f;
    private const float BarX = 178f;
    private const float BarWidth = 262f;

    public bool ShowTeammates { get; set; } = true;

    private RectTransform card;
    private UIShape stripe;
    private Text nameLabel;
    private Text healthNumber;
    private Text temporaryLabel;
    private UIShape barTrail;
    private UIShape barTemporary;
    private UIShape barMain;

    private float shownHealth = -1f;
    private float shownTemporary = -1f;
    private float trail = 1f;
    private float trailDelay;
    private float punch;

    private RectTransform teamRoot;
    private readonly List<TeammateRow> rows = new List<TeammateRow>();
    private float nextTeamRefresh;

    protected override void Build()
    {
        float skew = Theme.skew;
        card = HUDFactory.Rect("Card", Area, Vector2.zero, Vector2.zero, Hud.Margin, new Vector2(CardWidth, CardHeight));

        UIShape bg = HUDFactory.Box("Background", card, Vector2.zero, Vector2.zero, Vector2.zero, card.sizeDelta, Theme.panel, skew);
        bg.BottomTint = new Color(0.65f, 0.65f, 0.65f, 1f);
        stripe = HUDFactory.Box("Stripe", card, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(8f + skew, CardHeight), Theme.healthHigh, skew);

        nameLabel = HUDFactory.Label("Name", card, Theme, 18, Theme.textDim, TextAnchor.LowerLeft,
                                     Vector2.zero, Vector2.zero, new Vector2(36f, 76f), new Vector2(300f, 24f));
        healthNumber = HUDFactory.Label("Health", card, Theme, 64, Theme.text, TextAnchor.LowerLeft,
                                        Vector2.zero, Vector2.zero, new Vector2(32f, 4f), new Vector2(140f, 74f), FontStyle.BoldAndItalic);
        healthNumber.rectTransform.pivot = new Vector2(0.15f, 0.2f);
        healthNumber.rectTransform.anchoredPosition += new Vector2(140f * 0.15f, 74f * 0.2f);

        HUDFactory.Label("BarLabel", card, Theme, 14, Theme.textDim, TextAnchor.LowerLeft,
                         Vector2.zero, Vector2.zero, new Vector2(BarX + 6f, 58f), new Vector2(120f, 18f)).text = "H E A L T H";
        temporaryLabel = HUDFactory.Label("Temporary", card, Theme, 16, Theme.temporaryHealth, TextAnchor.LowerRight,
                                          Vector2.zero, Vector2.zero, new Vector2(BarX + BarWidth - 124f, 57f), new Vector2(120f, 20f));

        var barSize = new Vector2(BarWidth, 26f);
        var barPos = new Vector2(BarX, 26f);
        HUDFactory.Box("BarBack", card, Vector2.zero, Vector2.zero, barPos, barSize, Theme.panelLight, 8f, 10, 4f);
        barTrail = HUDFactory.Box("BarTrail", card, Vector2.zero, Vector2.zero, barPos, barSize, new Color(1f, 1f, 1f, 0.75f), 8f, 10, 4f);
        barTemporary = HUDFactory.Box("BarTemporary", card, Vector2.zero, Vector2.zero, barPos, barSize, Theme.temporaryHealth, 8f, 10, 4f);
        barMain = HUDFactory.Box("BarMain", card, Vector2.zero, Vector2.zero, barPos, barSize, Theme.healthHigh, 8f, 10, 4f);
        barMain.BottomTint = new Color(0.7f, 0.7f, 0.7f, 1f);

        teamRoot = HUDFactory.Rect("Teammates", Area, Vector2.zero, Vector2.zero,
                                   Hud.Margin + new Vector2(0f, CardHeight + 14f), new Vector2(CardWidth, 200f));

        if (Hud.Health != null) Hud.Health.Damaged += OnDamaged;
    }

    private void OnDestroy()
    {
        if (Hud != null && Hud.Health != null) Hud.Health.Damaged -= OnDamaged;
    }

    private void OnDamaged(DamageInfo info, float applied)
    {
        punch = Mathf.Clamp01(punch + 0.4f + applied / 50f);
        trailDelay = 0.45f;
    }

    private void LateUpdate()
    {
        float dt = Time.unscaledDeltaTime;
        PlayerHealth health = Hud.Health;
        float max = health != null ? Mathf.Max(1f, health.Max) : 100f;
        float current = health != null ? health.Current : 100f;
        float temporary = health != null ? health.Temporary : 0f;
        bool dead = health != null && health.IsDead;
        float total = Mathf.Min(max, current + temporary);
        Color color = dead ? Theme.healthLow : Theme.HealthColor(total);

        // Number (temporary health counts, like painkillers)
        int rounded = Mathf.CeilToInt(total);
        if (!Mathf.Approximately(shownHealth, rounded))
        {
            shownHealth = rounded;
            HUDFactory.SetText(healthNumber, rounded.ToString());
        }
        int temporaryRounded = Mathf.CeilToInt(temporary);
        if (!Mathf.Approximately(shownTemporary, temporaryRounded))
        {
            shownTemporary = temporaryRounded;
            HUDFactory.SetText(temporaryLabel, temporaryRounded > 0 ? $"+{temporaryRounded} TEMP" : string.Empty);
        }

        bool critical = !dead && total < Theme.midThreshold;
        string status = dead ? "DEAD" : critical ? "CRITICAL" : total < Theme.highThreshold ? "INJURED" : string.Empty;
        string statusText = string.IsNullOrEmpty(status) ? string.Empty
            : $"   <color=#{HUDTheme.Hex(color)}>{status}</color>";
        HUDFactory.SetText(nameLabel, Hud.LocalPlayerName.ToUpperInvariant() + statusText);

        // Bars
        float mainFill = current / max;
        barMain.Fill = mainFill;
        barTemporary.Fill = total / max;
        trailDelay -= dt;
        if (trail < total / max) trail = total / max;
        else if (trailDelay <= 0f) trail = Mathf.MoveTowards(trail, total / max, dt * 0.8f);
        barTrail.Fill = trail;

        float pulse = critical ? 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)) : 1f;
        barMain.color = HUDFactory.WithAlpha(color, pulse);
        stripe.color = color;
        healthNumber.color = critical || dead ? Color.Lerp(Theme.text, color, pulse) : Theme.text;

        // Damage punch
        punch = Mathf.MoveTowards(punch, 0f, dt * 3f);
        healthNumber.rectTransform.localScale = Vector3.one * (1f + punch * 0.25f);
        card.anchoredPosition = Hud.Margin + (punch > 0.01f ? Random.insideUnitCircle * punch * 4f : Vector2.zero);

        if (ShowTeammates) UpdateTeammates();
    }

    // ------------------------------------------------------------------ Teammates

    private void UpdateTeammates()
    {
        if (Time.unscaledTime >= nextTeamRefresh)
        {
            nextTeamRefresh = Time.unscaledTime + 0.5f;
            RefreshRows();
        }
        foreach (TeammateRow row in rows) row.Update(Theme);
    }

    private void RefreshRows()
    {
        var members = new List<TeamMember>();
        foreach (TeamMember m in TeamMember.All)
            if (m != null && !IsLocalPlayer(m)) members.Add(m);

        bool same = members.Count == rows.Count;
        for (int i = 0; same && i < members.Count; i++) same = rows[i].Member == members[i];
        if (same) return;

        foreach (TeammateRow row in rows) Destroy(row.Root.gameObject);
        rows.Clear();
        for (int i = 0; i < members.Count; i++)
            rows.Add(new TeammateRow(members[i], teamRoot, Theme, new Vector2(0f, i * 42f)));
    }

    private bool IsLocalPlayer(TeamMember m)
    {
        if (Hud.Player == null) return false;
        Transform p = Hud.Player.transform;
        return m.transform == p || m.transform.IsChildOf(p) || p.IsChildOf(m.transform);
    }

    private sealed class TeammateRow
    {
        public readonly TeamMember Member;
        public readonly RectTransform Root;
        private readonly Text label;
        private readonly Text value;
        private readonly UIShape bar;

        public TeammateRow(TeamMember member, RectTransform parent, HUDTheme theme, Vector2 position)
        {
            Member = member;
            Root = HUDFactory.Rect(member.DisplayName, parent, Vector2.zero, Vector2.zero, position, new Vector2(340f, 36f));
            HUDFactory.Box("Background", Root, Vector2.zero, Vector2.zero, Vector2.zero, Root.sizeDelta, theme.panel, 8f);
            label = HUDFactory.Label("Name", Root, theme, 17, member.Color, TextAnchor.MiddleLeft,
                                     Vector2.zero, Vector2.zero, new Vector2(18f, 0f), new Vector2(150f, 36f));
            label.text = member.DisplayName.ToUpperInvariant();
            HUDFactory.Box("BarBack", Root, Vector2.zero, Vector2.zero, new Vector2(170f, 13f), new Vector2(110f, 10f), theme.panelLight, 3f, 5, 2f);
            bar = HUDFactory.Box("Bar", Root, Vector2.zero, Vector2.zero, new Vector2(170f, 13f), new Vector2(110f, 10f), theme.healthHigh, 3f, 5, 2f);
            value = HUDFactory.Label("Value", Root, theme, 16, theme.text, TextAnchor.MiddleRight,
                                     Vector2.zero, Vector2.zero, new Vector2(282f, 0f), new Vector2(46f, 36f));
        }

        public void Update(HUDTheme theme)
        {
            IHealthReadout h = Member != null ? Member.Health : null;
            if (h == null)
            {
                bar.Fill = 0f;
                HUDFactory.SetText(value, "--");
                return;
            }
            float total = Mathf.Min(h.Max, h.Current + h.Temporary);
            bar.Fill = h.Max > 0f ? total / h.Max : 0f;
            bar.color = theme.HealthColor(total);
            HUDFactory.SetText(value, h.IsDead ? "DEAD" : Mathf.CeilToInt(total).ToString());
            value.color = h.IsDead ? theme.healthLow : theme.text;
        }
    }
}
