using UnityEngine;

public class GameState : MonoBehaviour
{
    public int score;
    public float timeSpent;
    public bool timerStarted;
    private float reloadTime = 2f;
    private float reloadTimer;
    public int bulletsNumber;
    public int maxBulletsNumber = 10;
    public bool isAiming;
    public bool IsReloading => reloadTimer > 0f;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        score = 0;
        timeSpent = 0f;
        timerStarted = false;
        bulletsNumber = maxBulletsNumber;
        reloadTimer = 0f;
        isAiming = false;
    }

    // Update is called once per frame
    void Update()
    {
        if (timerStarted)
        {
            timeSpent += Time.deltaTime;
        }
        
        if (reloadTimer > 0f)
        {
            reloadTimer -= Time.deltaTime;
            if (reloadTimer <= 0f)
            {
                bulletsNumber = maxBulletsNumber;
                reloadTimer = 0f;
            }
        }

    }

    public void StartReload()
    {
        if (IsReloading || bulletsNumber >= maxBulletsNumber)
        {
            return;
        }

        reloadTimer = reloadTime;
    }
}
