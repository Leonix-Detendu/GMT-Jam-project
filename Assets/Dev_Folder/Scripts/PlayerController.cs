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

    [SerializeField] private float rotationSpeed;

    [HideInInspector] public bool isGrounded;
    private bool groundTouchVerified;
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
    private Vector3 initFlightDirection;
    
    [SerializeField,Range(0f, 1f)] private float maxSteerAngleFactor;

    [SerializeField] private float flightSpeed;
    [SerializeField] private float airTurnSpeed;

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

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;

        groundCheck = transform.Find("GroundCheck");
        mainCamera = Camera.main ;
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
    }

    public void OnMove(InputValue value)
    {
        if (!GameManager.instance.isSettingUpNewGoal) moveInput = value.Get<Vector2>();
    }

    public void OnSpace(InputValue value)
    {
        if (!islandControllerScript.isFocusingIsland && !GameManager.instance.isSettingUpNewGoal)
        {

            if(value.isPressed && !aimControllerScript.isAiming)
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

        if (value.isPressed && !isGrounded && !GameManager.instance.isSettingUpNewGoal)
        {
            isGliding = true;
        }
        else
        {
            isGliding = false;
        }

    }

    private void FixedUpdate()
    {
        if (GameManager.instance.isSettingUpNewGoal)
        {

            rb.linearVelocity = Vector3.zero;
            moveInput = Vector2.zero;
            startLoadingTakeOff = false;
            isLoadingTakeOff = false;
            isGliding = false;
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

                        standartOrbitCam.HorizontalAxis.Value = Mathf.LerpAngle( standartOrbitCam.HorizontalAxis.Value, targetYaw, 5f * Time.fixedDeltaTime );

                        float rawPitch = -Mathf.Atan2(dirToIsland.y, flatDir.magnitude) * Mathf.Rad2Deg;
                        float targetPitch = Mathf.Clamp(rawPitch, standartOrbitCam.VerticalAxis.Range.x, standartOrbitCam.VerticalAxis.Range.y);

                        standartOrbitCam.VerticalAxis.Value = Mathf.Lerp( standartOrbitCam.VerticalAxis.Value, targetPitch, 5f * Time.fixedDeltaTime );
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

        isGrounded = groundTouchVerified;
        groundTouchVerified = false;

        Vector3 moveDirection = MoveDirectionCalculation();

        if (startLoadingTakeOff && isGrounded)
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
    }

    private void JumpOrTakeOff()
    {
        if (isLoadingTakeOff)
        {
            Vector3 camForward = mainCamera.transform.forward;

            if (camForward.y < Mathf.Sin(minFlyingAngle * Mathf.Deg2Rad) )
            {
                camForward.y = Mathf.Sin(minFlyingAngle * Mathf.Deg2Rad);
            }

            if (camForward.y > Mathf.Sin(maxFlyingAngle * Mathf.Deg2Rad))
            {
                camForward.y = Mathf.Sin(maxFlyingAngle * Mathf.Deg2Rad);
            }

            flightDirection = camForward.normalized;
            initFlightDirection = flightDirection;
            StartCoroutine(FlyingRoutine());
        }

        else
        {
            rb.AddForce(jumpForce * Vector3.up, ForceMode.Impulse);
        }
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
            isLoadingTakeOff = true;
            flightDuration = Mathf.Min(flightDuration + flightDurationIncreaseRate * Time.fixedDeltaTime, maxFlightDuration);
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
        Vector3 currentHorizontalVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);

        float accelFactor = isGrounded ? groundAccelFactor : (isGliding ? glidingAccelFactor : airAccelFactor);
        Vector3 smoothedVel = Vector3.Lerp(currentHorizontalVel, targetVelocity, accelFactor * Time.fixedDeltaTime);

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

        rb.linearVelocity = new Vector3(smoothedVel.x, rb.linearVelocity.y, smoothedVel.z);
    }

    private void FlyingMovements()
    {
        if (moveInput.sqrMagnitude > 0.01f)
        {
            Vector3 inputDir = (mainCamera.transform.right * moveInput.x + mainCamera.transform.up * moveInput.y).normalized;
            Vector3 targetDir = (initFlightDirection + inputDir * maxSteerAngleFactor).normalized;
            flightDirection = Vector3.RotateTowards(flightDirection, targetDir, airTurnSpeed * Time.fixedDeltaTime, 0f);
        }

        if (flightDirection.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(flightDirection) * Quaternion.Euler(90f, 0f, 0f);
            Quaternion nextRotation = Quaternion.Slerp(rb.rotation, targetRotation, airTurnSpeed * Time.fixedDeltaTime);
            rb.MoveRotation(nextRotation);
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
                BoxCollider collider = GetComponent<BoxCollider>();
                Vector3 repositioning = (2 * Vector3.up) * (collider.size.y / 2);

                rb.MovePosition(rb.position + repositioning);
            }
            Quaternion uprightRot = Quaternion.LookRotation(flatForward);
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, uprightRot, rotationSpeed * Time.fixedDeltaTime));
        }
    }

    private void OnCollisionStay(Collision collision)
    {
        if (collision.gameObject.layer != LayerMask.NameToLayer("Ground")) return;

        for (int i = 0; i < collision.contactCount; i++)
        {
            Vector3 normalImpact = collision.GetContact(i).normal;

            if (Vector3.Angle(normalImpact, Vector3.up) <= margeAngleForGrounded)
            {
                groundTouchVerified = true;
                break;
            }
        }
    }
}
