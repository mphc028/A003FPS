using System;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Survivor health in a co-op zombie shooter style:
///   - Permanent health (healed by medkits) and temporary health (painkillers / adrenaline) that slowly drains.
///   - Damage takes temporary health first.
///   - Raises events with the full DamageInfo so the HUD can show where the damage came from.
/// Put it on the same GameObject as PlayerController (Tools > FPS > Setup Player does it for you).
/// </summary>
[DisallowMultipleComponent]
public class PlayerHealth : MonoBehaviour, IDamageable, IHealthReadout
{
    [SerializeField] private float maxHealth = 100f;
    [Tooltip("Temporary health lost per second (painkillers style).")]
    [SerializeField] private float temporaryDecayPerSecond = 0.27f;
    [Tooltip("Multiplier for damage the player does to themselves (own grenades). 0 = immune.")]
    [SerializeField, Range(0f, 1f)] private float selfDamageMultiplier = 0.5f;
    [SerializeField] private bool invulnerable;
    [Tooltip("Put the weapons away while dead (and draw them again on Revive).")]
    [SerializeField] private bool disableWeaponsWhileDead = true;

    [Header("Events")]
    public UnityEvent<float> onDamaged;
    public UnityEvent onDied;

    /// <summary>Raised after damage is applied (amount actually removed).</summary>
    public event Action<DamageInfo, float> Damaged;
    public event Action<float> Healed;
    public event Action Died;
    public event Action Revived;

    public float Current { get; private set; }
    public float Max => maxHealth;
    public float Temporary { get; private set; }
    public bool IsDead { get; private set; }
    /// <summary>Permanent + temporary, capped at Max.</summary>
    public float Total => Mathf.Min(maxHealth, Current + Temporary);
    public float Normalized => maxHealth > 0f ? Total / maxHealth : 0f;
    public bool Invulnerable { get => invulnerable; set => invulnerable = value; }

    private void Awake() => Current = maxHealth;

    private void Update()
    {
        if (Temporary > 0f && !IsDead)
            Temporary = Mathf.Max(0f, Temporary - temporaryDecayPerSecond * Time.deltaTime);
    }

    public void TakeDamage(in DamageInfo damage)
    {
        if (IsDead || invulnerable || damage.Amount <= 0f) return;

        float amount = damage.Amount;
        if (damage.Instigator == gameObject) amount *= selfDamageMultiplier;
        if (amount <= 0f) return;

        float before = Current + Temporary;
        float fromTemporary = Mathf.Min(Temporary, amount);
        Temporary -= fromTemporary;
        Current = Mathf.Max(0f, Current - (amount - fromTemporary));
        float applied = before - (Current + Temporary);

        if (Current <= 0f)
        {
            Current = 0f;
            Temporary = 0f;
            IsDead = true;
        }

        onDamaged?.Invoke(applied);
        Damaged?.Invoke(damage, applied);
        CombatEvents.Report(new DamageReport
        {
            Target = gameObject,
            TargetName = CombatEvents.NameOf(gameObject),
            Info = damage,
            Applied = applied,
            Killed = IsDead
        });

        if (IsDead)
        {
            if (disableWeaponsWhileDead && TryGetComponent(out WeaponManager weapons)) weapons.SetWeaponsEnabled(false);
            onDied?.Invoke();
            Died?.Invoke();
        }
    }

    /// <summary>Permanent healing (medkit). Removes temporary health that would go over the max.</summary>
    public void Heal(float amount)
    {
        if (IsDead || amount <= 0f) return;
        Current = Mathf.Min(maxHealth, Current + amount);
        Temporary = Mathf.Min(Temporary, maxHealth - Current);
        Healed?.Invoke(amount);
    }

    /// <summary>Temporary healing (painkillers / adrenaline). Drains over time.</summary>
    public void AddTemporaryHealth(float amount)
    {
        if (IsDead || amount <= 0f) return;
        Temporary = Mathf.Min(maxHealth - Current, Temporary + amount);
        Healed?.Invoke(amount);
    }

    /// <summary>Brings the player back (respawn / rescue) with the given health.</summary>
    public void Revive(float health = -1f)
    {
        Current = health > 0f ? Mathf.Min(health, maxHealth) : maxHealth;
        Temporary = 0f;
        bool wasDead = IsDead;
        IsDead = false;
        if (!wasDead) return;
        if (disableWeaponsWhileDead && TryGetComponent(out WeaponManager weapons)) weapons.SetWeaponsEnabled(true);
        Revived?.Invoke();
    }
}
