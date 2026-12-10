using UnityEngine;

public class BloodEffectsManager : MonoBehaviour
{
    private ParticleSystem bloodParticleSystem;

    public static BloodEffectsManager Instance { get; private set; }

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        bloodParticleSystem = GetComponent<ParticleSystem>();
    }

    public void SpawnBloodEffect(Vector3 position, Vector3 normal)
    {
        bloodParticleSystem.transform.position = position;
        bloodParticleSystem.transform.rotation = Quaternion.LookRotation(normal);
        bloodParticleSystem.Play();
    }
}
