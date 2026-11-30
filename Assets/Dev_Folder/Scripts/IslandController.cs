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
        {
            focusedIslandScript = null;
            focusedIsland = null;
            return;
        }

        if (value.isPressed)
        {
            if (bowControllerScript.isChargingBow) return;

            Ray ray = mainCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            RaycastHit[] hits = Physics.RaycastAll(ray, maxRangeOfRay, islandLayerMask);

            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            foreach (RaycastHit hit in hits)
            {
                IslandScript hitIsland = hit.collider.GetComponentInParent<IslandScript>();

                if (hitIsland == null || hitIsland.lastIslandWherePWasStanding)
                    continue;

                if (hitIsland.isControllable)
                {
                    focusedIslandScript = hitIsland;
                    focusedIsland = focusedIslandScript.gameObject;

                    Rigidbody rb = GetComponent<Rigidbody>();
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
            focusedIslandScript = null;
            focusedIsland = null;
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
