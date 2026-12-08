using UnityEngine;

public class ContinuousUpdateZone : MonoBehaviour
{
    [Header("Continuous Update Scripts")]
    [SerializeField]
    private MonoBehaviour[] controlledScripts;

    [Header("Zone Settings")]
    [SerializeField]
    private string playerTag = "Player";

    private void Awake()
    {
        SetScriptsActive(false);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(playerTag))
        {
            SetScriptsActive(true);
            Debug.Log("Continuous Updates: ON");
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag(playerTag))
        {
            SetScriptsActive(false);
            Debug.Log("Continuous Updates: OFF");
        }
    }

    private void SetScriptsActive(bool active)
    {
        foreach (MonoBehaviour script in controlledScripts)
        {
            if (script != null)
            {
                script.enabled = active;
            }
        }
    }
}
