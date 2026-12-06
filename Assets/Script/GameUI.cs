using UnityEngine;
using TMPro;

public class GameUI : MonoBehaviour
{
    public TextMeshProUGUI scoreTimeText;
    private GameState gameState;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        gameState = FindObjectOfType<GameState>();
    }

    // Update is called once per frame
    void Update()
    {
        if (gameState != null && scoreTimeText != null)
        {
            scoreTimeText.text = $"Score: {gameState.score}  Time: {gameState.timeSpent:F1}s";
        }
    }
}
