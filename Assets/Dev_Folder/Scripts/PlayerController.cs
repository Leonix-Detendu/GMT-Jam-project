using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Cinemachine;
using System.Runtime.CompilerServices;
using Unity.VisualScripting;

public class PlayerController : MonoBehaviour
{
    [SerializeField] private float gravity;

    private Vector2 moveInput;
    private bool isMovingDiagonaly;
    private bool wasMovingDiagonaly;
    [SerializeField] private float diagonalReleaseBuffer;
    private float movingStraightDelay;

    [SerializeField] private float targetMoveSpeed;
    [SerializeField] private float groundAccelFactor;
    [SerializeField] private float airAccelFactor;

    [SerializeField] private float jumpForce;
    private bool hasJumped;
    private bool isJumping;

    [SerializeField] private float rotationSpeed;

    [HideInInspector] public bool isGrounded;
    private bool forceFalseGrounded;
    private bool wasGrounded;
    private Vector3 initGroundCheckLocalPos;
    private CapsuleCollider capsuleCollider;
    [SerializeField] private float groundCheckRadius;
    private Transform groundCheck;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private float margeAngleForGrounded;

    private bool startLoadingTakeOff;
    [SerializeField] private float freezePlayerDelay;
    [HideInInspector] public bool isLoadingTakeOff;
    [SerializeField] private float takeOffChargeRate;
    [SerializeField] private float loadingTakeOffDelay;
    
    private float holdingTime = 0f;
    [HideInInspector] public bool isFlying;

    [SerializeField] private float initFlightDuration;
    private float flightDuration;
    [SerializeField] private float flightDurationIncreaseRate;
    [SerializeField] private float maxFlightDuration;
    public float minFlyingAngle;
    public float maxFlyingAngle;

    private Vector3 flightDirection;

    [SerializeField] private float flightSpeed;

    [HideInInspector] public bool isGliding;
    [SerializeField] private float glidingAccelFactor;
    public float glidingFallSpeed;

    private CinemachineInputAxisController standartCamInputController;
    private CinemachineOrbitalFollow standartOrbitCam;

    private IslandController islandControllerScript;

    private Camera mainCamera;

    private Rigidbody rb;

    private BowAndAimController aimControllerScript;

    [SerializeField] private GameObject[] islands;
    private IslandScript[] islandsScripts;

    private IslandScript currentIslandScript;
    private Vector3 currentIslandSpeed;

    public Animator animator;

    private bool shouldPlayMaxLoadSFX = true;
    private bool shouldPlayWalkingSFX = true;
    private bool shouldPlayFlyingSFX = true;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;

        groundCheck = transform.Find("GroundCheck");
        mainCamera = Camera.main;
        flightDuration = initFlightDuration;

        rb.MovePosition(GameManager.instance.startingPlayerPos);

        aimControllerScript = GetComponent<BowAndAimController>();
        Cursor.lockState = CursorLockMode.Locked;
        islandControllerScript = GetComponent<IslandController>();

        islandsScripts = new IslandScript[islands.Length];
        for (int i = 0; i < islands.Length; i++)
        {
            islandsScripts[i] = islands[i].GetComponent<IslandScript>();
        }

        standartCamInputController = aimControllerScript.standartCamera.GetComponent<CinemachineInputAxisController>();
        standartOrbitCam = aimControllerScript.standartCamera.GetComponent<CinemachineOrbitalFollow>();

        groundCheck = transform.Find("GroundCheck");
        initGroundCheckLocalPos = groundCheck.localPosition;
        capsuleCollider = GetComponent<CapsuleCollider>();

