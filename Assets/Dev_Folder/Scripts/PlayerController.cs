using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Handles third-person character movement, jumping, charged flight, gliding,
/// and relative velocity on moving islands.
/// </summary>
public class PlayerController : MonoBehaviour
{
    [Header("Ground Movement")]
    [SerializeField] private float gravity;
    [SerializeField] private float targetMoveSpeed;
    [SerializeField] private float groundAccelFactor;
    [SerializeField] private float airAccelFactor;
    [SerializeField] private float jumpForce;
    [SerializeField] private float rotationSpeed;
    [SerializeField] private float diagonalReleaseBuffer;

    [Header("Ground Detection")]
    [SerializeField] private float groundCheckRadius;
    [SerializeField] private LayerMask groundLayer;

    [Header("Take-Off & Flight")]
    [SerializeField] private float freezePlayerDelay;
    [SerializeField] private float loadingTakeOffDelay;
    [SerializeField] private float takeOffChargeRate;
    [SerializeField] private float initFlightDuration;
    [SerializeField] private float flightDurationIncreaseRate;
    [SerializeField] private float maxFlightDuration;
    [SerializeField] private float flightSpeed;
    public float minFlyingAngle;
    public float maxFlyingAngle;

    [Header("Gliding")]
    [SerializeField] private float glidingAccelFactor;
    public float glidingFallSpeed;

    [Header("References")]
    [SerializeField] private GameObject[] islands;
    public Animator animator;

    [HideInInspector] public bool isGrounded;
    [HideInInspector] public bool isLoadingTakeOff;
    [HideInInspector] public bool isFlying;
    [HideInInspector] public bool isGliding;

    private Vector2 moveInput;
    private bool isMovingDiagonally;
    private bool wasMovingDiagonally;
    private float movingStraightDelay;

    private bool isJumping;
    private bool forceFalseGrounded;
    private bool wasGrounded;

    private Transform groundCheck;
    private Vector3 initGroundCheckLocalPos;
    private CapsuleCollider capsuleCollider;

    private bool startLoadingTakeOff;
    private float holdingTime;
    private float flightDuration;
    private Vector3 flightDirection;

    private CinemachineInputAxisController standartCamInputController;
    private CinemachineOrbitalFollow standartOrbitCam;
    private IslandController islandControllerScript;
    private BowAndAimController aimControllerScript;
    private Camera mainCamera;
    private Rigidbody rb;

    private IslandScript[] islandsScripts;
    private IslandScript currentIsland;

    private bool shouldPlayMaxLoadSFX = true;
    private bool shouldPlayWalkingSFX = true;
    private bool shouldPlayFlyingSFX = true;

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.MovePosition(GameManager.instance.startingPlayerPos);

        mainCamera = Camera.main;
        flightDuration = initFlightDuration;
        Cursor.lockState = CursorLockMode.Locked;

        aimControllerScript = GetComponent<BowAndAimController>();
        islandControllerScript = GetComponent<IslandController>();
        capsuleCollider = GetComponent<CapsuleCollider>();

        groundCheck = transform.Find("GroundCheck");
        initGroundCheckLocalPos = groundCheck.localPosition;
        animator = transform.Find("Character Model").GetComponent<Animator>();

        islandsScripts = new IslandScript[islands.Length];
        for (int i = 0; i < islands.Length; i++)
        {
            islandsScripts[i] = islands[i].GetComponent<IslandScript>();
        }

