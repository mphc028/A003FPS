using UnityEngine;
using UnityEngine.Events;

/// <summary>Simple health component that receives bullet and explosion damage (enemies, props...).</summary>
public class Health : MonoBehaviour, IDamageable, IHealthReadout
{
    [Tooltip("Name shown in the kill feed. Empty = GameObject name.")]
    [SerializeField] private string displayName;
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private bool destroyOnDeath = true;
    [SerializeField] private float destroyDelay = 0f;

    public UnityEvent<float> onDamaged;
    public UnityEvent onDied;

    public string DisplayName => displayName;
    public float Current { get; private set; }
    public float Max => maxHealth;
    public float Temporary => 0f;
    public bool IsDead => Current <= 0f;

    private void Awake() => Current = maxHealth;

    public void TakeDamage(in DamageInfo damage)
    {
        if (IsDead || damage.Amount <= 0f) return;

        float before = Current;
        Current = Mathf.Max(0f, Current - damage.Amount);
        onDamaged?.Invoke(damage.Amount);

        CombatEvents.Report(new DamageReport
        {
            Target = gameObject,
            TargetName = CombatEvents.NameOf(gameObject),
            Info = damage,
            Applied = before - Current,
            Killed = IsDead
        });

        if (IsDead)
        {
            onDied?.Invoke();
            if (destroyOnDeath) Destroy(gameObject, destroyDelay);
        }
    }

    public void Heal(float amount)
    {
        if (IsDead) return;
        Current = Mathf.Min(maxHealth, Current + amount);
    }
}
