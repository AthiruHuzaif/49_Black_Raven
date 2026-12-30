using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TileSpawn : MonoBehaviour
{
    public GameObject[] tilespawn;

    private void Start()
    {
        int r = Random.Range(0, tilespawn.Length);
        if (tilespawn[r] != null)
            Instantiate(tilespawn[r], transform.position, Quaternion.identity, transform);

    }
}
