using System.Collections.Generic;
using UnityEngine.InputSystem;
using UnityEngine;

// Builds a new random layout of platforms and overhangs every time the scene starts.
// Put this on an empty GameObject in Main and drag your Platform and Overhang prefabs into the slots.
public class LevelGenerator : MonoBehaviour
{
    [Header("Prefabs")]
    public GameObject platformPrefab;
    public GameObject overhangPrefab;

    [Header("Level bounds (world units, matched to your Main scene)")]
    public float startX = 12f;       // keep the spawn area clear (player starts at x ~5.8)
    public float endX = 295f;        // stop before the right wall (x ~302)
    public float floorY = -109.3f;   // top surface of the Floor
    public float ceilingY = -75f;    // top of the side walls

    [Header("Platforms")]
    public float minPlatformWidth = 3f;
    public float maxPlatformWidth = 7f;
    public float platformThickness = 0.5f;
    public float minGap = 1.5f;      // horizontal space between pieces
    public float maxGap = 4.5f;      // player can clear ~11 units at full speed, so this is safe
    public float maxStepUp = 2.5f;   // jump apex is ~3.2 units (jumpPower 8, gravity 1)
    public float maxStepDown = 3f;
    public float minPlatformHeight = 1.5f;  // height of a platform's top above the floor
    public float maxPlatformHeight = 8f;

    [Header("Overhangs")]
    [Range(0f, 1f)] public float overhangChance = 0.2f;
    public float overhangThickness = 3.5f;
    // Fixed gap under every overhang. The player stands ~2 units tall, so this is
    // too low to walk under — they'll have to slide. Make the slide collider shorter than this.
    public float overhangClearance = 1.2f;

    [Header("Randomness")]
    public bool randomSeedEachPlay = true;
    public int seed = 12345;           // untick randomSeedEachPlay and type a seed to replay a level

    private readonly List<GameObject> spawned = new List<GameObject>();

    void Start()
    {
        Generate();
    }

    void Update()
    {
        // Handy while testing: press R to roll a new level.
        //if (Input.GetKeyDown(KeyCode.R)) -- depracted
        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
        {
            Generate();
        }
    }

    public void Generate()
    {
        Clear();

        if (randomSeedEachPlay)
        {
            seed = System.Environment.TickCount;
        }
        Random.InitState(seed);
        Debug.Log("Level seed: " + seed);

        float x = startX;
        float lastHeight = 0f;   // height of the last surface above the floor (0 = the floor itself)

        while (x < endX)
        {
            if (Random.value < overhangChance)
            {
                if (x + overhangThickness > endX) break;

                SpawnOverhang(x + overhangThickness / 2f, overhangClearance);

                // The player slides under an overhang on the floor, so the next platform starts low.
                lastHeight = 0f;
                x += overhangThickness + Random.Range(minGap, maxGap);
                continue;
            }

            float width = Random.Range(minPlatformWidth, maxPlatformWidth);
            if (x + width > endX) break;

            // Each platform is a small, jumpable step up or down from the last one.
            float height = lastHeight + Random.Range(-maxStepDown, maxStepUp);
            height = Mathf.Clamp(height, minPlatformHeight, maxPlatformHeight);

            SpawnPlatform(x + width / 2f, height, width);

            lastHeight = height;
            x += width + Random.Range(minGap, maxGap);
        }
    }

    void SpawnPlatform(float centerX, float heightAboveFloor, float width)
    {
        // heightAboveFloor is where the platform's top surface sits.
        float centerY = floorY + heightAboveFloor - platformThickness / 2f;
        GameObject p = Instantiate(platformPrefab, new Vector3(centerX, centerY, 0f), Quaternion.identity, transform);
        p.transform.localScale = new Vector3(width, platformThickness, 1f);
        spawned.Add(p);
    }

    void SpawnOverhang(float centerX, float clearance)
    {
        // Hangs from the ceiling down to (floor + clearance).
        float bottom = floorY + clearance;
        float length = ceilingY - bottom;
        float centerY = bottom + length / 2f;

        // Rotation is forced to zero, so the prefab's -89 degree tilt doesn't matter:
        // x scale = thickness, y scale = how far it hangs down.
        GameObject o = Instantiate(overhangPrefab, new Vector3(centerX, centerY, 0f), Quaternion.identity, transform);
        o.transform.localScale = new Vector3(overhangThickness, length, 1f);
        spawned.Add(o);
    }

    void Clear()
    {
        foreach (GameObject go in spawned)
        {
            if (go != null) Destroy(go);
        }
        spawned.Clear();
    }
}