        animator = transform.Find("Character Model").GetComponent<Animator>();
    }

    public void OnMove(InputValue value)
    {
        if (GameManager.instance != null && GameManager.instance.IsInputBlocked)
            return;

        if (!GameManager.instance.isSettingUpNewGoal) moveInput = value.Get<Vector2>();
    }

    public void OnSpace(InputValue value)
    {
        if (GameManager.instance != null && GameManager.instance.IsInputBlocked)
            return;

        if (!islandControllerScript.isFocusingIsland && !GameManager.instance.isSettingUpNewGoal)
        {

            if (value.isPressed && !aimControllerScript.isAiming)
            {
                if (isGrounded && !isFlying)
                {
                    startLoadingTakeOff = true;
                }
            }

            else
            {
                if (startLoadingTakeOff && isGrounded) JumpOrTakeOff();
                startLoadingTakeOff = false;
                isLoadingTakeOff = false;
                holdingTime = 0f;
            }
        }
    }

    public void OnGlide(InputValue value)
    {
        if (GameManager.instance != null && GameManager.instance.IsInputBlocked)
            return;

        if (value.isPressed && !isGrounded && !GameManager.instance.isSettingUpNewGoal)
        {
            isGliding = true;
        }
        else
        {
            isGliding = false;
        }

    }

    private void Update()
    {
        if (GameManager.instance != null && GameManager.instance.IsInputBlocked)
            return;
        Animation();
    }

    private void FixedUpdate()
    {
        if (GameManager.instance != null && GameManager.instance.IsInputBlocked)
            return;

        if (GameManager.instance.isSettingUpNewGoal)
        {

            rb.linearVelocity = Vector3.zero;
            moveInput = Vector2.zero;
            startLoadingTakeOff = false;
            isLoadingTakeOff = false;
            isGliding = false;
            isJumping = false;
            holdingTime = 0f;

            aimControllerScript.aimCamera.Priority = 5;
            aimControllerScript.flyingCamera.Priority = 5;

            if (standartCamInputController != null) standartCamInputController.enabled = false;

            foreach (IslandScript islandScript in islandsScripts)
            {
                if (islandScript != null && islandScript.isMovingTowardGoal)
                {
                    Vector3 dirToIsland = islandScript.transform.position - transform.position;
                    Vector3 flatDir = new Vector3(dirToIsland.x, 0f, dirToIsland.z);

                    if (flatDir.sqrMagnitude > 0.001f && standartOrbitCam != null)
                    {
                        float targetYaw = Quaternion.LookRotation(flatDir).eulerAngles.y;

                        standartOrbitCam.HorizontalAxis.Value = Mathf.LerpAngle(standartOrbitCam.HorizontalAxis.Value, targetYaw, 5f * Time.fixedDeltaTime);

                        float rawPitch = -Mathf.Atan2(dirToIsland.y, flatDir.magnitude) * Mathf.Rad2Deg;
                        float targetPitch = Mathf.Clamp(rawPitch, standartOrbitCam.VerticalAxis.Range.x, standartOrbitCam.VerticalAxis.Range.y);

                        standartOrbitCam.VerticalAxis.Value = Mathf.Lerp(standartOrbitCam.VerticalAxis.Value, targetPitch, 5f * Time.fixedDeltaTime);
                    }
                    break;
                }
            }

            return;
        }

        else if (standartCamInputController != null && !standartCamInputController.enabled)
        {
            standartCamInputController.enabled = true;
        }

        groundCheck.localPosition = (isGliding || isFlying) ? new Vector3(0f, 0f, capsuleCollider.radius) : initGroundCheckLocalPos;

        isGrounded = Physics.CheckSphere(groundCheck.position, groundCheckRadius, groundLayer, QueryTriggerInteraction.Ignore);

        if (forceFalseGrounded) isGrounded = false;

        Vector3 moveDirection = MoveDirectionCalculation();

        if ((startLoadingTakeOff || isLoadingTakeOff) && isGrounded)
        {
            LoadingTakeOff();
        }

        if (isLoadingTakeOff)
        {
            rb.linearVelocity = Vector3.zero;
            aimControllerScript.Aiming();
        }

        else if (isFlying)
        {
            FlyingMovements();
        }

        else if (!startLoadingTakeOff)
        {
            if (!isGrounded)
            {
                if (isGliding)
                {
                    Gliding(moveDirection);
                }
                else
                {
                    UprightRotation(false);
                }
            }
            else if (isGliding)
            {
                isGliding = false;
                UprightRotation(true);
            }

            if (!islandControllerScript.isFocusingIsland)
            {
                BasicMovements(moveDirection);
            }
            else
            {
                rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
            }
        }

        IfMovingDiagonaly();

        if (rb.position.y <= GameManager.instance.deathHeightThreshold)
        {
            GameManager.instance.Respawn(gameObject);
        }

        rb.AddForce(gravity * Vector3.down, ForceMode.Acceleration);

        if (hasJumped = rb.linearVelocity.y > 0f)
        {
            isJumping = true;
            hasJumped = false;
        }

        if (isJumping && rb.linearVelocity.y <= 0f)
        {
            isJumping = false;
            forceFalseGrounded = false;
        }

        if (isGrounded && aimControllerScript.isChargingBow)
        {
            rb.linearVelocity = Vector3.zero;
        }
        if (isGrounded && !wasGrounded)
        {
            AudioManager.instance.PlaySFXSegment(AudioManager.instance.jumpClip, 0.8f, 1.4f); 
        }
        wasGrounded = isGrounded;
    }

    private void JumpOrTakeOff()
    {
        if (isLoadingTakeOff)
        {
            forceFalseGrounded = true;

            Vector3 camForward = mainCamera.transform.forward;

            if (camForward.y < Mathf.Sin(minFlyingAngle * Mathf.Deg2Rad))
            {
                camForward.y = Mathf.Sin(minFlyingAngle * Mathf.Deg2Rad);
            }

            if (camForward.y > Mathf.Sin(maxFlyingAngle * Mathf.Deg2Rad))
            {
                camForward.y = Mathf.Sin(maxFlyingAngle * Mathf.Deg2Rad);
            }

            flightDirection = camForward.normalized;
            StartCoroutine(FlyingRoutine());
            AudioManager.instance.PlaySFXSegment(AudioManager.instance.takeOffClip, 0f, 0.7f);
        }

        else
        {
            rb.AddForce(jumpForce * Vector3.up, ForceMode.Impulse);
            hasJumped = true;
            AudioManager.instance.PlaySFXSegment(AudioManager.instance.jumpClip, 0f, 0.45f);
            forceFalseGrounded = true;
        }

        shouldPlayMaxLoadSFX = true;
    }

    private void LoadingTakeOff()
    {
        holdingTime += Time.fixedDeltaTime;

        if (holdingTime >= freezePlayerDelay && holdingTime < loadingTakeOffDelay)
        {
            rb.linearVelocity = Vector3.zero;
        }

        if (holdingTime >= loadingTakeOffDelay)
        {
            if (!isLoadingTakeOff)
            {
                animator.SetTrigger("LoadingTakeOff");
                AudioManager.instance.PlaySFX(AudioManager.instance.startTakeOffClip);
                isLoadingTakeOff = true;
            }

            isLoadingTakeOff = true;
            flightDuration = Mathf.Min(flightDuration + flightDurationIncreaseRate * Time.fixedDeltaTime, maxFlightDuration);
            if (flightDuration >= maxFlightDuration && shouldPlayMaxLoadSFX)
            {
                AudioManager.instance.PlaySFXSegment(AudioManager.instance.fullChargedClip, 0.3f, AudioManager.instance.fullChargedClip.length);
                shouldPlayMaxLoadSFX = false;
            }
        }
    }

    IEnumerator FlyingRoutine()
    {
        isFlying = true;

        aimControllerScript.currentSwitchingCamRoutine = StartCoroutine(aimControllerScript.SwitchingCamRoutine(true));

        aimControllerScript.flyingCamera.Priority = 15;

        Quaternion startRot = Quaternion.LookRotation(flightDirection) * Quaternion.Euler(90f, 0f, 0f);
        rb.MoveRotation(startRot);

        float elapsedTime = 0f;

        while (elapsedTime < flightDuration)
        {
            elapsedTime += Time.deltaTime;

            if (elapsedTime > 0.2f && isGrounded)
            {
                break;
            }

            yield return null;
        }

        Vector3 flatLandingDir = new Vector3(flightDirection.x, 0f, flightDirection.z);

        if (flatLandingDir.sqrMagnitude < 0.001f)
        {
            flatLandingDir = Vector3.ProjectOnPlane(transform.up, Vector3.up);
        }

        flatLandingDir.Normalize();

        Quaternion landingRot = Quaternion.LookRotation(flatLandingDir);
        rb.MoveRotation(landingRot);

        CinemachineOrbitalFollow orbitCam = aimControllerScript.standartCamera.GetComponent<CinemachineOrbitalFollow>();
        orbitCam.HorizontalAxis.Value = landingRot.eulerAngles.y;
        aimControllerScript.standartCamera.PreviousStateIsValid = false;

        isFlying = false;
        flightDuration = initFlightDuration;
        aimControllerScript.flyingCamera.Priority = 5;
        forceFalseGrounded = false;
    }

    private Vector3 MoveDirectionCalculation()
    {
        Vector3 camForward = mainCamera.transform.forward;
        Vector3 camRight = mainCamera.transform.right;

        camForward.y = 0f;
        camRight.y = 0f;

        camForward.Normalize();
        camRight.Normalize();

        Vector3 moveDirection = ((camForward * moveInput.y) + (camRight * moveInput.x)).normalized;

        return moveDirection;
    }

    private void BasicMovements(Vector3 moveDirection)
    {
        Vector3 targetVelocity = moveDirection * targetMoveSpeed;

        Vector3 currentHorizontalPlayerVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);

        float accelFactor = isGrounded ? groundAccelFactor : (isGliding ? glidingAccelFactor : airAccelFactor);
        Vector3 smoothedPlayerVel = Vector3.Lerp(currentHorizontalPlayerVel, targetVelocity, accelFactor * Time.fixedDeltaTime);

        Vector3 targetVel = new Vector3(smoothedPlayerVel.x + currentIslandSpeed.x, currentIslandSpeed.y, smoothedPlayerVel.z + currentIslandSpeed.z); 

        if (isGrounded && !aimControllerScript.isAiming && moveDirection.magnitude > 0.1f && movingStraightDelay <= 0f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(moveDirection);
            Quaternion nextRotation = Quaternion.Slerp(rb.rotation, targetRotation, rotationSpeed * Time.fixedDeltaTime);
            rb.MoveRotation(nextRotation);
        }
        else if (aimControllerScript.isAiming && !isGliding)
        {
            float yaw = aimControllerScript.horizontalTurnAmount;
            aimControllerScript.horizontalTurnAmount = 0f;
            rb.MoveRotation(rb.rotation * Quaternion.Euler(0f, yaw, 0f));
        }

        if (isGrounded) rb.linearVelocity = targetVel;
        else rb.linearVelocity = new Vector3(targetVel.x, rb.linearVelocity.y, targetVel.z);
    }

    private void FlyingMovements()
    {
        if (flightDirection.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(flightDirection) * Quaternion.Euler(90f, 0f, 0f);
            rb.MoveRotation(targetRotation);
        }

        rb.linearVelocity = flightSpeed * flightDirection;
    }

    private void IfMovingDiagonaly()
    {
        isMovingDiagonaly = Mathf.Abs(moveInput.x) > 0.1 && Mathf.Abs(moveInput.y) > 0.1;

        if (wasMovingDiagonaly && !isMovingDiagonaly)
        {
            movingStraightDelay = diagonalReleaseBuffer;
        }

        movingStraightDelay -= Time.fixedDeltaTime;

        wasMovingDiagonaly = isMovingDiagonaly;
    }

    private void Gliding(Vector3 moveDirection)
    {
        Vector3 camForward = mainCamera.transform.forward;

        camForward.y = 0f;

        Vector3 targetDir = camForward.normalized;

        if (targetDir.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation;

            if (aimControllerScript.isAiming)
            {
                float yaw = aimControllerScript.horizontalTurnAmount;

                aimControllerScript.horizontalTurnAmount = 0f;

                targetRotation = Quaternion.Euler(0f, yaw, 0f) * rb.rotation;

                rb.MoveRotation(targetRotation);
            }

            else
            {
                targetRotation = Quaternion.LookRotation(targetDir) * Quaternion.Euler(90f, 0f, 0f);

                rb.MoveRotation(Quaternion.Slerp(rb.rotation, targetRotation, rotationSpeed * Time.fixedDeltaTime));
            }

        }

        if (rb.linearVelocity.y < -glidingFallSpeed)
        {
            rb.linearVelocity = new Vector3(rb.linearVelocity.x, -glidingFallSpeed, rb.linearVelocity.z);
        }

    }

    private void UprightRotation(bool wasGliding)
    {
        Vector3 flatForward = Vector3.ProjectOnPlane(transform.forward + transform.up, Vector3.up).normalized;

        if (flatForward.sqrMagnitude > 0.001f)
        {
            if (wasGliding)
            {
                CapsuleCollider collider = capsuleCollider;
                Vector3 repositioning = (2 * Vector3.up) * (collider.height / 2f);

                rb.MovePosition(rb.position + repositioning);
            }
            Quaternion uprightRot = Quaternion.LookRotation(flatForward);
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, uprightRot, rotationSpeed * Time.fixedDeltaTime));
        }
    }

    private void Animation()
    {
        if (isGrounded && (Mathf.Abs(rb.linearVelocity.x) > 5f || Mathf.Abs(rb.linearVelocity.z) > 5f))
        {
            animator.SetBool("Walking", true);

            if (shouldPlayWalkingSFX)
            {
                shouldPlayWalkingSFX = false;
                AudioManager.instance.PlaySFX(AudioManager.instance.walkingClip);
                StartCoroutine(WaitingForPlayWalkingSFXRoutine());
            }
        }
        else
        {
            animator.SetBool("Walking", false);
            if (isGrounded)
            {
                UprightRotation(false);
            }
        }

        if (!isGrounded && !isFlying && !isGliding && !isJumping)
        {
            animator.SetBool("Fall", true);
        }
        else
        {
            animator.SetBool("Fall", false);
        }

        if (aimControllerScript.isChargingBow)
        {
            animator.SetBool("Charging", true);
        }
        else
        {
            animator.SetBool("Charging", false);
        }

        if (isFlying)
        {
            animator.SetBool("Flying", true);
            if (shouldPlayFlyingSFX)
            {
                AudioManager.instance.PlaySFX(AudioManager.instance.flyingClip);
                shouldPlayFlyingSFX = false;
                StartCoroutine(WaitingForPlayFlyingSFXRoutine());
            }
            
        }

        else
        {
            animator.SetBool("Flying", false);
        }

        if (islandControllerScript.isFocusingIsland)
        {
            animator.SetBool("Controlling", true);
        }
        else
        {
            animator.SetBool("Controlling", false);
        }

    }

    private IEnumerator WaitingForPlayWalkingSFXRoutine()
    {
        yield return new WaitForSeconds(AudioManager.instance.walkingClip.length);

        shouldPlayWalkingSFX = true;
    }

    private IEnumerator WaitingForPlayFlyingSFXRoutine()
    {
        yield return new WaitForSeconds(AudioManager.instance.flyingClip.length);

        shouldPlayFlyingSFX = true;
    }

    private void OnCollisionStay(Collision collision)
    {
        if (isGrounded)
        {
            currentIslandScript = collision.gameObject.GetComponentInParent<IslandScript>();

            if (currentIslandScript != null)
            {
                currentIslandSpeed = currentIslandScript.movement / Time.fixedDeltaTime;
            }
        }
    }

    private void OnCollisionExit(Collision collision)
    {
        IslandScript collisionIslandScript = collision.gameObject.GetComponentInParent<IslandScript>();

        if (collisionIslandScript == currentIslandScript)
        {
            currentIslandScript = null;
            currentIslandSpeed = Vector3.zero;
        }
    }
}