using System.Collections.Generic;
using UnityEngine;
public class DungeonHorizontal : MonoBehaviour
{
    public int length; // Number of columns (must be at least 2)
    public int height; // Number of rows
    public int scale; // World distance between room centres
    public GameObject[] startingRooms; // Element 0 needs a RIGHT opening
    public GameObject[] pathRooms; // 0: LR, 1: LRB, 2: LRT, 3: LRBT
    public GameObject[] fillerRooms; // Rooms for cells that are not on the path
    public GameObject[] endingRooms; // Element 0 needs LEFT, TOP and BOTTOM openings
    public GameObject[,] roomArray; // 2D grid of spawned rooms, indexed [column, row]
    public List<Vector2> loadedRooms = new List<Vector2>(); // Cells that already have a room
    public int delayTIme; // Frames to wait between generation steps
    public bool startAtBottom; // false: top left -> bottom true:  bottom left -> top right
    public static bool firstStageDone = false; // True once the whole map is built
    public static bool HeroAppear = false; 
    public int seed; // Same seed and settings give the same layout

    int direction; // 0 to 3 = right, 4 = up or down
    int verticalStep;  // -1 = drift down, +1 = drift up
    int delay = 0;  // Frames counted since the last step

    private void Start()
    {
        firstStageDone = false;
        roomArray = new GameObject[length, height];

        // Seed Unity's random number generator so layouts can be repeated
        UnityEngine.Random.InitState(seed);

        // A bottom start drifts upwards, a top start drifts downwards
        verticalStep = startAtBottom ? 1 : -1;

        // Rows go downwards, so the bottom row is at y = -(height - 1)
        transform.position = new Vector2(0, startAtBottom ? -(height - 1) : 0);
        CreateRoom(startingRooms[0]);

        // Always move right first, so the start room is never replaced
        direction = 0;
    }

    private void Update()
    {
        // Count frames until it is time for the next step
        if (firstStageDone || delay < delayTIme)
        {
            delay++;
            return;
        }
        delay = 0;

        if (transform.position.x >= length - 1)
        {
            // Reached the right side: place the exit and fill the rest
            FinishPath();
        }
        else if (direction != 4)
        {
            // Move one cell to the right
            transform.position += Vector3.right;
            CreateRoom(pathRooms[0]); // LR
            direction = Random.Range(0, 5); // 1 in 5 chance of going up or down next
        }
        else
        {
            // Move one row up or down, but only if that row is inside the grid
            float nextY = transform.position.y + verticalStep;

            if (nextY <= 0 && nextY >= -(height - 1))
            {
                // Swap the current room for one that opens towards the next row
                Destroy(GetRoom(transform.position));
                CreateRoom(pathRooms[verticalStep < 0 ? 1 : 2]);

                // Move, then place a room that opens back to the previous row
                transform.position += Vector3.up * verticalStep;
                CreateRoom(pathRooms[verticalStep < 0 ? 2 : 1]);
            }

            direction = 0; // Go right next, so there are never two drops in a row here
        }
    }

    // Takes the path to the exit corner, then builds the remaining rooms
    void FinishPath()
    {
        // Remove the current room so it can be replaced
        Destroy(GetRoom(transform.position));

        // Exit row: top if we started at the bottom, otherwise bottom
        float targetY = startAtBottom ? 0 : -(height - 1);

        // Not on the exit row yet: build a straight shaft to it
        if (transform.position.y != targetY)
        {
            // First room of the shaft: LRT when going up, LRB when going down
            CreateRoom(pathRooms[startAtBottom ? 2 : 1]);
            transform.position += Vector3.up * verticalStep;

            // Middle rooms of the shaft are open on all sides
            while (transform.position.y != targetY)
            {
                CreateRoom(pathRooms[3]); // LRBT
                transform.position += Vector3.up * verticalStep;
            }
        }

        CreateRoom(endingRooms[0]);
        FillMap();
        firstStageDone = true;
    }

    // Puts a random filler room in every cell the path did not use
    void FillMap()
    {
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < length; x++)
            {
                if (!loadedRooms.Contains(new Vector2(x, y)))
                {
                    int r = Random.Range(0, fillerRooms.Length);
                    transform.position = new Vector2(x, -y);
                    CreateRoom(fillerRooms[r]);
                }
            }
        }
    }

    // Spawns a room at the generator's current cell and records it
    void CreateRoom(GameObject room)
    {
        GameObject temp = Instantiate(room, transform.position * scale, Quaternion.identity);
        int x = (int)transform.position.x;
        int y = -(int)transform.position.y; // World y is negative going down
        roomArray[x, y] = temp;
        loadedRooms.Add(new Vector2(x, y));
    }

    // Returns the room already spawned at a grid position
    GameObject GetRoom(Vector2 pos)
    {
        return roomArray[(int)pos.x, -(int)pos.y];
    }
}