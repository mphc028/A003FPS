using System;
using UnityEngine;

/// <summary>Read-only health values, used by the HUD for the player, teammates and anything else.</summary>
public interface IHealthReadout
{
    float Current { get; }
    float Max { get; }
    /// <summary>Temporary health on top of Current (painkillers style). 0 if not used.</summary>
    float Temporary { get; }
    bool IsDead { get; }
}

/// <summary>What happened when damage was applied to something.</summary>
public struct DamageReport
{
    public GameObject Target;
    public string TargetName;
    public DamageInfo Info;
    /// <summary>Damage actually removed (can be less than Info.Amount).</summary>
    public float Applied;
    public bool Killed;
}

/// <summary>
/// Global combat notifications (hit markers, kill feed, stats...). Health components report here,
/// so listeners don't have to know about every damageable in the scene.
/// </summary>
public static class CombatEvents
{
    /// <summary>Raised after damage is applied to any Health / PlayerHealth.</summary>
    public static event Action<DamageReport> DamageApplied;

    public static void Report(in DamageReport report) => DamageApplied?.Invoke(report);

    /// <summary>A readable name for an object: TeamMember name, Health name, or the GameObject name without "(Clone)".</summary>
    public static string NameOf(GameObject go)
    {
        if (go == null) return string.Empty;
        TeamMember member = go.GetComponentInParent<TeamMember>();
        if (member != null) return member.DisplayName;
        Health health = go.GetComponentInParent<Health>();
        if (health != null && !string.IsNullOrEmpty(health.DisplayName)) return health.DisplayName;
        return go.name.Replace("(Clone)", string.Empty).Trim();
    }

    // Static events survive "Enter Play Mode" without a domain reload: clear them.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => DamageApplied = null;
}
