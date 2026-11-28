using System;
using UnityEngine;

public class SecurityCollider : MonoBehaviour
{
    private GameObject island;
    private IslandScript islandScript;

    private void Start()
    {
        island = transform.parent.gameObject;
        islandScript = island.GetComponent<IslandScript>();
    }

    private void OnTriggerEnter(Collider collider)
    {
        if (collider.transform.IsChildOf(island.transform)) return;

        if ((!collider.isTrigger || collider.gameObject.CompareTag("Decor")) && !collider.gameObject.CompareTag("Player"))
        {
            if (islandScript.isMoving)
            {
                islandScript.StopMoving();
            }
        }
    }

}
