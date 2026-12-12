using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Manages aiming camera alignment, bow charging/shooting, and smooth transitions
/// back to orbital or flight cameras.
/// </summary>
public class BowAndAimController : MonoBehaviour
{
    [Header("Cameras")]
    public CinemachineCamera aimCamera;
    [SerializeField] private Transform aimCameraTarget;
    public CinemachineCamera standartCamera;
    public CinemachineCamera flyingCamera;
    [SerializeField] private float delayBeforeSwitchingCam;

    [Header("Aiming Settings")]
    [SerializeField] private float maxAimDistance = 150f;
    [SerializeField] private LayerMask aimLayerMask;
    public float aimSensitivity = 0.15f;
    [SerializeField] private float minPitch = -60f;
    [SerializeField] private float maxPitch = 70f;
    [SerializeField] private float pitchResetSpeed = 5f;

    [Header("Bow & Arrow")]
    [SerializeField] private GameObject arrowPrefab;
    [SerializeField] private Transform arrowSpawnPoint;
    [SerializeField] private float arrowSpeed;
    [SerializeField] private float arrowMaxTime = 5f;
    [SerializeField] private float releaseArrowMinDelay;

    [HideInInspector] public bool isAiming;
    [HideInInspector] public bool isChargingBow;
    [HideInInspector] public float horizontalTurnAmount;
    [HideInInspector] public Coroutine currentSwitchingCamRoutine;

    private CinemachineOrbitalFollow orbitStandartCamera;
    private Camera mainCamera;
    private Rigidbody rb;
    private IslandController islandControllerScript;
    private PlayerController playerControllerScript;