        standartCamInputController = aimControllerScript.standartCamera.GetComponent<CinemachineInputAxisController>();
        standartOrbitCam = aimControllerScript.standartCamera.GetComponent<CinemachineOrbitalFollow>();
    }

    #region Input System Callbacks

    public void OnMove(InputValue value)
    {
        if (GameManager.instance != null && GameManager.instance.IsInputBlocked) return;

        if (!GameManager.instance.isSettingUpNewGoal)
        {
            moveInput = value.Get<Vector2>();
        }
    }

    public void OnSpace(InputValue value)
    {
        if (GameManager.instance != null && GameManager.instance.IsInputBlocked) return;
        if (islandControllerScript.isFocusingIsland || GameManager.instance.isSettingUpNewGoal) return;

        if (value.isPressed && !aimControllerScript.isAiming)
        {
            if (isGrounded && !isFlying)
            {
                startLoadingTakeOff = true;
            }
        }
        else
        {
            if (startLoadingTakeOff && isGrounded)
            {
                JumpOrTakeOff();
            }

            startLoadingTakeOff = false;
            isLoadingTakeOff = false;
            holdingTime = 0f;
        }
    }

    public void OnGlide(InputValue value)
    {
        if (GameManager.instance != null && GameManager.instance.IsInputBlocked) return;

        isGliding = value.isPressed && !isGrounded && !GameManager.instance.isSettingUpNewGoal;
    }

    #endregion

    private void Update()
    {
        if (GameManager.instance != null && GameManager.instance.IsInputBlocked) return;

        UpdateAnimations();
    }

    private void FixedUpdate()
    {
        if (GameManager.instance != null && GameManager.instance.IsInputBlocked) return;

        // Lock player controls and orient camera toward the next goal island during transitions
        if (GameManager.instance.isSettingUpNewGoal)
        {
            HandleGoalCameraFocus();
            return;
        }

        if (standartCamInputController != null && !standartCamInputController.enabled)
        {
            standartCamInputController.enabled = true;
        }

        // Shift ground check forward when horizontal posture is active during flight/gliding
        groundCheck.localPosition = (isGliding || isFlying)
            ? new Vector3(0f, 0f, capsuleCollider.radius)
            : initGroundCheckLocalPos;

        isGrounded = Physics.CheckSphere(groundCheck.position, groundCheckRadius, groundLayer, QueryTriggerInteraction.Ignore);
        if (forceFalseGrounded) isGrounded = false;

        Vector3 moveDirection = CalculateMoveDirection();

        if ((startLoadingTakeOff || isLoadingTakeOff) && isGrounded)
        {
            LoadingTakeOff();
        }

        // State-driven locomotion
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
                    Gliding();
                else
                    UprightRotation(false);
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

        UpdateDiagonalReleaseBuffer();

        if (rb.position.y <= GameManager.instance.deathHeightThreshold)
        {
            GameManager.instance.Respawn(gameObject);
        }

        rb.AddForce(gravity * Vector3.down, ForceMode.Acceleration);

        // Track jump apex to re-enable ground detection on descent
        if (rb.linearVelocity.y > 0f)
        {
            isJumping = true;
        }
        else if (isJumping)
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

    // Smoothly rotates the orbital camera toward the moving goal island
    private void HandleGoalCameraFocus()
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

        if (standartCamInputController != null)
        {
            standartCamInputController.enabled = false;
        }

        foreach (IslandScript islandScript in islandsScripts)
        {
            if (islandScript != null && islandScript.isMovingTowardGoal)
            {
                Vector3 dirToIsland = islandScript.transform.position - transform.position;
                Vector3 flatDir = new Vector3(dirToIsland.x, 0f, dirToIsland.z);

                if (flatDir.sqrMagnitude > 0.001f && standartOrbitCam != null)
                {
                    float targetYaw = Quaternion.LookRotation(flatDir).eulerAngles.y;
                    standartOrbitCam.HorizontalAxis.Value = Mathf.LerpAngle(
                        standartOrbitCam.HorizontalAxis.Value,
                        targetYaw,
                        5f * Time.fixedDeltaTime
                    );

                    float rawPitch = -Mathf.Atan2(dirToIsland.y, flatDir.magnitude) * Mathf.Rad2Deg;
                    float targetPitch = Mathf.Clamp(
                        rawPitch,
                        standartOrbitCam.VerticalAxis.Range.x,
                        standartOrbitCam.VerticalAxis.Range.y
                    );
                    standartOrbitCam.VerticalAxis.Value = Mathf.Lerp(
                        standartOrbitCam.VerticalAxis.Value,
                        targetPitch,
                        5f * Time.fixedDeltaTime
                    );
                }
                break;
            }
        }
    }

    // Triggers a regular jump on tap or launches charged flight on hold
    private void JumpOrTakeOff()
    {
        if (isLoadingTakeOff)
        {
            forceFalseGrounded = true;

            Vector3 camForward = mainCamera.transform.forward;
            float minY = Mathf.Sin(minFlyingAngle * Mathf.Deg2Rad);
            float maxY = Mathf.Sin(maxFlyingAngle * Mathf.Deg2Rad);
            camForward.y = Mathf.Clamp(camForward.y, minY, maxY);

            flightDirection = camForward.normalized;
            StartCoroutine(FlyingRoutine());
            AudioManager.instance.PlaySFXSegment(AudioManager.instance.takeOffClip, 0f, 0.7f);
        }
        else
        {
            rb.AddForce(jumpForce * Vector3.up, ForceMode.Impulse);
            AudioManager.instance.PlaySFXSegment(AudioManager.instance.jumpClip, 0f, 0.45f);
            forceFalseGrounded = true;
        }

        shouldPlayMaxLoadSFX = true;
    }

    // Accumulates hold duration to charge flight time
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

            flightDuration = Mathf.Min(
                flightDuration + flightDurationIncreaseRate * Time.fixedDeltaTime,
                maxFlightDuration
            );

            if (flightDuration >= maxFlightDuration && shouldPlayMaxLoadSFX)
            {
                AudioManager.instance.PlaySFXSegment(
                    AudioManager.instance.fullChargedClip,
                    0.3f,
                    AudioManager.instance.fullChargedClip.length
                );
                shouldPlayMaxLoadSFX = false;
            }
        }
    }

    // Manages flight camera priority, duration timer, and upright landing alignment
    private IEnumerator FlyingRoutine()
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
            if (elapsedTime > 0.2f && isGrounded) break;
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

        standartOrbitCam.HorizontalAxis.Value = landingRot.eulerAngles.y;
        aimControllerScript.standartCamera.PreviousStateIsValid = false;

        isFlying = false;
        flightDuration = initFlightDuration;
        aimControllerScript.flyingCamera.Priority = 5;
        forceFalseGrounded = false;
    }

    // Projects movement input onto the camera's horizontal plane
    private Vector3 CalculateMoveDirection()
    {
        Vector3 camForward = mainCamera.transform.forward;
        Vector3 camRight = mainCamera.transform.right;

        camForward.y = 0f;
        camRight.y = 0f;

        return ((camForward.normalized * moveInput.y) + (camRight.normalized * moveInput.x)).normalized;
    }

    // Applies smoothed acceleration relative to the current island's velocity
    private void BasicMovements(Vector3 moveDirection)
    {
        Vector3 islandVelocity = currentIsland != null ? currentIsland.CurrentVelocity : Vector3.zero;
        Vector3 targetVelocity = moveDirection * targetMoveSpeed;

        // Subtract island velocity so acceleration smoothing only affects player-driven motion
        Vector3 currentRelativeHorizontalVel = new Vector3(
            rb.linearVelocity.x - islandVelocity.x,
            0f,
            rb.linearVelocity.z - islandVelocity.z
        );

        float accelFactor = isGrounded
            ? groundAccelFactor
            : (isGliding ? glidingAccelFactor : airAccelFactor);

        Vector3 smoothedPlayerVel = Vector3.Lerp(
            currentRelativeHorizontalVel,
            targetVelocity,
            accelFactor * Time.fixedDeltaTime
        );

        if (isGrounded && !aimControllerScript.isAiming && moveDirection.magnitude > 0.1f && movingStraightDelay <= 0f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(moveDirection);
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, targetRotation, rotationSpeed * Time.fixedDeltaTime));
        }
        else if (aimControllerScript.isAiming && !isGliding)
        {
            float yaw = aimControllerScript.horizontalTurnAmount;
            aimControllerScript.horizontalTurnAmount = 0f;
            rb.MoveRotation(rb.rotation * Quaternion.Euler(0f, yaw, 0f));
        }

        if (isGrounded)
        {
            rb.linearVelocity = new Vector3(
                smoothedPlayerVel.x + islandVelocity.x,
                islandVelocity.y,
                smoothedPlayerVel.z + islandVelocity.z
            );
        }
        else
        {
            rb.linearVelocity = new Vector3(
                smoothedPlayerVel.x + islandVelocity.x,
                rb.linearVelocity.y,
                smoothedPlayerVel.z + islandVelocity.z
            );
        }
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

    // Prevents sudden rotation snaps when releasing two diagonal movement keys sequentially
    private void UpdateDiagonalReleaseBuffer()
    {
        isMovingDiagonally = Mathf.Abs(moveInput.x) > 0.1f && Mathf.Abs(moveInput.y) > 0.1f;

        if (wasMovingDiagonally && !isMovingDiagonally)
        {
            movingStraightDelay = diagonalReleaseBuffer;
        }

        movingStraightDelay -= Time.fixedDeltaTime;
        wasMovingDiagonally = isMovingDiagonally;
    }

    // Orients character horizontally and clamps terminal fall speed while gliding
    private void Gliding()
    {
        Vector3 camForward = mainCamera.transform.forward;
        camForward.y = 0f;
        Vector3 targetDir = camForward.normalized;

        if (targetDir.sqrMagnitude > 0.001f)
        {
            if (aimControllerScript.isAiming)
            {
                float yaw = aimControllerScript.horizontalTurnAmount;
                aimControllerScript.horizontalTurnAmount = 0f;
                rb.MoveRotation(Quaternion.Euler(0f, yaw, 0f) * rb.rotation);
            }
            else
            {
                Quaternion targetRotation = Quaternion.LookRotation(targetDir) * Quaternion.Euler(90f, 0f, 0f);
                rb.MoveRotation(Quaternion.Slerp(rb.rotation, targetRotation, rotationSpeed * Time.fixedDeltaTime));
            }
        }

        if (rb.linearVelocity.y < -glidingFallSpeed)
        {
            rb.linearVelocity = new Vector3(rb.linearVelocity.x, -glidingFallSpeed, rb.linearVelocity.z);
        }
    }

    // Restores upright character orientation and offsets height when exiting horizontal glide pose
    private void UprightRotation(bool wasGliding)
    {
        Vector3 flatForward = Vector3.ProjectOnPlane(transform.forward + transform.up, Vector3.up).normalized;

        if (flatForward.sqrMagnitude > 0.001f)
        {
            if (wasGliding)
            {
                Vector3 repositioning = Vector3.up * capsuleCollider.height;
                rb.MovePosition(rb.position + repositioning);
            }

            Quaternion uprightRot = Quaternion.LookRotation(flatForward);
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, uprightRot, rotationSpeed * Time.fixedDeltaTime));
        }
    }

    private void UpdateAnimations()
    {
        Vector3 islandVelocity = currentIsland != null ? currentIsland.CurrentVelocity : Vector3.zero;
        float relativeSpeedX = Mathf.Abs(rb.linearVelocity.x - islandVelocity.x);
        float relativeSpeedZ = Mathf.Abs(rb.linearVelocity.z - islandVelocity.z);

        if (isGrounded && (relativeSpeedX > 5f || relativeSpeedZ > 5f))
        {
            animator.SetBool("Walking", true);

            if (shouldPlayWalkingSFX)
            {
                shouldPlayWalkingSFX = false;
                AudioManager.instance.PlaySFX(AudioManager.instance.walkingClip);
                StartCoroutine(ResetWalkingSFXCooldown());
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

        animator.SetBool("Fall", !isGrounded && !isFlying && !isGliding && !isJumping);
        animator.SetBool("Charging", aimControllerScript.isChargingBow);
        animator.SetBool("Controlling", islandControllerScript.isFocusingIsland);

        if (isFlying)
        {
            animator.SetBool("Flying", true);
            if (shouldPlayFlyingSFX)
            {
                shouldPlayFlyingSFX = false;
                AudioManager.instance.PlaySFX(AudioManager.instance.flyingClip);
                StartCoroutine(ResetFlyingSFXCooldown());
            }
        }
        else
        {
            animator.SetBool("Flying", false);
        }
    }

    private IEnumerator ResetWalkingSFXCooldown()
    {
        yield return new WaitForSeconds(AudioManager.instance.walkingClip.length);
        shouldPlayWalkingSFX = true;
    }

    private IEnumerator ResetFlyingSFXCooldown()
    {
        yield return new WaitForSeconds(AudioManager.instance.flyingClip.length);
        shouldPlayFlyingSFX = true;
    }

    private void OnCollisionStay(Collision collision)
    {
        if (isGrounded)
        {
            IslandScript hitIsland = collision.gameObject.GetComponentInParent<IslandScript>();
            if (hitIsland != null)
            {
                currentIsland = hitIsland;
            }
        }
    }

    private void OnCollisionExit(Collision collision)
    {
        IslandScript exitedIsland = collision.gameObject.GetComponentInParent<IslandScript>();
        if (exitedIsland != null && exitedIsland == currentIsland)
        {
            currentIsland = null;
        }
    }
}