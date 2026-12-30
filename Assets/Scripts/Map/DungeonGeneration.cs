using System.Collections;
using System.Collections.Generic;
using System.Security.Cryptography;
using UnityEditor.Experimental.GraphView;
using UnityEngine;

public class DungeonGeneration : MonoBehaviour
{
    public int length;
    public int height;
    public int scale;
    public GameObject[] startingRooms;
    public GameObject[] pathRooms; //0:LR, 1: LRB, 2:LRT, 3:LRBT
    public GameObject[] fillerRooms;
    public GameObject[] endingRooms;
    public GameObject[,] roomArray; // <-- Added comma for 2D array
    public List<Vector2> loadedRooms = new List<Vector2>();
    public int delayTIme;

    public static bool firstStageDone = false;
    int direction; //0 & 1 - right, 2 & 3 - left, 4 - down
    int delay = 0;

    public int seed;

    private void Start()
    {
        firstStageDone = false;
        // Allocate a 2D room grid sized by [length, height]
        roomArray = new GameObject[length, height];

        // Seed Unity's RNG so layout choices are reproducible for a given seed
        UnityEngine.Random.InitState(seed);

        // Use the int overload (max is exclusive) to pick a whole column index from 0 to length - 1
        int startX = Random.Range(0, length);

        // Move the generator object to the chosen starting room coordinate on the top row (y = 0)
        transform.position = new Vector2(startX, 0);

        // Spawn the starting room prefab at the current position
        CreateRoom(startingRooms[0]);

        // Pick initial movement direction (removed stray semicolon on `else if` so it doesn't always override)
        if (startX == 0)
            direction = 0; // At left edge, bias/force direction 0
        else if (startX == length - 1)
            direction = 2; // At right edge, bias/force direction 2
        else
            direction = Random.Range(0, 4); // Otherwise pick a random int direction from 0 to 3
    }

    private void Update()
    {
        if (!firstStageDone && delay > -delayTIme)
        {
            delay = 0;
            if (direction == 0 || direction == 1)//right
            {
                if (transform.position.x < length - 1)
                {
                    transform.position += Vector3.right;
                    int r = 0; //allow the change for room
                    CreateRoom(pathRooms[r]);
                    direction = Random.Range(0, 5);
                    if (direction == 2)
                        direction = 1;
                    else if (direction == 3)
                        direction = 4; // help to make more horizontal level
                }
                else
                    direction = 4;
            }
            else if (direction == 2||direction == 3)//left
            {
                if (transform.position.x > 0)
                {
                    transform.position += Vector3.left;
                    int r = 0;
                    CreateRoom(pathRooms[r]);
                    direction = Random.Range(0, 5);
                    if (direction == 0)
                        direction = 2;
                    else if (direction == 1)
                        direction = 4; // this is down
                }
                else
                    direction = 4;
            }
            else if (direction == 4)//down
            {
                if(transform.position.y>-height + 1)
                {
                    Destroy(GetRoom(transform.position));
                    int r = (Random.Range(0, 2) == 0) ? 1 : 3;
                    CreateRoom(pathRooms[r]);
                    transform.position += Vector3.down;
                    int rand = Random.Range(0, 4);
                    if (rand == 0)
                    {
                        if(transform.position.y > -height + 1)
                        {
                            CreateRoom(pathRooms[3]);
                            transform.position += Vector3.down;
                        }
                        else
                        {
                            direction = 4;
                            return;
                        }
                    }
                    int r1 = Random.Range(2, 4);
                    CreateRoom(pathRooms[r1]);
                    if (transform.position.x == 0)
                        direction = 0; 
                    else if (transform.position.x == length - 1)
                        direction = 2; 
                    else
                        direction = Random.Range(0, 4);
                }
                else //if the room cant be generated down. It will create an exit
                {
                    Destroy(GetRoom(transform.position));
                    CreateRoom(endingRooms[0]);
                    FillMap();
                    firstStageDone = true;
                }
            }
        }
        else
            delay++;
    }

    void FillMap()
    {
        //Generate the rest of the room
        for(int y = 0; y < height; y++)
        {
          for (int x = 0; x < length; x++)
            {
                if(!loadedRooms.Contains(new Vector2(x, y)))
                {
                    int r = Random.Range(0, fillerRooms.Length);
                    transform.position = new Vector2(x, -y);
                    CreateRoom(fillerRooms[r]);
                }
            }
        }
    }
    void CreateRoom(GameObject room)
    {
        GameObject temp = Instantiate(room, transform.position * scale, Quaternion.identity);
        int x = (int)transform.position.x;
        int y = -(int)transform.position.y; //for the level to go downward that y is - 
        roomArray[x, y] = temp;
        loadedRooms.Add(new Vector2(x, y));
    }
    GameObject GetRoom(Vector2 pos)
    {
        return roomArray[(int)pos.x, -(int)pos.y];
    }
}