    private Vector2 lookInput;
    private float currentPitch;
    private bool canReleaseArrow;
    private bool shouldReleaseArrow;
    private bool anArrowCanBeLoaded = true;

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        mainCamera = Camera.main;
        orbitStandartCamera = standartCamera.GetComponent<CinemachineOrbitalFollow>();
        islandControllerScript = GetComponent<IslandController>();
        playerControllerScript = GetComponent<PlayerController>();
    }

    #region Input System Callbacks

    public void OnFire(InputValue value)
    {
        if (GameManager.instance != null && GameManager.instance.IsInputBlocked) return;

        if (value.isPressed && !playerControllerScript.isFlying && !playerControllerScript.isLoadingTakeOff)
        {
            if (!islandControllerScript.isFocusingIsland)
            {
                Aiming();

                if (anArrowCanBeLoaded)
                {
                    anArrowCanBeLoaded = false;
                    StartCoroutine(CanReleaseArrowRoutine());
                    isChargingBow = true;
                    AudioManager.instance.PlayInterruptibleSFX(AudioManager.instance.bowChargeClip);
                }
            }
        }
        else if (isAiming || isChargingBow)
        {
            currentSwitchingCamRoutine = StartCoroutine(SwitchingCamRoutine(false));
            shouldReleaseArrow = true;
            isChargingBow = false;
        }
    }

    public void OnLook(InputValue value)
    {
        if (GameManager.instance != null && GameManager.instance.IsInputBlocked) return;

        lookInput = value.Get<Vector2>();
    }

    #endregion

    private void Update()
    {
        if (GameManager.instance != null && GameManager.instance.IsInputBlocked) return;

        if (isAiming)
        {
            if (!islandControllerScript.isFocusingIsland)
            {
                currentPitch -= lookInput.y * aimSensitivity;

                float adjustedMaxPitch = maxPitch;
                float adjustedMinPitch = minPitch;

                // Clamp vertical aim within valid take-off angle bounds while charging flight
                if (playerControllerScript.isLoadingTakeOff)
                {
                    adjustedMaxPitch = -playerControllerScript.minFlyingAngle;
                    adjustedMinPitch = -playerControllerScript.maxFlyingAngle;
                }

                currentPitch = Mathf.Clamp(currentPitch, adjustedMinPitch, adjustedMaxPitch);

                float pitchEulerX = playerControllerScript.isGliding ? currentPitch - 90f : currentPitch;
                aimCameraTarget.localRotation = Quaternion.Euler(pitchEulerX, 0f, 0f);

                horizontalTurnAmount += lookInput.x * aimSensitivity;
            }
        }
        else
        {
            horizontalTurnAmount = 0f;
            currentPitch = Mathf.Lerp(currentPitch, 0f, pitchResetSpeed * Time.deltaTime);
            if (Mathf.Abs(currentPitch) < 0.05f) currentPitch = 0f;
            aimCameraTarget.localRotation = Quaternion.Euler(currentPitch, 0f, 0f);
        }
    }

    private void FixedUpdate()
    {
        if (GameManager.instance != null && GameManager.instance.IsInputBlocked) return;

        if (canReleaseArrow && shouldReleaseArrow)
        {
            ShootArrow();
            shouldReleaseArrow = false;
            canReleaseArrow = false;
            isChargingBow = false;
            anArrowCanBeLoaded = true;
        }
    }

    /// <summary>
    /// Aligns character and aim camera toward the crosshair target and activates the aim camera.
    /// </summary>
    public void Aiming()
    {
        if (currentSwitchingCamRoutine != null)
        {
            StopCoroutine(currentSwitchingCamRoutine);
        }

        if (!isAiming)
        {
            Vector3 targetPoint = GetCursorTargetPoint();
            Vector3 playerToTarget = targetPoint - transform.position;
            Vector3 flatPlayerToTarget = new Vector3(playerToTarget.x, 0f, playerToTarget.z);
            float flatDistance = flatPlayerToTarget.magnitude;

            if (flatDistance > 0.001f)
            {
                // Compensate horizontal camera target offset so the arrow tracks the center reticle
                float offsetX = aimCameraTarget.localPosition.x;
                float parallaxAngle = flatDistance > Mathf.Abs(offsetX)
                    ? -Mathf.Asin(offsetX / flatDistance) * Mathf.Rad2Deg
                    : 0f;

                Quaternion nextPlayerRotation = Quaternion.LookRotation(flatPlayerToTarget) * Quaternion.Euler(0f, parallaxAngle, 0f);
                if (playerControllerScript != null && playerControllerScript.isGliding)
                {
                    nextPlayerRotation *= Quaternion.Euler(90f, 0f, 0f);
                }

                rb.MoveRotation(nextPlayerRotation);
            }

            Vector3 camToTarget = (targetPoint - aimCameraTarget.position).normalized;
            float targetPitch = -Mathf.Asin(Mathf.Clamp(camToTarget.y, -1f, 1f)) * Mathf.Rad2Deg;

            float adjustedMaxPitch = maxPitch;
            float adjustedMinPitch = minPitch;

            if (playerControllerScript.isLoadingTakeOff)
            {
                adjustedMaxPitch = -playerControllerScript.minFlyingAngle;
                adjustedMinPitch = -playerControllerScript.maxFlyingAngle;
            }

            currentPitch = Mathf.Clamp(targetPitch, adjustedMinPitch, adjustedMaxPitch);

            float pitchEulerX = playerControllerScript.isGliding ? currentPitch - 90f : currentPitch;
            aimCameraTarget.localRotation = Quaternion.Euler(pitchEulerX, 0f, 0f);
        }

        aimCamera.Priority = 15;
        isAiming = true;
    }

    /// <summary>
    /// Transitions from the aim camera back to the standard orbital camera or flight camera.
    /// </summary>
    public IEnumerator SwitchingCamRoutine(bool isTakingOff)
    {
        float activeDelay = isTakingOff ? 0f : delayBeforeSwitchingCam;

        yield return new WaitForSeconds(activeDelay);
        yield return new WaitWhile(() => islandControllerScript.isFocusingIsland);

        Vector3 flatForward = Vector3.ProjectOnPlane(transform.forward + transform.up, Vector3.up);
        if (flatForward.sqrMagnitude > 0.001f)
        {
            orbitStandartCamera.HorizontalAxis.Value = Quaternion.LookRotation(flatForward).eulerAngles.y;
        }

        float relativePitch;
        if (currentPitch <= 0f)
        {
            float ratio = Mathf.InverseLerp(minPitch, 0f, currentPitch);
            relativePitch = Mathf.Lerp(orbitStandartCamera.VerticalAxis.Range.x, 0f, ratio);
        }
        else
        {
            float ratio = Mathf.InverseLerp(0f, maxPitch, currentPitch);
            relativePitch = Mathf.Lerp(orbitStandartCamera.VerticalAxis.Center, orbitStandartCamera.VerticalAxis.Range.y, ratio);
        }

        orbitStandartCamera.VerticalAxis.Value = relativePitch;
        standartCamera.PreviousStateIsValid = false;
        aimCamera.Priority = 5;

        CinemachineBrain mainCameraBrain = mainCamera.GetComponent<CinemachineBrain>();
        yield return new WaitForSeconds(mainCameraBrain.DefaultBlend.BlendTime);

        isAiming = false;

        if (isTakingOff)
        {
            flyingCamera.Priority = 15;
        }
    }

    // Spawns and launches an arrow projectile toward the aimed world point
    private void ShootArrow()
    {
        Vector3 shootDirection = CursorDirection();

        GameObject arrow = Instantiate(arrowPrefab, arrowSpawnPoint.position, Quaternion.LookRotation(shootDirection));
        Rigidbody arrowRb = arrow.GetComponent<Rigidbody>();
        AudioManager.instance.PlaySFXAttached(AudioManager.instance.arrowTravelingClip, arrow.transform);

        if (arrowRb != null)
        {
            arrowRb.linearVelocity = shootDirection * arrowSpeed;
        }

        playerControllerScript.animator.SetTrigger("Release");
        AudioManager.instance.StopInterruptibleSFX();
        AudioManager.instance.PlaySFX(AudioManager.instance.bowReleaseClip);
        Destroy(arrow, arrowMaxTime);
    }

    private IEnumerator CanReleaseArrowRoutine()
    {
        yield return new WaitForSeconds(releaseArrowMinDelay);
        canReleaseArrow = true;
    }

    // Raycasts from the screen center reticle to find the aim target point
    private Vector3 GetCursorTargetPoint()
    {
        Ray ray = mainCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        if (Physics.Raycast(ray, out RaycastHit hit, maxAimDistance, aimLayerMask, QueryTriggerInteraction.Collide))
        {
            return hit.point;
        }

        return ray.GetPoint(maxAimDistance);
    }

    private Vector3 CursorDirection()
    {
        return (GetCursorTargetPoint() - arrowSpawnPoint.position).normalized;
    }
}