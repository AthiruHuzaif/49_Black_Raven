using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RoomSpawn : MonoBehaviour
{
    public GameObject[] rooms;
    bool flag;
    void Update()
    {
        if(DungeonHorizontal.firstStageDone && !flag)
        {
            flag = true;
            //generate room
            int r = Random.Range(0, rooms.Length);
            Instantiate(rooms[r], transform.position, Quaternion.identity, transform);
        }
            
    }
}
