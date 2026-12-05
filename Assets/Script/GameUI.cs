using UnityEngine;
using TMPro;

public class GameUI : MonoBehaviour
{
    public TextMeshProUGUI scoreTimeText;
    private GameSta gameState;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        gameState = FindObjectOfType<GameSta>();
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
