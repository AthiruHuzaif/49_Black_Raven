using UnityEngine;

public class Entrance : MonoBehaviour
{
    public GameObject player;
    public bool hasPlayerSpawn = false;

    void Update()
    {
        if(DungeonHorizontal.HeroAppear && !hasPlayerSpawn)
        {
            //spawn 
        }
    }
}
