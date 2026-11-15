using System.Collections;
using UnityEngine;

public class TargetSpawner : MonoBehaviour
{
    [Header("Target")]
    [Tooltip("Prefab to spawn. Tag its collider object Target so the player can shoot it.")]
    [SerializeField] private GameObject targetPrefab;

    [Header("Spawn Area")]
    [Tooltip("Three existing targets defining the corners of the triangular spawn area. Positions are saved at startup.")]
    [SerializeField] private Transform firstTarget;
    [SerializeField] private Transform secondTarget;
    [SerializeField] private Transform thirdTarget;

    private const int SpawnCount = 5;
    private const float SpawnInterval = 3f;

    private IEnumerator Start()
    {
        if (targetPrefab == null || firstTarget == null || secondTarget == null || thirdTarget == null)
        {
            Debug.LogError("Assign a target prefab and all three existing targets to TargetSpawner.", this);
            yield break;
        }

        // Cache corners so destroying the original targets does not affect spawning.
        Vector3 a = firstTarget.position;
        Vector3 b = secondTarget.position;
        Vector3 c = thirdTarget.position;

        if (Vector3.Cross(b - a, c - a).sqrMagnitude < 0.000001f)
        {
            Debug.LogError("TargetSpawner needs three non-collinear targets to define a triangular area.", this);
            yield break;
        }

        WaitForSeconds delay = new WaitForSeconds(SpawnInterval);
        for (int i = 0; i < SpawnCount; i++)
        {
            yield return delay;

            // Reflect samples outside the triangle for a uniform distribution inside it.
            float u = Random.value;
            float v = Random.value;
            if (u + v > 1f)
            {
                u = 1f - u;
                v = 1f - v;
            }

            Vector3 position = a + u * (b - a) + v * (c - a);
            GameObject target = Instantiate(targetPrefab, position, targetPrefab.transform.rotation);
            target.SetActive(true);
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (firstTarget == null || secondTarget == null || thirdTarget == null) return;

        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(firstTarget.position, secondTarget.position);
        Gizmos.DrawLine(secondTarget.position, thirdTarget.position);
        Gizmos.DrawLine(thirdTarget.position, firstTarget.position);
    }
}
