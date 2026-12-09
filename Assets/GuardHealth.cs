using UnityEngine;

public class GuardHealth : MonoBehaviour
{
    [SerializeField] private float maxHealth = 50f;
    private float currentHealth;
    private bool isDead = false;

    private void Awake()
    {
        currentHealth = maxHealth;
    }

    private void Start()
    {
        if (WinManager.Instance != null)
        {
            WinManager.Instance.RegisterGuard(this);
        }
    }

    public void TakeDamage(float amount)
    {
        if (isDead) return;

        currentHealth -= amount;

        HitFlashController flash = GetComponent<HitFlashController>();
        if (flash != null)
        {
            flash.TriggerFlash();
        }

        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    private void Die()
    {
        if (isDead) return;
        isDead = true;

        if (WinManager.Instance != null)
        {
            WinManager.Instance.UnregisterGuard(this);
        }

        gameObject.SetActive(false); // Or Destroy(gameObject);
    }
}