using UnityEngine;
using System.Collections;

public class FlameTrap : MonoBehaviour
{
    public float damage = 10f;
    public float activeTime = 1f;
    public float cooldownTime = 2f;

    public ParticleSystem flameEffect;

    private Collider flameCollider;
    private bool isActive = false;
    private Coroutine flameRoutine;

    private void Awake()
    {
        flameCollider = GetComponent<Collider>();

        if (flameCollider != null)
        {
            flameCollider.isTrigger = true;
            flameCollider.enabled = false;
        }

        if (flameEffect != null)
        {
            flameEffect.Stop(
                true,
                ParticleSystemStopBehavior.StopEmittingAndClear
            );
        }
    }

    private void OnEnable()
    {
        flameRoutine = StartCoroutine(FlameLoop());
    }

    private void OnDisable()
    {
        if (flameRoutine != null)
        {
            StopCoroutine(flameRoutine);
            flameRoutine = null;
        }

        DeactivateFlame();
    }

    private IEnumerator FlameLoop()
    {
        while (true)
        {
            ActivateFlame();

            yield return new WaitForSeconds(activeTime);

            DeactivateFlame();

            yield return new WaitForSeconds(cooldownTime);
        }
    }

    private void ActivateFlame()
    {
        isActive = true;

        if (flameEffect != null)
            flameEffect.Play();

        if (flameCollider != null)
            flameCollider.enabled = true;
    }

    private void DeactivateFlame()
    {
        isActive = false;

        if (flameEffect != null)
        {
            flameEffect.Stop(
                true,
                ParticleSystemStopBehavior.StopEmittingAndClear
            );
        }

        if (flameCollider != null)
            flameCollider.enabled = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isActive && other.CompareTag("Player"))
        {
            UIManager playerHealth = other.GetComponent<UIManager>();

            if (playerHealth != null)
                playerHealth.TakeDamage(damage);
        }
    }
}
