
using UnityEngine;

public class AnimationBoundSpawner : MonoBehaviour
{
    [Header("Slime Prefab")]
    [SerializeField] private GameObject slimePrefab;

    [Header("Spawn Settings")]
    [SerializeField] private int slimeCount = 100;
    [SerializeField] private int columnCount = 10;
    [SerializeField] private float spacing = 2f;

    private void Start()
    {
        SpawnSlimes();
    }

    private void SpawnSlimes()
    {
        if (slimePrefab == null)
        {
            Debug.LogWarning("Slime Prefab is missing.");
            return;
        }

        for (int i = 0; i < slimeCount; i++)
        {
            int row = i / columnCount;
            int column = i % columnCount;

            Vector3 position = transform.position +
                new Vector3(
                    column * spacing,
                    0f,
                    row * spacing
                );

            GameObject slime = Instantiate(
                slimePrefab,
                position,
                Quaternion.identity,
                transform
            );

            Animator animator =
                slime.GetComponentInChildren<Animator>();

            if (animator != null)
            {
                animator.cullingMode =
                    AnimatorCullingMode.AlwaysAnimate;
            }
            else
            {
                Debug.LogWarning(
                    "Animator not found on " + slime.name
                );
            }
        }

        Debug.Log("Spawned " + slimeCount + " Animation Test Slimes.");
    }
}
