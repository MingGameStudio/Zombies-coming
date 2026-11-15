using UnityEngine;

public class animiecontroller : MonoBehaviour
{
    public float moveSpeed;
    public AnimiePass enemyPath;

    [SerializeField] private CastleController castle;
    [SerializeField, Min(1)] private int castleDamage = 10;

    private int currentPathPointIndex;
    private bool hasReachedCastle;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (castle == null)
        {
            castle = FindFirstObjectByType<CastleController>();
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (hasReachedCastle || enemyPath == null || enemyPath.pathPoints == null || enemyPath.pathPoints.Length == 0)
        {
            return;
        }

        Transform currentPathPoint = enemyPath.pathPoints[currentPathPointIndex];
        if (currentPathPoint == null)
        {
            return;
        }

        transform.position = Vector3.MoveTowards(
            transform.position,
            currentPathPoint.position,
            moveSpeed * Time.deltaTime);

        if (transform.position == currentPathPoint.position)
        {
            if (currentPathPointIndex == enemyPath.pathPoints.Length - 1)
            {
                hasReachedCastle = true;
                if (castle != null)
                {
                    castle.DealDamage(castleDamage);
                }
                else
                {
                    Debug.LogWarning("Enemy reached the last path point, but no CastleController was found.", this);
                }

                Destroy(gameObject);
                return;
            }

            currentPathPointIndex++;
        }
    }
}
