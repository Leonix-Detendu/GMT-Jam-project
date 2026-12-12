using System;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Allows the player to focus on a controllable floating island via raycast,
/// rotate it, or recall it to its previous position.
/// </summary>
public class IslandController : MonoBehaviour
{
    [Header("Targeting & Rotation")]
    [SerializeField] private float maxRangeOfRay = 100f;
    [SerializeField] private LayerMask islandLayerMask;
    [SerializeField] private CinemachineInputAxisController defaultCamera;

    [HideInInspector] public bool isFocusingIsland => focusedIsland != null;

    private Camera mainCamera;
    private Rigidbody rb;
    private BowAndAimController bowControllerScript;

    private GameObject focusedIsland;
    private IslandScript focusedIslandScript;
    private float rotateInput;

    private void Start()
    {
        mainCamera = Camera.main;
        rb = GetComponent<Rigidbody>();
        bowControllerScript = GetComponent<BowAndAimController>();
    }

    #region Input System Callbacks

    public void OnFocusIsland(InputValue value)
    {
        if (IsInputLocked())
        {
            ClearFocusedIsland();
            return;
        }

        if (value.isPressed)
        {
            if (bowControllerScript.isChargingBow) return;

            // Sort raycast hits by distance so the closest valid island is selected first
            Ray ray = mainCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            RaycastHit[] hits = Physics.RaycastAll(ray, maxRangeOfRay, islandLayerMask);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            foreach (RaycastHit hit in hits)
            {
                IslandScript hitIsland = hit.collider.GetComponentInParent<IslandScript>();
                if (hitIsland == null || hitIsland.lastIslandWherePWasStanding) continue;

                if (hitIsland.isControllable)
                {
                    focusedIslandScript = hitIsland;
                    focusedIsland = focusedIslandScript.gameObject;

                    // Zero out horizontal velocity while keeping vertical fall/jump velocity
                    if (rb != null)
                    {
                        rb.linearVelocity = Vector3.Scale(rb.linearVelocity, Vector3.up);
                    }
                    break;
                }
            }
        }
        else
        {
            ClearFocusedIsland();
        }
    }

    public void OnRecallIsland(InputValue value)
    {
        if (IsInputLocked()) return;

        if (focusedIsland != null && focusedIslandScript.isBackable)
        {
            focusedIslandScript.shouldMoveBack = true;
        }
    }

    public void OnRotateIsland(InputValue value)
    {
        if (IsInputLocked()) return;

        rotateInput = value.Get<float>();
    }

    #endregion

    private void Update()
    {
        if (IsInputLocked()) return;

        // Disable free orbital look while focusing on an island
        if (defaultCamera != null)
        {
            defaultCamera.enabled = !isFocusingIsland;
        }
    }

    private void FixedUpdate()
    {
        if (IsInputLocked()) return;

        if (focusedIsland != null && focusedIslandScript.isRotatable)
        {
            focusedIslandScript.RotateIsland(rotateInput);
        }

        if (isFocusingIsland && focusedIsland != null)
        {
            LookAtControlledIsland(focusedIsland.transform);
        }
    }

    // Smoothly turns the player toward the currently focused island on the horizontal plane
    private void LookAtControlledIsland(Transform targetIsland, float turnSpeed = 8f)
    {
        if (targetIsland == null) return;

        Vector3 flatDir = targetIsland.position - transform.position;
        flatDir.y = 0f;

        if (flatDir.sqrMagnitude > 0.001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(flatDir.normalized);
            Quaternion smoothedRot = Quaternion.Slerp(
                rb != null ? rb.rotation : transform.rotation,
                targetRot,
                turnSpeed * Time.fixedDeltaTime
            );

            if (rb != null)
            {
                rb.MoveRotation(smoothedRot);
            }
            else
            {
                transform.rotation = smoothedRot;
            }
        }
    }

    private void ClearFocusedIsland()
    {
        focusedIslandScript = null;
        focusedIsland = null;
    }

    private bool IsInputLocked()
    {
        return GameManager.instance != null && GameManager.instance.IsInputBlocked;
    }
}