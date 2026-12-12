using UnityEngine;

/// <summary>
/// Triggers movement on the parent floating island when hit by a player arrow.
/// </summary>
public class DirectionalArrow : MonoBehaviour
{
    [HideInInspector] public Vector3 direction;

    private IslandScript islandScript;
    private int arrowLayer;

    private void Start()
    {
        islandScript = GetComponentInParent<IslandScript>();
        arrowLayer = LayerMask.NameToLayer("Arrow");
    }

    // Launches the parent island along the arrow's local up axis upon arrow hit
    private void OnTriggerEnter(Collider collision)
    {
        if (collision.gameObject.layer != arrowLayer || islandScript == null) return;

        islandScript.previousPos = islandScript.currentPos;
        islandScript.isBackable = true;
        islandScript.isMoving = true;
        islandScript.direction = transform.up;

        Destroy(collision.gameObject);
    }
}