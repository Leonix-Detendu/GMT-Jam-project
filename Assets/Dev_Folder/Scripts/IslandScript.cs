using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using TMPro;
using UnityEngine;

public class IslandScript : MonoBehaviour
{
    public GameObject[] physicObjects;
    [HideInInspector] public Collider[] physicColliders;

    public Collider securityCollider;

    private GameObject directionalArrows;
    [HideInInspector] public bool isMoving;
    [HideInInspector] public bool shouldMoveBack;

    [SerializeField] private GameObject[] flyingIslands;

    [SerializeField] private bool startingIsland;

    [SerializeField] private IslandScript sisterIslandScript;

    public bool isGoalIsland;
    [HideInInspector] public bool isMovingTowardGoal;

    [HideInInspector] public bool lastIslandWherePWasStanding;

    [HideInInspector] public Vector3 direction;

    [HideInInspector] public Vector3 currentPos;
    [HideInInspector] public Vector3 previousPos;
    [HideInInspector] public Vector3 targetPos;
    private Vector3 currentFramePos;
    private Vector3 nextFramePos;
    [HideInInspector] public Vector3 movement;

    [SerializeField] private float baseMoveSpeed;
    [HideInInspector] public float moveSpeed;

    [SerializeField] private float baseRange;
    [HideInInspector] public float range;

    [SerializeField] private float rotateSpeed;

    [HideInInspector] public bool isControllable;
    [HideInInspector] public bool isBackable;
    [HideInInspector] public bool isRotatable;

    public GameObject respawnPoint;

    [HideInInspector] public Rigidbody rb;

    [SerializeField] private GameObject lightColumn;

    private void Start()
    {
        rb = GetComponent<Rigidbody>();

        currentFramePos = rb.position;
        nextFramePos = rb.position;
        movement = Vector3.zero;

        Transform directionalArrowsTransform = transform.Find("Directional Arrows");
        
        directionalArrows = directionalArrowsTransform.gameObject;

        moveSpeed = baseMoveSpeed;

        range = baseRange;

        isControllable = true;

        isRotatable = true;

        isBackable = false;

        foreach(GameObject island in flyingIslands)
        {
            IslandScript islandScript = island.GetComponent<IslandScript>();
            if (islandScript != null)
            {
                if (!islandScript.isGoalIsland && islandScript != this)
                {
                    sisterIslandScript = islandScript;
                    break;
                }
            }
        }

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
            MakeDirArrowsDisappear();
            isControllable = false;
            lastIslandWherePWasStanding = true;
        }

        securityCollider = transform.Find("Security Collider").GetComponent<BoxCollider>();

        physicColliders = new Collider[physicObjects.Length];
        for ( int i = 0; i < physicObjects.Length; i++)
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

    private void MovingToTargetPos()
    {
        isRotatable = false;
        targetPos = currentPos + direction * range;
        rb.MovePosition(Vector3.MoveTowards(rb.position, targetPos, moveSpeed * Time.fixedDeltaTime));
        MakeDirArrowsDisappear();

        nextFramePos = direction * moveSpeed * Time.fixedDeltaTime;
        movement = (nextFramePos - currentFramePos) / Time.fixedDeltaTime;
        currentFramePos = nextFramePos;

        if ((rb.position - targetPos).sqrMagnitude <= 0.01f)
        {
            StopMoving();
        }
    }

    public void RotateIsland(float rotateInput)
    {
        Quaternion deltaRotation = Quaternion.Euler(0f, - rotateInput * rotateSpeed * Time.fixedDeltaTime, 0f);
        rb.MoveRotation(rb.rotation * deltaRotation);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            PlayerController playerControllerScript = collision.gameObject.GetComponent<PlayerController>();

            if (playerControllerScript != null  && collision.GetContact(0).normal.y < -0.5f)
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
    }

    public void MakeDirArrowsReappear()
    {
        directionalArrows.SetActive(true);
    }

    public void MakeDirArrowsDisappear()
    {
        directionalArrows.SetActive(false);
    }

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
    }

    public void StopMoving()
    {
        currentPos = rb.position;
        currentFramePos = rb.position;
        nextFramePos = rb.position;
        movement = Vector3.zero;

        isMoving = false;

        if (isControllable)
        {
            MakeDirArrowsReappear();
        }

        shouldMoveBack = false;
        isRotatable = true;

        isMovingTowardGoal = false;
        GameManager.instance.isSettingUpNewGoal = false;

        moveSpeed = baseMoveSpeed;
        range = baseRange;
        GameManager.instance.RecalculateDeathHeightThreshold();

        foreach(Collider collider in physicColliders)
        {
            collider.enabled = true;
        }

        securityCollider.enabled = true;
    }
}
