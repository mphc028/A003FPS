using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Marks a survivor (the player or an AI / remote teammate). The HUD lists every TeamMember
/// that isn't the local player in the teammates panel, with its name and health.
/// Health comes from a PlayerHealth or Health on the same object (or its parents).
/// </summary>
[DisallowMultipleComponent]
public class TeamMember : MonoBehaviour
{
    private static readonly List<TeamMember> all = new List<TeamMember>();
    /// <summary>Every enabled team member.</summary>
    public static IReadOnlyList<TeamMember> All => all;

    [SerializeField] private string displayName = "Survivor";
    [Tooltip("Accent colour for this survivor's name in the HUD.")]
    [SerializeField] private Color color = new Color(0.55f, 0.85f, 1f);

    public string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;
    public Color Color => color;
    public IHealthReadout Health { get; private set; }

    private void Awake() => Health = GetComponentInParent<IHealthReadout>();

    private void OnEnable() { if (!all.Contains(this)) all.Add(this); }
    private void OnDisable() => all.Remove(this);

    public void SetDisplayName(string value) => displayName = value;
}
