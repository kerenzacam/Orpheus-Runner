using System.Collections.Generic;
using UnityEngine;

// Builds a new random run of hurdles (jump over) and overhangs (slide under)
// along the floor every time the scene starts. Press R in Play mode to reroll.
public class LevelGenerator : MonoBehaviour
{
    [Header("Prefabs (both must be SOLID - no one-way PlatformEffector2D)")]
    public GameObject hurdlePrefab;
    public GameObject overhangPrefab;

    [Header("Level bounds (world units, matched to your Main scene)")]
    public float startX = 12f;       // keep the spawn area clear (player starts at x ~5.8)
    public float endX = 295f;        // stop before the right wall (x ~302)
    public float floorY = -109.3f;   // top surface of the Floor
    public float ceilingY = -75f;    // where overhangs hang from

    [Header("Hurdles")]
    // Jump apex is ~3.2 units (jumpPower 8, gravity 1), so anything up to ~2.3 is clearable.
    public float minHurdleHeight = 1.0f;
    public float maxHurdleHeight = 2.2f;
    public float minHurdleWidth = 0.5f;
    public float maxHurdleWidth = 1.5f;

    [Header("Overhangs")]
    [Range(0f, 1f)] public float overhangChance = 0.3f;
    public float overhangThickness = 3.5f;
    // The player stands ~2 units tall, so they must slide under this gap.
    public float overhangClearance = 1.2f;

    [Header("Spacing between obstacles")]
    // A full jump covers ~11 units, so gaps below ~6 can make you land on the next obstacle.
    public float minGap = 7f;
    public float maxGap = 14f;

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
        if (Input.GetKeyDown(KeyCode.R))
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

        while (x < endX)
        {
            if (Random.value < overhangChance)
            {
                if (x + overhangThickness > endX) break;
                SpawnOverhang(x + overhangThickness / 2f);
                x += overhangThickness;
            }
            else
            {
                float width = Random.Range(minHurdleWidth, maxHurdleWidth);
                float height = Random.Range(minHurdleHeight, maxHurdleHeight);
                if (x + width > endX) break;
                SpawnHurdle(x + width / 2f, width, height);
                x += width;
            }

            x += Random.Range(minGap, maxGap);
        }
    }

    void SpawnHurdle(float centerX, float width, float height)
    {
        // Sits on the floor, sticking up 'height' units.
        float centerY = floorY + height / 2f;
        GameObject h = Instantiate(hurdlePrefab, new Vector3(centerX, centerY, 0f), Quaternion.identity, transform);
        h.transform.localScale = new Vector3(width, height, 1f);
        spawned.Add(h);
    }

    void SpawnOverhang(float centerX)
    {
        // Hangs from the ceiling down to (floor + clearance).
        float bottom = floorY + overhangClearance;
        float length = ceilingY - bottom;
        float centerY = bottom + length / 2f;

        // Rotation is forced to zero, so the prefab's -89 degree tilt doesn't matter.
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