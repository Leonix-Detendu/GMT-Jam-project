using UnityEngine;

/// <summary>
/// Handles arrow impact detection and destroys the projectile on valid surface hits.
/// </summary>
public class LightArrow : MonoBehaviour
{
    private int playerLayer;
    private int groundLayer;

    private void Awake()
    {
        playerLayer = LayerMask.NameToLayer("Player");
        groundLayer = LayerMask.NameToLayer("Ground");
    }

    // Destroys the arrow on solid non-player, non-ground collisions and plays impact SFX
    private void OnTriggerEnter(Collider collider)
    {
        if (collider.isTrigger) return;

        int hitLayer = collider.gameObject.layer;
        if (hitLayer == playerLayer || hitLayer == groundLayer) return;

        if (AudioManager.instance != null)
        {
            AudioManager.instance.PlaySFXAtPosition(AudioManager.instance.arrowHitClip, transform.position);
        }

        Destroy(gameObject);
    }
}