using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Cinemachine;

public class IslandController : MonoBehaviour
{
    private Camera mainCamera;
    private GameObject focusedIsland;
    private IslandScript focusedIslandScript;

    [SerializeField] private float maxRangeOfRay = 100f;
    [SerializeField] private LayerMask islandLayerMask;
    [HideInInspector] public bool isFocusingIsland => focusedIsland != null;
    [SerializeField] private CinemachineInputAxisController defaultCamera;

    private float rotateInput;

    private BowAndAimController bowControllerScript;

    private void Start()
    {
        mainCamera = Camera.main;
        bowControllerScript = GetComponent<BowAndAimController>();
    }

    public void OnFocusIsland(InputValue value)
    {
        if (GameManager.instance != null && GameManager.instance.IsInputBlocked)
            return;

        if (value.isPressed && !bowControllerScript.isChargingBow)
        {
            Ray ray = mainCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            
            RaycastHit hit;

            if (Physics.Raycast(ray, out hit, maxRangeOfRay, islandLayerMask))
            {
                IslandScript hitIsland = hit.collider.GetComponentInParent<IslandScript>();

                if (hitIsland != null && hitIsland.isControllable)
                {
                    focusedIslandScript = hit.collider.GetComponentInParent<IslandScript>();

                    Rigidbody rb = GetComponent<Rigidbody>();

                    if (rb != null)
                    {
                        rb.linearVelocity = Vector3.zero + Vector3.Scale(rb.linearVelocity, Vector3.up);
                    }
                }
                
                if( focusedIslandScript != null ) focusedIsland = focusedIslandScript.gameObject;

            }
        }
        else
        {
            focusedIsland = null;
            focusedIslandScript = null;
            rotateInput = 0f;
        }
    }

    public void OnRecallIsland(InputValue value)
    {
        if (GameManager.instance != null && GameManager.instance.IsInputBlocked)
            return;

        if (focusedIsland != null && focusedIslandScript.isBackable)
        {
            focusedIslandScript.shouldMoveBack = true;
        }
    }

    public void OnRotateIsland(InputValue value)
    {
        if (GameManager.instance != null && GameManager.instance.IsInputBlocked)
            return;

        rotateInput = value.Get<float>();
    }

    private void Update()
    {
        if (GameManager.instance != null && GameManager.instance.IsInputBlocked)
            return;

        if (isFocusingIsland)
        {
            defaultCamera.enabled = false;
        }
        else
        {
            defaultCamera.enabled = true;
        }
    }

    private void FixedUpdate()
    {
        if (GameManager.instance != null && GameManager.instance.IsInputBlocked)
            return;

        if (focusedIsland != null && focusedIslandScript.isRotatable)
        {
            focusedIslandScript.RotateIsland(rotateInput);
        }

        if (isFocusingIsland && focusedIsland != null)
        {
            LookAtControlledIsland(focusedIsland.transform);
        }
    }

    private void LookAtControlledIsland(Transform targetIsland, float turnSpeed = 8f)
    {
        if (targetIsland == null) return;

        Vector3 flatDir = targetIsland.position - transform.position;
        flatDir.y = 0f;

        if (flatDir.sqrMagnitude > 0.001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(flatDir.normalized);

            if (TryGetComponent<Rigidbody>(out Rigidbody rb))
            {
                rb.MoveRotation(Quaternion.Slerp(rb.rotation, targetRot, turnSpeed * Time.fixedDeltaTime));
            }
            else
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, turnSpeed * Time.fixedDeltaTime);
            }
        }
    }
}
