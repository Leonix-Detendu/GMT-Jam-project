using UnityEngine;

public class LightArrow : MonoBehaviour
{
    private void OnTriggerEnter(Collider collider)
    {
        if (!collider.isTrigger && collider.gameObject.layer != LayerMask.NameToLayer("Player") && collider.gameObject.layer != LayerMask.NameToLayer("Ground"))
        {
           Destroy(gameObject);
           AudioManager.instance.PlaySFXAtPosition(AudioManager.instance.arrowHitClip, transform.position);
        }
    }
}
