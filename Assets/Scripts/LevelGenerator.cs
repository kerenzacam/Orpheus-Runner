using System.Collections.Generic;
using UnityEngine.InputSystem;
using UnityEngine;

// Builds the level along the floor every time the scene starts:
// small groups of identical hurdles, separated by long open areas
// where enemies can be spawned (open areas can also have the odd hurdle).
// Press R in Play mode to reroll.
public class LevelGenerator : MonoBehaviour
{
    [Header("Prefab (must be SOLID - no one-way PlatformEffector2D)")]
    public GameObject hurdlePrefab;

    [Header("Level bounds (world units, matched to your Main scene)")]
    public float startX = 12f;       // keep the spawn area clear (player starts at x ~5.8)
    public float endX = 295f;        // stop before the right wall (x ~302)
    public float floorY = -109.3f;   // top surface of the Floor

    [Header("Hurdles (all identical)")]
    private float hurdleWidth;
    // Raise (or lower, if negative) every hurdle by this many units above the floor.
    public float hurdleYOffset = 0f;
    // Safety net: the height is capped to this fraction of the player's real jump.
    [Range(0.3f, 0.8f)] public float safeHeightFraction = 0.55f;

    [Header("Hurdle groups")]
    public int minObstaclesPerGroup = 1;
    public int maxObstaclesPerGroup = 2;
    public float minObstacleSpacing = 9f;    // space between hurdles inside a group
    public float maxObstacleSpacing = 15f;

    [Header("Open areas (for enemies)")]
    public float minOpenLength = 25f;
    public float maxOpenLength = 40f;

    [Header("Hurdles inside open areas")]
    public int maxHurdlesPerOpenArea = 1;                     // 0 = keep open areas empty
    [Range(0f, 1f)] public float openAreaHurdleChance = 0.5f; // chance for each possible hurdle
    public float openAreaEdgeMargin = 6f;                     // keep the start/end of each area clear

    [Header("Randomness")]
    public bool randomSeedEachPlay = true;
    public int seed = 12345;           // untick randomSeedEachPlay and type a seed to replay a level

    // Each open area as (startX, endX). Use this later to place enemies.
    public List<Vector2> OpenAreas { get; } = new List<Vector2>();

    private readonly List<GameObject> spawned = new List<GameObject>();
    private readonly List<float> hurdleXs = new List<float>();  // every hurdle's x, so enemies avoid them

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

        // Hurdle size now comes from its sprite instead of scaling.
        Bounds hb = hurdlePrefab.GetComponent<SpriteRenderer>().sprite.bounds;
        hurdleWidth = hb.size.x * Mathf.Abs(hurdlePrefab.transform.localScale.x);
        float height = hb.size.y * Mathf.Abs(hurdlePrefab.transform.localScale.y);

        PlayerScript player = FindFirstObjectByType<PlayerScript>();
        float clearHeight = height + Mathf.Max(0f, hurdleYOffset);   // what the player actually has to jump over
        if (player != null && clearHeight > player.MaxJumpHeight * safeHeightFraction)
            Debug.LogWarning($"Hurdle top is {clearHeight:F2} above the floor - close to the player's max jump ({player.MaxJumpHeight:F2}).");

        float x = startX;
        bool hurdlesNext = true;

        while (x < endX)
        {
            if (hurdlesNext)
            {
                int count = Random.Range(minObstaclesPerGroup, maxObstaclesPerGroup + 1);
                for (int i = 0; i < count && x < endX; i++)
                {
                    if (i > 0) x += Random.Range(minObstacleSpacing, maxObstacleSpacing);
                    if (x + hurdleWidth > endX) { x = endX; break; }
                    SpawnHurdle(x + hurdleWidth / 2f, height);
                    x += hurdleWidth;
                }
                // Breathing room after the group before the open area starts.
                x += Random.Range(minObstacleSpacing, maxObstacleSpacing);
            }
            else
            {
                float start = x;
                float end = Mathf.Min(x + Random.Range(minOpenLength, maxOpenLength), endX);
                if (end - start >= minOpenLength * 0.5f)   // skip a tiny leftover at the very end
                {
                    OpenAreas.Add(new Vector2(start, end));
                    SpawnHurdlesInOpenArea(start, end, height);
                }
                x = end;
            }

            hurdlesNext = !hurdlesNext;
        }
    }

    void SpawnHurdlesInOpenArea(float start, float end, float height)
    {
        float from = start + openAreaEdgeMargin;
        float to = end - openAreaEdgeMargin - hurdleWidth;
        if (to <= from || maxHurdlesPerOpenArea <= 0) return;

        // Split the usable stretch into equal slots and only use the middle half of each,
        // so hurdles in the same area are never bunched together.
        float slotLen = (to - from) / maxHurdlesPerOpenArea;
        for (int i = 0; i < maxHurdlesPerOpenArea; i++)
        {
            if (Random.value >= openAreaHurdleChance) continue;
            float slotStart = from + i * slotLen;
            float hx = Random.Range(slotStart + slotLen * 0.25f, slotStart + slotLen * 0.75f);
            SpawnHurdle(hx + hurdleWidth / 2f, height);
        }
    }

    // A random spot on the floor inside an open area, not on top of a hurdle.
    public Vector3 RandomPointInOpenArea(float clearance = 1.5f)
    {
        if (OpenAreas.Count == 0) return new Vector3(startX, floorY, 0f);

        float px = startX;
        for (int tries = 0; tries < 20; tries++)
        {
            Vector2 area = OpenAreas[Random.Range(0, OpenAreas.Count)];
            px = Random.Range(area.x, area.y);
            if (!IsNearHurdle(px, clearance)) break;
        }
        return new Vector3(px, floorY, 0f);
    }

    bool IsNearHurdle(float px, float clearance)
    {
        foreach (float hx in hurdleXs)
            if (Mathf.Abs(px - hx) < hurdleWidth / 2f + clearance) return true;
        return false;
    }

        void SpawnHurdle(float centerX, float height)
    {
        // The sprite's pivot is at its bottom, so placing it at floorY stands it on the floor;
        // hurdleYOffset lifts it from there.
        GameObject h = Instantiate(hurdlePrefab, new Vector3(centerX, floorY + hurdleYOffset, 0f), Quaternion.identity, transform);
        spawned.Add(h);
        hurdleXs.Add(centerX);
    }

    void Clear()
    {
        foreach (GameObject go in spawned)
        {
            if (go != null) Destroy(go);
        }
        spawned.Clear();
        hurdleXs.Clear();
        OpenAreas.Clear();
    }

    // Shows the open areas as green boxes in the Scene view while playing.
    void OnDrawGizmos()
    {
        Gizmos.color = new Color(0f, 1f, 0f, 0.35f);
        foreach (Vector2 a in OpenAreas)
        {
            Vector3 center = new Vector3((a.x + a.y) / 2f, floorY + 2f, 0f);
            Gizmos.DrawCube(center, new Vector3(a.y - a.x, 4f, 0.1f));
        }
    }
}