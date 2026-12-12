using UnityEngine;

/// <summary>
/// Controls floating island movement, rotation, and state transitions when the player lands on it.
/// </summary>
public class IslandScript : MonoBehaviour
{
    [Header("Island References")]
    public GameObject[] physicObjects;
    [HideInInspector] public Collider[] physicColliders;
    public Collider securityCollider;
    public GameObject respawnPoint;
    [SerializeField] private GameObject[] flyingIslands;
    [SerializeField] private GameObject lightColumn;

    [Header("Island State")]
    [SerializeField] private bool startingIsland;
    [SerializeField] private IslandScript sisterIslandScript;
    public bool isGoalIsland;
    [HideInInspector] public bool isMovingTowardGoal;
    [HideInInspector] public bool lastIslandWherePWasStanding;

    [Header("Movement Settings")]
    [SerializeField] private float baseMoveSpeed;
    [SerializeField] private float baseRange;
    [SerializeField] private float rotateSpeed;

    [HideInInspector] public float moveSpeed;
    [HideInInspector] public float range;
    [HideInInspector] public bool isMoving;
    [HideInInspector] public bool shouldMoveBack;
    [HideInInspector] public bool isControllable;
    [HideInInspector] public bool isBackable;
    [HideInInspector] public bool isRotatable;

    [HideInInspector] public Vector3 direction;
    [HideInInspector] public Vector3 currentPos;
    [HideInInspector] public Vector3 previousPos;
    [HideInInspector] public Vector3 targetPos;
    [HideInInspector] public Rigidbody rb;

    // Exposed velocity in m/s so the player can inherit platform momentum
    public Vector3 CurrentVelocity { get; private set; }

    private GameObject directionalArrows;

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        CurrentVelocity = Vector3.zero;

        directionalArrows = transform.Find("Directional Arrows").gameObject;
        securityCollider = transform.Find("Security Collider").GetComponent<BoxCollider>();

        moveSpeed = baseMoveSpeed;
        range = baseRange;

        isControllable = true;
        isRotatable = true;
        isBackable = false;

        // Link this island to the other movable non-goal island
        foreach (GameObject island in flyingIslands)
        {
            IslandScript islandScript = island.GetComponent<IslandScript>();
            if (islandScript != null && !islandScript.isGoalIsland && islandScript != this)
            {
                sisterIslandScript = islandScript;
                break;
            }
        }

        // Snap island to its initial level position defined in GameManager
        for (int i = 0; i < flyingIslands.Length; i++)
        {
            if (flyingIslands[i] == gameObject)
            {
                rb.MovePosition(GameManager.instance.startingIslandsPos[i]);
            }
        }

        if (isGoalIsland)
        {
            isControllable = false;
            sisterIslandScript = null;
            MakeDirArrowsDisappear();
        }

        if (startingIsland)
        {
            isControllable = false;
            lastIslandWherePWasStanding = true;
            MakeDirArrowsDisappear();
        }

        physicColliders = new Collider[physicObjects.Length];
        for (int i = 0; i < physicObjects.Length; i++)
        {
            physicColliders[i] = physicObjects[i].GetComponent<Collider>();
        }

        lightColumn.SetActive(isGoalIsland);
    }

    private void FixedUpdate()
    {
        if (shouldMoveBack)
        {
            isMoving = true;
            isBackable = false;
            direction = (previousPos - currentPos).normalized;
        }

        if (isMoving)
        {
            MovingToTargetPos();
        }
    }

    // Moves the island toward its target position using Rigidbody physics
    private void MovingToTargetPos()
    {
        isRotatable = false;
        MakeDirArrowsDisappear();

        targetPos = currentPos + direction * range;
        Vector3 nextPos = Vector3.MoveTowards(rb.position, targetPos, moveSpeed * Time.fixedDeltaTime);

        CurrentVelocity = (nextPos - rb.position) / Time.fixedDeltaTime;
        rb.MovePosition(nextPos);

        if ((nextPos - targetPos).sqrMagnitude <= 0.01f)
        {
            StopMoving();
        }
    }

    public void RotateIsland(float rotateInput)
    {
        Quaternion deltaRotation = Quaternion.Euler(0f, -rotateInput * rotateSpeed * Time.fixedDeltaTime, 0f);
        rb.MoveRotation(rb.rotation * deltaRotation);
    }

    // Transfers control to the sister island when the player lands on top of this island
    private void OnCollisionEnter(Collision collision)
    {
        if (!collision.gameObject.CompareTag("Player")) return;

        PlayerController playerController = collision.gameObject.GetComponent<PlayerController>();
        if (playerController != null && collision.GetContact(0).normal.y < -0.5f)
        {
            if (isGoalIsland)
            {
                if (GameManager.instance.indexOfCurrentGoalPos == GameManager.instance.goalPos.Length - 1)
                {
                    GameManager.instance.WinGame();
                    return;
                }
                NewGoalSetup();
            }

            lastIslandWherePWasStanding = true;
            sisterIslandScript.lastIslandWherePWasStanding = false;

            isControllable = false;
            sisterIslandScript.isControllable = true;

            MakeDirArrowsDisappear();
            sisterIslandScript.MakeDirArrowsReappear();

            currentPos = rb.position;
            previousPos = rb.position;
        }
    }

    public void MakeDirArrowsReappear() => directionalArrows.SetActive(true);
    public void MakeDirArrowsDisappear() => directionalArrows.SetActive(false);

    // Reassigns island roles when a goal is reached and triggers the next goal setup
    private void NewGoalSetup()
    {
        IslandScript jumpedFrom = null;
        IslandScript newGoal = null;
        lightColumn.SetActive(false);

        foreach (GameObject island in flyingIslands)
        {
            IslandScript script = island.GetComponent<IslandScript>();
            if (script == this) continue;

            if (script.lastIslandWherePWasStanding)
                jumpedFrom = script;
            else
                newGoal = script;
        }

        isGoalIsland = false;
        sisterIslandScript = jumpedFrom;

        jumpedFrom.sisterIslandScript = this;
        jumpedFrom.sisterIslandScript.lightColumn.SetActive(false);

        newGoal.isGoalIsland = true;
        newGoal.lightColumn.SetActive(true);
        newGoal.isControllable = false;
        newGoal.lastIslandWherePWasStanding = false;
        newGoal.sisterIslandScript = null;
        newGoal.MakeDirArrowsDisappear();

        GameManager.instance.MoveNewGoalIslandToNextPos();
    }

    public void SyncInitialPosition(Vector3 startPos)
    {
        currentPos = startPos;
        previousPos = startPos;
        targetPos = startPos;
        CurrentVelocity = Vector3.zero;
    }

    // Resets movement flags and re-enables colliders once the destination is reached
    public void StopMoving()
    {
        currentPos = rb.position;
        CurrentVelocity = Vector3.zero;

        isMoving = false;
        shouldMoveBack = false;
        isRotatable = true;

        if (isControllable)
        {
            MakeDirArrowsReappear();
        }

        isMovingTowardGoal = false;
        GameManager.instance.isSettingUpNewGoal = false;

        moveSpeed = baseMoveSpeed;
        range = baseRange;
        GameManager.instance.RecalculateDeathHeightThreshold();

        foreach (Collider col in physicColliders)
        {
            col.enabled = true;
        }

        securityCollider.enabled = true;
    }
}