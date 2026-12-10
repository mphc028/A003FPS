using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Top-right: "Killer [weapon] Victim" lines. Entries involving the local player are highlighted.</summary>
public class HUDKillFeed : HUDWidget
{
    private const int MaxEntries = 6;
    private const float Lifetime = 6f;
    private const float FadeTime = 0.6f;
    private const float EntryHeight = 34f;
    private const float Spacing = 6f;

    private sealed class Entry
    {
        public RectTransform Root;
        public CanvasGroup Group;
        public float Age;
        public float Y;
    }

    private RectTransform container;
    private readonly List<Entry> entries = new List<Entry>();

    protected override void Build()
    {
        Vector2 anchor = Vector2.one;
        container = HUDFactory.Rect("Entries", Area, anchor, anchor, new Vector2(-40f, -36f), new Vector2(600f, 400f));
        CombatEvents.DamageApplied += OnDamage;
    }

    private void OnDestroy() => CombatEvents.DamageApplied -= OnDamage;

    private void OnDamage(DamageReport report)
    {
        if (!report.Killed) return;
        GameObject local = Hud.Player != null ? Hud.Player.gameObject : null;
        GameObject killer = report.Info.Instigator;

        string killerName = killer == null ? "World" : killer == local ? Hud.LocalPlayerName : CombatEvents.NameOf(killer);
        string victimName = report.Target == local ? Hud.LocalPlayerName : report.TargetName;
        if (killer != null && killer == report.Target) victimName = killer == local ? "Yourself" : "Themselves";

        Color killerColor = IsFriendly(killer, local) ? Theme.ally : Theme.enemy;
        Color victimColor = IsFriendly(report.Target, local) ? Theme.ally : Theme.enemy;
        bool involvesPlayer = killer == local || report.Target == local;

        Push(killerName, report.Info.SourceName, victimName, killerColor, victimColor, involvesPlayer);
    }

    private static bool IsFriendly(GameObject go, GameObject local)
    {
        if (go == null) return false;
        return go == local || go.GetComponentInParent<TeamMember>() != null;
    }

    public void Push(string left, string middle, string right, Color leftColor, Color rightColor, bool highlight)
    {
        if (entries.Count >= MaxEntries) Remove(entries[entries.Count - 1]);

        Vector2 anchor = Vector2.one;
        RectTransform root = HUDFactory.Rect("Entry", container, anchor, anchor, Vector2.zero, new Vector2(300f, EntryHeight));
        var group = root.gameObject.AddComponent<CanvasGroup>();
        group.interactable = group.blocksRaycasts = false;

        UIShape bg = HUDFactory.Box("Background", root, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Theme.panel, 8f);
        Stretch(bg.rectTransform);
        if (highlight)
        {
            UIShape mark = HUDFactory.Box("Highlight", root, anchor, anchor, Vector2.zero, new Vector2(12f, EntryHeight), Theme.accent, 8f);
            mark.rectTransform.anchorMin = new Vector2(1f, 0f);
            mark.rectTransform.pivot = new Vector2(1f, 0f);
            mark.rectTransform.sizeDelta = new Vector2(12f, 0f);
        }

        string middleText = string.IsNullOrEmpty(middle) ? "  >  " : $"  <color=#{HUDTheme.Hex(Theme.textDim)}>[{middle.ToUpperInvariant()}]</color>  ";
        Text label = HUDFactory.Label("Text", root, Theme, 18, Theme.text, TextAnchor.MiddleRight,
                                      new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-22f, 0f), new Vector2(560f, EntryHeight));
        label.text = $"<color=#{HUDTheme.Hex(leftColor)}>{left}</color>{middleText}<color=#{HUDTheme.Hex(rightColor)}>{right}</color>";
        root.sizeDelta = new Vector2(Mathf.Ceil(label.preferredWidth) + 44f, EntryHeight);

        var entry = new Entry { Root = root, Group = group, Age = 0f, Y = 0f };
        entries.Insert(0, entry);
        group.alpha = 0f;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    private void Remove(Entry entry)
    {
        entries.Remove(entry);
        if (entry.Root != null) Destroy(entry.Root.gameObject);
    }

    private void LateUpdate()
    {
        float dt = Time.unscaledDeltaTime;
        for (int i = entries.Count - 1; i >= 0; i--)
        {
            Entry e = entries[i];
            e.Age += dt;
            if (e.Age >= Lifetime) { Remove(e); continue; }
        }

        for (int i = 0; i < entries.Count; i++)
        {
            Entry e = entries[i];
            float targetY = -i * (EntryHeight + Spacing);
            e.Y = e.Age < dt * 1.5f ? targetY : Mathf.Lerp(e.Y, targetY, 1f - Mathf.Exp(-dt * 14f));
            float slide = Mathf.Clamp01(e.Age / 0.15f);
            e.Root.anchoredPosition = new Vector2((1f - slide) * 60f, e.Y);
            float fadeOut = Mathf.Clamp01((Lifetime - e.Age) / FadeTime);
            e.Group.alpha = slide * fadeOut;
        }
    }
}
