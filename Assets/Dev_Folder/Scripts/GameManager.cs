using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Cinemachine;

public class GameManager : MonoBehaviour
{
    public float RemainingTime => remainingTime;

    public float startingTime;
    private float remainingTime;
    public float addingTime;
    private bool isTimerRunning;
    public bool isGameOver;

    [SerializeField] private GameObject canva;
    private UIManager UImanager;

    [HideInInspector] public static GameManager instance;

    public Vector3[] startingIslandsPos;
    public Vector3 startingPlayerPos;

    public GameObject[] goalPos;
    [HideInInspector] public int indexOfCurrentGoalPos;

    [SerializeField] private float nextGoalMoveSpeed;

    [SerializeField] private GameObject[] flyingIslands;
    private Rigidbody[] rbIslands;

    [HideInInspector] public float deathHeightThreshold;
    [SerializeField] private float deathThresholdOffset;

    public bool gameIsPaused { get; private set; }
    public bool IsInputBlocked => isGameOver || gameIsPaused;

    [HideInInspector] public bool isSettingUpNewGoal;

    [SerializeField] private CinemachineCamera baseCamera;
    [SerializeField] private CinemachineInputAxisController cameraInputController;

    private bool shouldPlayGameOverSound = true;

    private void Awake()
    {
        UImanager = canva.GetComponent<UIManager>();

        isGameOver = false;

        cameraInputController = baseCamera.GetComponent<CinemachineInputAxisController>();

        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;

        rbIslands = new Rigidbody[flyingIslands.Length];

        for ( int i = 0; i < flyingIslands.Length; i++)
        {
            rbIslands[i] = flyingIslands[i].GetComponent<Rigidbody>();
            flyingIslands[i].transform.position = startingIslandsPos[i];
            flyingIslands[i].GetComponent<IslandScript>().SyncInitialPosition(startingIslandsPos[i]);
        }

        goalPos[0].transform.position = flyingIslands[2].transform.position;

        RecalculateDeathHeightThreshold();

        indexOfCurrentGoalPos = 0;

        remainingTime = startingTime;

        isTimerRunning = true;
    }


    private void Update()
    {
        if (isTimerRunning) remainingTime -= Time.deltaTime;

        if (remainingTime < 0)
        {
            LooseGame();
            if (shouldPlayGameOverSound)
            {
                AudioManager.instance.PlaySFX(AudioManager.instance.gameOverClip, 0.15f);
                shouldPlayGameOverSound = false;
            }

        }

        if (!isGameOver && (Cursor.lockState == CursorLockMode.None && !gameIsPaused))
        {
            PauseGame();
        }
    }

    public void MoveNewGoalIslandToNextPos()
    {
        AudioManager.instance.PlaySFX(AudioManager.instance.rewardClip);

        remainingTime += addingTime;

        foreach (GameObject island in flyingIslands)
        {
            IslandScript islandScript = island.GetComponent<IslandScript>();

            if (islandScript.isGoalIsland)
            {
                isSettingUpNewGoal = true;
                islandScript.isMoving = true;
                islandScript.isMovingTowardGoal = true;

                foreach (Collider collider in islandScript.physicColliders)
                {
                    collider.enabled = false;
                }

                islandScript.securityCollider.enabled = false;

                NextGoalPos(islandScript);

                break;
            }
        }
    }

    public void RecalculateDeathHeightThreshold()
    {
        float leastHighIslandValue = Mathf.Infinity;
        foreach (GameObject island in flyingIslands)
        {
            if (island.transform.position.y < leastHighIslandValue)
            {
                leastHighIslandValue = island.transform.position.y;
            }
        }

        deathHeightThreshold = leastHighIslandValue - deathThresholdOffset;
    }

    public void Respawn(GameObject player)
    {
        Rigidbody playerRb = player.GetComponent<Rigidbody>();

        foreach (GameObject island in flyingIslands)
        {
            IslandScript islandScript = island.GetComponent<IslandScript>();
            
            if (islandScript.lastIslandWherePWasStanding)
            {
                if (playerRb != null)
                {
                    playerRb.MovePosition(islandScript.respawnPoint.transform.position);
                }
            }
        }

    }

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

    private void NextGoalPos(IslandScript islandScript)
    {
        indexOfCurrentGoalPos++;
        
        Vector3 nextGoalPos = goalPos[indexOfCurrentGoalPos].transform.position;

        islandScript.direction = (nextGoalPos - islandScript.currentPos).normalized;
        islandScript.range = (nextGoalPos - islandScript.currentPos).magnitude;
        islandScript.moveSpeed = nextGoalMoveSpeed;

    }

    private void LooseGame()
    {
        SetGameOver();
        UImanager.crosshair.SetActive(false);
        UImanager.victoryDisplay.SetActive(false);
        UImanager.defeatDisplay.SetActive(true);
    }

    public void WinGame()
    {
        SetGameOver();
        UImanager.crosshair.SetActive(false);
        UImanager.ShowVictory(remainingTime);
    }

    public void SetGameOver()
    {
        AudioManager.instance.musicSource.Stop();
        if (isGameOver) return;
        isGameOver = true;
        isTimerRunning = false;

        cameraInputController.enabled = false;

        if (baseCamera != null) baseCamera.Priority = 20;

        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void PauseGame()
    {
        gameIsPaused = true;
        Time.timeScale = 0f;

        if (cameraInputController != null) cameraInputController.enabled = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        UImanager.pauseDisplay.SetActive(true);
        UImanager.crosshair.SetActive(false);
    }

    public void ResumeGame()
    {
        gameIsPaused = false;
        Time.timeScale = 1f;

        if (cameraInputController != null) cameraInputController.enabled = true;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        UImanager.pauseDisplay.SetActive(false);
        UImanager.crosshair.SetActive(true);
    }
}
