using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class WinManager : MonoBehaviour
{
    public static WinManager Instance { get; private set; }

    [Header("Win UI & Events")]
    [SerializeField] private GameObject winPanel;
    [SerializeField] private GameEventSO onPlayerWin;
    [SerializeField] private bool unlockCursorOnWin = true;

    private readonly HashSet<GuardHealth> activeGuards = new HashSet<GuardHealth>();
    private bool hasWon = false;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (winPanel != null)
        {
            winPanel.SetActive(false);
        }
    }

    public void RegisterGuard(GuardHealth guard)
    {
        if (!hasWon && guard != null)
        {
            activeGuards.Add(guard);
        }
    }

    public void UnregisterGuard(GuardHealth guard)
    {
        if (hasWon || guard == null) return;

        activeGuards.Remove(guard);

        if (activeGuards.Count == 0)
        {
            TriggerWin();
        }
    }

    private void TriggerWin()
    {
        hasWon = true;
        Debug.Log("[WinManager] All AI capsules defeated! You win!");

        if (winPanel != null)
        {
            winPanel.SetActive(true);
        }

        if (unlockCursorOnWin)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        ThirdPersonCamera cam = FindFirstObjectByType<ThirdPersonCamera>();
        if (cam != null)
        {
            cam.SetGameplayInputEnabled(false);
        }

        onPlayerWin?.Raise();
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}