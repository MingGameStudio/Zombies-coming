using UnityEngine;

public class Goal : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    void OnTriggerEnter(Collider other)
    {
        GameState gameState = FindObjectOfType<GameState>();
        if (gameState != null)
        {
            gameState.timerStarted = false;
        }
    }
}
