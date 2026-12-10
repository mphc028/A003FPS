using UnityEngine;
using UnityEngine.UI;

/// <summary>Top-center: current objective (animates when it changes) and big announcements ("HORDE INCOMING!").</summary>
public class HUDObjective : HUDWidget
{
    private RectTransform panel;
    private CanvasGroup panelGroup;
    private UIShape panelBackground;
    private UIShape panelAccent;
    private Text header;
    private Text objectiveText;
    private float objectiveAge = -1f; // < 0 = hidden

    private RectTransform announceRoot;
    private CanvasGroup announceGroup;
    private UIShape announceBand;
    private Text announceText;
    private float announceTime;
    private float announceDuration;
    private bool announceUrgent;

    protected override void Build()
    {
        Vector2 top = new Vector2(0.5f, 1f);
        panel = HUDFactory.Rect("Objective", Area, top, top, new Vector2(0f, -28f), new Vector2(420f, 70f));
        panelGroup = panel.gameObject.AddComponent<CanvasGroup>();
        panelGroup.interactable = panelGroup.blocksRaycasts = false;
        panelGroup.alpha = 0f;

        panelBackground = HUDFactory.Box("Background", panel, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Theme.panel, Theme.skew);
        Stretch(panelBackground.rectTransform);
        panelAccent = HUDFactory.Box("Accent", panel, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(90f, 3f), Theme.accent, 1f);

        header = HUDFactory.Label("Header", panel, Theme, 14, Theme.accent, TextAnchor.UpperCenter,
                                  top, top, new Vector2(0f, -8f), new Vector2(400f, 18f));
        header.text = "O B J E C T I V E";
        objectiveText = HUDFactory.Label("Text", panel, Theme, 25, Theme.text, TextAnchor.UpperCenter,
                                         top, top, new Vector2(0f, -28f), new Vector2(800f, 32f));

        announceRoot = HUDFactory.Rect("Announcement", Area, top, top, new Vector2(0f, -170f), new Vector2(700f, 62f));
        announceGroup = announceRoot.gameObject.AddComponent<CanvasGroup>();
        announceGroup.interactable = announceGroup.blocksRaycasts = false;
        announceGroup.alpha = 0f;
        announceBand = HUDFactory.Box("Band", announceRoot, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Theme.panel, Theme.skew * 1.5f);
        Stretch(announceBand.rectTransform);
        announceText = HUDFactory.Label("Text", announceRoot, Theme, 34, Theme.text, TextAnchor.MiddleCenter,
                                        new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1200f, 62f),
                                        FontStyle.BoldAndItalic);
    }

    public void SetObjective(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            objectiveText.text = string.Empty;
            objectiveAge = -1f; // hide
            return;
        }
        string upper = text.ToUpperInvariant();
        if (objectiveText.text == upper && objectiveAge >= 0f) return;
        objectiveText.text = upper;
        panel.sizeDelta = new Vector2(Mathf.Max(300f, objectiveText.preferredWidth + 90f), 70f);
        objectiveAge = 0f;
    }

    public void Announce(string text, float duration, bool urgent)
    {
        announceText.text = text;
        announceText.color = urgent ? Theme.danger : Theme.text;
        announceRoot.sizeDelta = new Vector2(announceText.preferredWidth + 140f, 62f);
        announceTime = 0f;
        announceDuration = Mathf.Max(0.5f, duration);
        announceUrgent = urgent;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    private void LateUpdate()
    {
        float dt = Time.unscaledDeltaTime;

        // Objective: pops in with a "NEW OBJECTIVE" header for a few seconds.
        if (objectiveAge < 0f)
        {
            panelGroup.alpha = Mathf.MoveTowards(panelGroup.alpha, 0f, dt * 4f);
        }
        else
        {
            objectiveAge += dt;
            float intro = Mathf.Clamp01(objectiveAge / 0.35f);
            panelGroup.alpha = intro;
            panel.localScale = Vector3.one * Mathf.Lerp(1.15f, 1f, intro);
            bool fresh = objectiveAge < 4f;
            HUDFactory.SetText(header, fresh ? "N E W   O B J E C T I V E" : "O B J E C T I V E");
            float flash = fresh ? Mathf.Abs(Mathf.Sin(objectiveAge * 6f)) : 0f;
            panelAccent.color = Color.Lerp(Theme.accent, Theme.text, flash * 0.6f);
            panelAccent.rectTransform.sizeDelta = new Vector2(Mathf.Lerp(90f, panel.sizeDelta.x - 40f, fresh ? 1f - objectiveAge / 4f : 0f), 3f);
        }

        // Announcement
        if (announceDuration > 0f)
        {
            announceTime += dt;
            float fadeIn = Mathf.Clamp01(announceTime / 0.2f);
            float fadeOut = Mathf.Clamp01((announceDuration - announceTime) / 0.5f);
            announceGroup.alpha = fadeIn * fadeOut;
            announceRoot.localScale = Vector3.one * Mathf.Lerp(1.25f, 1f, fadeIn);
            if (announceUrgent)
                announceText.color = Color.Lerp(Theme.danger, Theme.text, Mathf.PingPong(announceTime * 4f, 1f) * 0.5f);
            if (announceTime >= announceDuration) announceDuration = 0f;
        }
        else if (announceGroup.alpha > 0f)
        {
            announceGroup.alpha = 0f;
        }
    }
}
