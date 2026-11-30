using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class UIManager : MonoBehaviour
{
    [SerializeField] private GameObject mainMenuPage1;
    [SerializeField] private GameObject mainMenuPage2;

    [Header("Timer UI")]
    [SerializeField] private TextMeshProUGUI hudTimerText;
    [SerializeField] private TextMeshProUGUI victoryTimeText;

    public GameObject pauseDisplay;
    public GameObject crosshair;
    public GameObject victoryDisplay;
    public GameObject defeatDisplay;

    private void Awake()
    {
        // Évite une NullReferenceException dans la scène de jeu où les pages du menu principal n'existent pas
        if (mainMenuPage1 != null) mainMenuPage1.SetActive(true);
        if (mainMenuPage2 != null) mainMenuPage2.SetActive(false);
    }

    private void Update()
    {
        if (GameManager.instance != null && hudTimerText != null)
        {
            int seconds = Mathf.CeilToInt(Mathf.Max(0f, GameManager.instance.RemainingTime));
            hudTimerText.text = seconds + "s";
        }
    }

    public void ShowVictory(float timeLeft)
    {
        victoryDisplay.SetActive(true);
        if (victoryTimeText != null)
        {
            int seconds = Mathf.CeilToInt(Mathf.Max(0f, timeLeft));
            victoryTimeText.text = "You made it with " + seconds + "s left, can you do it faster next time ?";
        }
    }

    public void DisplayPage1()
    {
        AudioManager.instance.PlaySFX(AudioManager.instance.UISound);
        mainMenuPage1.SetActive(true);
        mainMenuPage2.SetActive(false);
    }

    public void DisplayPage2()
    {
        AudioManager.instance.PlaySFX(AudioManager.instance.UISound);
        mainMenuPage1.SetActive(false);
        mainMenuPage2.SetActive(true);
    }

    public void ExitGame()
    {
        AudioManager.instance.PlaySFX(AudioManager.instance.UISound);
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    public void LaunchGame()
    {
        AudioManager.instance.PlaySFX(AudioManager.instance.UISound);
        SceneManager.LoadScene(1);
        Time.timeScale = 1f;
    }

    public void ReturnToMainMenu()
    {
        AudioManager.instance.PlaySFX(AudioManager.instance.UISound);
        SceneManager.LoadScene(0);
        Time.timeScale = 1f;
    }

    public void ResumeGame()
    {
        if (GameManager.instance != null)
        {
            AudioManager.instance.PlaySFX(AudioManager.instance.UISound);
            GameManager.instance.ResumeGame();
            pauseDisplay.SetActive(false);
            crosshair.SetActive(true);
        }
    }
}
