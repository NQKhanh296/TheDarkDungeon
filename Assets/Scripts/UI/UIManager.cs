using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class UIManager : MonoBehaviour
{
    [SerializeField] private GameObject winMenu;
    [SerializeField] private GameObject loseMenu;
    [SerializeField] private GameObject pauseMenu;
    [SerializeField] private GameObject pauseButton;
    [SerializeField] private Canvas rootCanvas;
    private PlayerController playerController;
    private PlayerInteractor playerInteractor;

    private void Awake()
    {
        CacheRootCanvas();

        // Safe: don't assume references are set in Inspector
        if (pauseMenu != null) pauseMenu.SetActive(false);
        if (pauseButton != null) pauseButton.SetActive(true);
        if (winMenu != null) winMenu.SetActive(false);
        if (loseMenu != null) loseMenu.SetActive(false);
    }

    private void Start()
    {
        // Player spawns after dungeon generation, so we must wait
        StartCoroutine(WaitForPlayer());
    }

    private IEnumerator WaitForPlayer()
    {
        while (playerController == null || playerInteractor == null)
        {
            playerController = FindFirstObjectByType<PlayerController>();
            playerInteractor = FindFirstObjectByType<PlayerInteractor>();
            yield return null; // wait 1 frame
        }

        // Optional: if game already paused for some reason, ensure input state matches
        if (Time.timeScale == 0f)
        {
            SafeDisablePlayer();
        }
    }

    public void PauseGame()
    {
        if (Time.timeScale == 0f) return;

        Time.timeScale = 0f;

        if (pauseMenu != null) pauseMenu.SetActive(true);
        if (pauseButton != null) pauseButton.SetActive(false);

        SafeDisablePlayer();
    }

    public void ResumeGame()
    {
        Time.timeScale = 1f;

        if (pauseMenu != null) pauseMenu.SetActive(false);
        if (pauseButton != null) pauseButton.SetActive(true);

        SafeEnablePlayer();
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void BackToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }

    public void ShowLoseMenu()
    {
        ShowExclusiveCanvasMenu(loseMenu);

        Time.timeScale = 0f;
        SafeDisablePlayer();
    }

    public void ShowWinMenu()
    {
        ShowExclusiveCanvasMenu(winMenu);

        Time.timeScale = 0f;
        SafeDisablePlayer();
    }

    private void CacheRootCanvas()
    {
        if (rootCanvas != null)
        {
            return;
        }

        rootCanvas = FindCanvasFromMenu(winMenu)
            ?? FindCanvasFromMenu(loseMenu)
            ?? FindCanvasFromMenu(pauseMenu)
            ?? FindCanvasFromMenu(pauseButton);
    }

    private Canvas FindCanvasFromMenu(GameObject menu)
    {
        if (menu == null)
        {
            return null;
        }

        return menu.GetComponentInParent<Canvas>();
    }

    private void ShowExclusiveCanvasMenu(GameObject targetMenu)
    {
        if (targetMenu == null)
        {
            return;
        }

        CacheRootCanvas();

        Transform canvasRoot = rootCanvas != null ? rootCanvas.transform : targetMenu.transform.parent;
        if (canvasRoot == null)
        {
            targetMenu.SetActive(true);

            return;
        }

        foreach (Transform child in canvasRoot)
        {
            child.gameObject.SetActive(child.gameObject == targetMenu);
        }

        targetMenu.SetActive(true);
    }

    private void SafeDisablePlayer()
    {
        // If player hasn't spawned yet, just do nothing (no crash)
        if (playerController != null) playerController.DisableInput();

        if (playerInteractor != null)
        {
            playerInteractor.HideInteractionText();
            playerInteractor.DisableInput();
        }
    }

    private void SafeEnablePlayer()
    {
        if (playerController != null) playerController.EnableInput();

        if (playerInteractor != null)
        {
            playerInteractor.ShowInteractionText();
            playerInteractor.EnableInput();
        }
    }
}
