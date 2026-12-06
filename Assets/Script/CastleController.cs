using UnityEngine;
using UnityEngine.UI;

public class CastleController : MonoBehaviour
{
    [SerializeField, Min(1)] private int maxHealth = 100;
    [SerializeField] private int currentHealth;
    [SerializeField] private Slider healthSlider;

    public int MaxHealth => maxHealth;
    public int CurrentHealth => currentHealth;
    public bool IsDestroyed => currentHealth == 0;

    private void Awake()
    {
        maxHealth = Mathf.Max(1, maxHealth);
        currentHealth = maxHealth;

        if (healthSlider == null)
        {
            Debug.LogWarning("No health slider is assigned to the castle.", this);
            return;
        }

        healthSlider.wholeNumbers = false;
        healthSlider.minValue = 0f;
        healthSlider.maxValue = 1f;
        UpdateHealthSlider();
    }

    public void DealDamage(int damage)
    {
        if (damage <= 0 || IsDestroyed)
        {
            return;
        }

        currentHealth = Mathf.Max(0, currentHealth - damage);
        UpdateHealthSlider();

        if (IsDestroyed)
        {
            Debug.Log("The castle has been destroyed!", this);
        }
    }

    private void UpdateHealthSlider()
    {
        if (healthSlider != null)
        {
            healthSlider.value = (float)currentHealth / maxHealth;
        }
    }
}