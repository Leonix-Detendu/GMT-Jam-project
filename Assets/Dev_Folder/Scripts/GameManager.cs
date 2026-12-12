using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Manages match timer, goal progression, respawn thresholds, pause/game-over states,
/// and core scene references.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    [Header("Timer & Match State")]
    public float startingTime;
    public float addingTime;
    public bool isGameOver;
    public float RemainingTime => remainingTime;
    public bool gameIsPaused { get; private set; }
    public bool IsInputBlocked => isGameOver || gameIsPaused;

    [Header("Level & Islands")]
    public Vector3[] startingIslandsPos;
    public Vector3 startingPlayerPos;
    public GameObject[] goalPos;
    [SerializeField] private GameObject[] flyingIslands;
    [SerializeField] private float nextGoalMoveSpeed;
    [SerializeField] private float deathThresholdOffset;

    [HideInInspector] public int indexOfCurrentGoalPos;
    [HideInInspector] public float deathHeightThreshold;
    [HideInInspector] public bool isSettingUpNewGoal;

    [Header("Cameras & UI")]
    [SerializeField] private GameObject canva;
    [SerializeField] private CinemachineCamera baseCamera;
    [SerializeField] private CinemachineInputAxisController cameraInputController;

    private UIManager UImanager;
    private Rigidbody[] rbIslands;
    private IslandScript[] islandsScripts;

    private float remainingTime;
    private bool isTimerRunning;
    private bool shouldPlayGameOverSound = true;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;

        if (canva != null)
        {
            UImanager = canva.GetComponent<UIManager>();
        }

        if (baseCamera != null && cameraInputController == null)
        {
            cameraInputController = baseCamera.GetComponent<CinemachineInputAxisController>();
        }

        isGameOver = false;
        indexOfCurrentGoalPos = 0;
        remainingTime = startingTime;
        isTimerRunning = true;

        rbIslands = new Rigidbody[flyingIslands.Length];
        islandsScripts = new IslandScript[flyingIslands.Length];

        // Position islands at their initial coordinates and cache their components
        for (int i = 0; i < flyingIslands.Length; i++)
        {
            rbIslands[i] = flyingIslands[i].GetComponent<Rigidbody>();
            islandsScripts[i] = flyingIslands[i].GetComponent<IslandScript>();

            flyingIslands[i].transform.position = startingIslandsPos[i];
            if (islandsScripts[i] != null)
            {
                islandsScripts[i].SyncInitialPosition(startingIslandsPos[i]);
            }
        }

        if (goalPos.Length > 0 && flyingIslands.Length > 2)
        {
            goalPos[0].transform.position = flyingIslands[2].transform.position;
        }

        RecalculateDeathHeightThreshold();
    }

    #region Input System Callbacks

    public void OnPause(InputValue value)
    {
        if (isGameOver) return;

        if (value.isPressed)
        {
            if (!gameIsPaused)
            {
                PauseGame();
            }
            else
            {
                ResumeGame();
            }
        }
    }

    #endregion

    private void Update()
    {
        if (isTimerRunning)
        {
            remainingTime -= Time.deltaTime;
        }

        if (remainingTime < 0f)
        {
            LooseGame();
            if (shouldPlayGameOverSound)
            {
                AudioManager.instance.PlaySFX(AudioManager.instance.gameOverClip, 0.15f);
                shouldPlayGameOverSound = false;
            }
        }

        // Auto-pause if cursor lock is lost in builds/editor outside menus
        if (!isGameOver && Cursor.lockState == CursorLockMode.None && !gameIsPaused)
        {
            PauseGame();
        }
    }

    /// <summary>
    /// Rewards bonus time and launches the active goal island toward the next goal marker.
    /// </summary>
    public void MoveNewGoalIslandToNextPos()
    {
        AudioManager.instance.PlaySFX(AudioManager.instance.rewardClip);
        remainingTime += addingTime;

        foreach (IslandScript islandScript in islandsScripts)
        {
            if (islandScript != null && islandScript.isGoalIsland)
            {
                isSettingUpNewGoal = true;
                islandScript.isMoving = true;
                islandScript.isMovingTowardGoal = true;

                // Temporarily disable island colliders while transitioning to the next goal slot
                foreach (Collider col in islandScript.physicColliders)
                {
                    col.enabled = false;
                }
                islandScript.securityCollider.enabled = false;

                NextGoalPos(islandScript);
                break;
            }
        }
    }

    /// <summary>
    /// Updates the fall-respawn height threshold based on the lowest island in the scene.
    /// </summary>
    public void RecalculateDeathHeightThreshold()
    {
        float lowestIslandY = Mathf.Infinity;

        foreach (GameObject island in flyingIslands)
        {
            if (island.transform.position.y < lowestIslandY)
            {
                lowestIslandY = island.transform.position.y;
            }
        }

        deathHeightThreshold = lowestIslandY - deathThresholdOffset;
    }

    /// <summary>
    /// Respawns the player at the respawn point of the last island they stood on.
    /// </summary>
    public void Respawn(GameObject player)
    {
        Rigidbody playerRb = player.GetComponent<Rigidbody>();
        if (playerRb == null) return;

        foreach (IslandScript islandScript in islandsScripts)
        {
            if (islandScript != null && islandScript.lastIslandWherePWasStanding)
            {
                playerRb.MovePosition(islandScript.respawnPoint.transform.position);
                break;
            }
        }
    }

    /// <summary>
    /// Triggers the win state and displays the victory screen with remaining time.
    /// </summary>
    public void WinGame()
    {
        SetGameOver();
        UImanager.crosshair.SetActive(false);
        UImanager.ShowVictory(remainingTime);
    }

    /// <summary>
    /// Freezes gameplay, stops level music, and unlocks the cursor for end-of-match UI.
    /// </summary>
    public void SetGameOver()
    {
        if (isGameOver) return;

        AudioManager.instance.musicSource.Stop();
        isGameOver = true;
        isTimerRunning = false;

        if (cameraInputController != null)
        {
            cameraInputController.enabled = false;
        }

        if (baseCamera != null)
        {
            baseCamera.Priority = 20;
        }

        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    /// <summary>
    /// Pauses gameplay and opens the pause menu.
    /// </summary>
    public void PauseGame()
    {
        gameIsPaused = true;
        Time.timeScale = 0f;

        if (cameraInputController != null)
        {
            cameraInputController.enabled = false;
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        UImanager.pauseDisplay.SetActive(true);
        UImanager.crosshair.SetActive(false);
    }

    /// <summary>
    /// Resumes gameplay and restores locked cursor state.
    /// </summary>
    public void ResumeGame()
    {
        gameIsPaused = false;
        Time.timeScale = 1f;

        if (cameraInputController != null)
        {
            cameraInputController.enabled = true;
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        UImanager.pauseDisplay.SetActive(false);
        UImanager.crosshair.SetActive(true);
    }

    // Configures movement direction, distance, and speed for the next goal position
    private void NextGoalPos(IslandScript islandScript)
    {
        indexOfCurrentGoalPos++;
        Vector3 nextGoalPosition = goalPos[indexOfCurrentGoalPos].transform.position;

        islandScript.direction = (nextGoalPosition - islandScript.currentPos).normalized;
        islandScript.range = (nextGoalPosition - islandScript.currentPos).magnitude;
        islandScript.moveSpeed = nextGoalMoveSpeed;
    }

    // Displays the defeat screen after game-over state is applied
    private void LooseGame()
    {
        SetGameOver();
        UImanager.crosshair.SetActive(false);
        UImanager.victoryDisplay.SetActive(false);
        UImanager.defeatDisplay.SetActive(true);
    }
}