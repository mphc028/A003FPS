using UnityEngine;
using UnityEngine.AI;

public enum EnemyState
{
    Idle,
    Chasing,
    Attacking
}

public class EnemyController : MonoBehaviour, IDamageable
{
    // Al principi, esta quiet.
    // Si el player està a menys de 10 metres, comença a perseguir-lo.
    // Si el player està a menys de 1 metre, ataca.

    private NavMeshAgent agent;
    private Animator animator;
    private EnemyState currentState = EnemyState.Idle;

    [SerializeField]
    private GameObject attackZone;

    bool isAlive = true;
    float health = 100;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();
    }

    // Update is called once per frame
    void Update()
    {
        if (!isAlive)
            return;

        if (Vector3.Distance(transform.position, PlayerController.Instance.transform.position) < 10f)
        {
            agent.SetDestination(PlayerController.Instance.transform.position);
            
            if (Vector3.Distance(transform.position, PlayerController.Instance.transform.position) > 1f &&
                Vector3.Distance(transform.position, PlayerController.Instance.transform.position) < 2f)
            {
                currentState = EnemyState.Attacking;
                agent.isStopped = true;
                animator.SetTrigger("attack");

            }
            else if (!animator.GetCurrentAnimatorStateInfo(0).IsName("Attack"))
            {
                agent.isStopped = false;
                currentState = EnemyState.Chasing;
            }
        }
        else
        {
            currentState = EnemyState.Idle;
        }

        animator.SetFloat("movement", Mathf.Clamp(agent.velocity.magnitude, 0f, 1f));
    }

    public void ToggleAttackZone(int active)
    {
        attackZone.SetActive(active==1);
    }

    public void TakeDamage(in DamageInfo damage)
    {
        health -= damage.Amount;
        
        if (health <= 0 && isAlive)
        {
            isAlive = false;
            animator.SetTrigger("die");
            agent.isStopped = true;
            GetComponent<Collider>().enabled = false;
            Destroy(gameObject, 5f);
        }

        BloodEffectsManager.Instance.SpawnBloodEffect(damage.Point, damage.Normal);

    }

}
