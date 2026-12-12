using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Manages main menu navigation, HUD timer updates, pause/end screens,
/// and scene transitions.
/// </summary>
public class UIManager : MonoBehaviour
{
    [Header("Main Menu")]
    [SerializeField] private GameObject mainMenuPage1;
    [SerializeField] private GameObject mainMenuPage2;

    [Header("Timer UI")]
    [SerializeField] private TextMeshProUGUI hudTimerText;
    [SerializeField] private TextMeshProUGUI victoryTimeText;

    [Header("Gameplay HUD & Menus")]
    public GameObject pauseDisplay;
    public GameObject crosshair;
    public GameObject victoryDisplay;
    public GameObject defeatDisplay;

    private int lastDisplayedSeconds = -1;

    private void Awake()
    {
        // Guard against null references in gameplay scenes where main menu pages are absent
        if (mainMenuPage1 != null) mainMenuPage1.SetActive(true);
        if (mainMenuPage2 != null) mainMenuPage2.SetActive(false);
    }

    private void Update()
    {
        if (GameManager.instance == null || hudTimerText == null) return;

        int seconds = Mathf.CeilToInt(Mathf.Max(0f, GameManager.instance.RemainingTime));

        // Only update the text component when the displayed second changes
        if (seconds != lastDisplayedSeconds)
        {
            lastDisplayedSeconds = seconds;
            hudTimerText.text = seconds + "s";
        }
    }

    /// <summary>
    /// Displays the victory screen along with the formatted remaining time.
    /// </summary>
    public void ShowVictory(float timeLeft)
    {
        if (victoryDisplay != null)
        {
            victoryDisplay.SetActive(true);
        }

        if (victoryTimeText != null)
        {
            int seconds = Mathf.CeilToInt(Mathf.Max(0f, timeLeft));
            victoryTimeText.text = "You made it with " + seconds + "s left, can you do it faster next time ?";
        }
    }

    /// <summary>
    /// Switches to the first main menu page.
    /// </summary>
    public void DisplayPage1()
    {
        SetMainMenuPages(true);
    }

    /// <summary>
    /// Switches to the second main menu page.
    /// </summary>
    public void DisplayPage2()
    {
        SetMainMenuPages(false);
    }

    /// <summary>
    /// Quits the application or stops play mode inside the Unity Editor.
    /// </summary>
    public void ExitGame()
    {
        PlayUISound();
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    /// <summary>
    /// Loads the main gameplay scene and resets time scale.
    /// </summary>
    public void LaunchGame()
    {
        PlayUISound();
        Time.timeScale = 1f;
        SceneManager.LoadScene(1);
    }

    /// <summary>
    /// Returns to the main menu scene and resets time scale.
    /// </summary>
    public void ReturnToMainMenu()
    {
        PlayUISound();
        Time.timeScale = 1f;
        SceneManager.LoadScene(0);
    }

    /// <summary>
    /// Resumes gameplay from the pause menu and restores the crosshair.
    /// </summary>
    public void ResumeGame()
    {
        if (GameManager.instance == null) return;

        PlayUISound();
        GameManager.instance.ResumeGame();

        if (pauseDisplay != null) pauseDisplay.SetActive(false);
        if (crosshair != null) crosshair.SetActive(true);
    }

    private void SetMainMenuPages(bool showPage1)
    {
        PlayUISound();

        if (mainMenuPage1 != null) mainMenuPage1.SetActive(showPage1);
        if (mainMenuPage2 != null) mainMenuPage2.SetActive(!showPage1);
    }

    private void PlayUISound()
    {
        if (AudioManager.instance != null)
        {
            AudioManager.instance.PlaySFX(AudioManager.instance.UISound);
        }
    }
}