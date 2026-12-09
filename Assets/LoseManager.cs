using UnityEngine;
using UnityEngine.SceneManagement;

public class LoseManager : MonoBehaviour
{
    public static LoseManager Instance { get; private set; }

    [Header("Health Sources (Assign One)")]
    [SerializeField] private FloatVariableSO playerHealthValue;
    [SerializeField] private float maxPlayerHealth = 100f;
    [SerializeField] private Health legacyPlayerHealthSO;
    [SerializeField] private GameEventSO onPlayerHealthChanged;

    [Header("Lose UI & Camera")]
    [SerializeField] private GameObject losePanel;
    [SerializeField] private GameEventSO onPlayerLose;
    [SerializeField] private bool unlockCursorOnLose = true;

    private bool hasLost = false;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (losePanel != null)
        {
            losePanel.SetActive(false);
        }
    }

    private void OnEnable()
    {
        if (onPlayerHealthChanged != null)
        {
            onPlayerHealthChanged.RegisterListener(CheckPlayerHealth);
        }
    }

    private void OnDisable()
    {
        if (onPlayerHealthChanged != null)
        {
            onPlayerHealthChanged.UnregisterListener(CheckPlayerHealth);
        }
    }

    private void Start()
    {
        CheckPlayerHealth();
    }

    private void Update()
    {
        // Fallback check in case legacyPlayerHealthSO is used without a GameEventSO
        if (!hasLost && legacyPlayerHealthSO != null)
        {
            CheckPlayerHealth();
        }
    }

    public void CheckPlayerHealth()
    {
        if (hasLost) return;

        if (playerHealthValue != null && playerHealthValue.value <= 0f)
        {
            TriggerLose();
        }
        else if (legacyPlayerHealthSO != null && legacyPlayerHealthSO.CurrentHealth <= 0f)
        {
            TriggerLose();
        }
    }

    private void TriggerLose()
    {
        hasLost = true;
        Debug.Log("[LoseManager] Player health reached 0! Game Over.");

        if (losePanel != null)
        {
            losePanel.SetActive(true);
        }

        if (unlockCursorOnLose)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        ThirdPersonCamera cam = FindFirstObjectByType<ThirdPersonCamera>();
        if (cam != null)
        {
            cam.SetGameplayInputEnabled(false);
        }

        onPlayerLose?.Raise();
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;

        if (playerHealthValue != null)
        {
            playerHealthValue.value = maxPlayerHealth;
            onPlayerHealthChanged?.Raise();
        }

        if (legacyPlayerHealthSO != null)
        {
            legacyPlayerHealthSO.ResetHealth();
        }

        if (losePanel != null)
        {
            losePanel.SetActive(false);
        }

        hasLost = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}