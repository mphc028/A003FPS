using UnityEngine;
using UnityEngine.UI;

/// <summary>Bottom-center: "[E] Pick up M4" for whatever the PlayerInteractor is looking at.</summary>
public class HUDInteractionPrompt : HUDWidget
{
    private RectTransform root;
    private CanvasGroup group;
    private UIShape background;
    private UIShape keyCap;
    private Text keyText;
    private Text label;
    private string shownPrompt;

    protected override void Build()
    {
        Vector2 bottom = new Vector2(0.5f, 0f);
        root = HUDFactory.Rect("Prompt", Area, bottom, bottom, new Vector2(0f, 250f), new Vector2(300f, 46f));
        group = root.gameObject.AddComponent<CanvasGroup>();
        group.interactable = group.blocksRaycasts = false;
        group.alpha = 0f;

        background = HUDFactory.Box("Background", root, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Theme.panel, 10f);
        background.rectTransform.anchorMax = Vector2.one;

        keyCap = HUDFactory.Box("KeyCap", root, Vector2.zero, Vector2.zero, new Vector2(12f, 8f), new Vector2(32f, 30f), Theme.text, 3f);
        keyText = HUDFactory.Label("Key", keyCap.transform, Theme, 18, Color.black, TextAnchor.MiddleCenter,
                                   new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(1f, 0f), new Vector2(32f, 30f),
                                   FontStyle.Bold, false);
        string key = GameHUD.KeyLabel(Hud.Inputs != null ? Hud.Inputs.interact : null, "E");
        keyText.text = key.Length > 3 ? key.Substring(0, 3) : key;

        label = HUDFactory.Label("Label", root, Theme, 21, Theme.text, TextAnchor.MiddleLeft,
                                 Vector2.zero, Vector2.zero, new Vector2(56f, 0f), new Vector2(600f, 46f));
    }

    private void LateUpdate()
    {
        PlayerInteractor interactor = Hud.Interactor;
        IInteractable current = interactor != null ? interactor.Current : null;
        bool dead = Hud.Health != null && Hud.Health.IsDead;
        string prompt = current != null && !dead ? current.InteractionPrompt : null;
        bool visible = !string.IsNullOrEmpty(prompt);

        if (visible && prompt != shownPrompt)
        {
            shownPrompt = prompt;
            label.text = prompt.ToUpperInvariant();
            root.sizeDelta = new Vector2(56f + label.preferredWidth + 26f, 46f);
        }

        bool usable = visible && current.CanInteract(interactor);
        float target = visible ? (usable ? 1f : 0.45f) : 0f;
        group.alpha = Mathf.MoveTowards(group.alpha, target, Time.unscaledDeltaTime * 10f);
        keyCap.color = usable ? Theme.accent : Theme.textDim;
        root.localScale = Vector3.one * Mathf.Lerp(0.92f, 1f, group.alpha);
    }
}
