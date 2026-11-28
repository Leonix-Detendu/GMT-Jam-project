using UnityEngine;

public class LightArrow : MonoBehaviour
{
    private void OnTriggerEnter(Collider collider)
    {
        if (!collider.isTrigger)
        {
            Destroy(gameObject);
        }
    }
}
