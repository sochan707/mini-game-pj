using UnityEngine;
using System.Collections.Generic;

public class PlatformManager : MonoBehaviour
{
    public int size = 5;
    public float spacing = 3f;
    public float tileSize = 2.5f; // width of one tile. spacing minus tileSize is the crack between tiles
    public Color[] colors = { Color.red, Color.blue, Color.yellow, Color.green };
    [SerializeField] Material[] platformMaterials;
    GameObject[] platforms;
    bool[] permanentGaps;
    Color[] platformColors;


    // Game UI
    public TMPro.TMP_Text label;
    public TMPro.TMP_Text missionCoundown;

    public float roundTime = 5f;
    public float roundTimeStep = 0.5f;
    public float minRoundTime = 2f;
    Color safe;
    float endTime;

    void Start()
    {
        NewRound();
    }

    void NewRound()
    {
        if (permanentGaps == null)
            permanentGaps = new bool[size * size];

        if (platforms != null)
        {
            foreach (var p in platforms) Destroy(p);
        }

        platforms = new GameObject[size * size];
        platformColors = new Color[size * size];
        for (int i = 0; i < platforms.Length; i++)
        {
            if (permanentGaps[i])
                continue;

            var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
            p.transform.localScale = new Vector3(tileSize, 0.5f, tileSize);
            p.transform.position = new Vector3(i % size * spacing, 0f, i / size * spacing);
            int colorIndex = Random.Range(0, colors.Length);
            platformColors[i] = colors[colorIndex];
            p.GetComponent<Renderer>().sharedMaterial = platformMaterials[colorIndex];
            platforms[i] = p;
        }

        // safe = platformColors[Random.Range(0, platformColors.Length)];
        List<int> remaining = new List<int>();
        for (int i = 0; i < platforms.Length; i++)
        {
            if (platforms[i] != null)
                remaining.Add(i);
        }

        safe = platformColors[remaining[Random.Range(0, remaining.Count)]];
        label.color = safe;
        endTime = Time.time + roundTime;
        Invoke(nameof(EndRound), roundTime);
    }

    public List<GameObject> GetActivePlatforms()
    {
        List<GameObject> active = new List<GameObject>();

        if (platforms == null)
            return active;

        foreach (GameObject platform in platforms)
        {
            if (platform != null && platform.activeInHierarchy)
                active.Add(platform);
        }

        return active;
    }

    public bool IsCountingDown()
    {
        return Time.time < endTime;
    }

    public float GetTimeLeft()
    {
        return endTime - Time.time;
    }

    public List<GameObject> GetSafePlatforms()
    {
        List<GameObject> safeTiles = new List<GameObject>();
        if (platforms == null) return safeTiles;

        for (int i = 0; i < platforms.Length; i++)
        {
            if (platforms[i] != null && platforms[i].activeInHierarchy && platformColors[i] == safe)
            {
                safeTiles.Add(platforms[i]);
            }
        }
        return safeTiles;
    }

    // the tile at this grid cell, or null when there is a hole
    public GameObject GetTile(int index)
    {
        if (platforms == null || platforms[index] == null || !platforms[index].activeInHierarchy)
        {
            return null;
        }
        return platforms[index];
    }

    public bool IsSafeCell(int index)
    {
        return GetTile(index) != null && platformColors[index] == safe;
    }

    // which grid cell a world position is in
    public int GetCellIndex(Vector3 position)
    {
        int x = Mathf.Clamp(Mathf.RoundToInt(position.x / spacing), 0, size - 1);
        int z = Mathf.Clamp(Mathf.RoundToInt(position.z / spacing), 0, size - 1);
        return z * size + x;
    }

    void EndRound()
    {
        for (int i = 0; i < platforms.Length; i++)
        {
            if (platforms[i] != null && platformColors[i] != safe) platforms[i].SetActive(false);
        }
        label.text = "Platform Removed";
        missionCoundown.text = "";
        List<int> remaining = new List<int>();
        for (int i = 0; i < platforms.Length; i++)
        {
            if (!permanentGaps[i] && platformColors[i] != safe)
                remaining.Add(i);
        }

        int gapCount = (remaining.Count == 0) ? 0 : Mathf.Max(1, Mathf.RoundToInt(remaining.Count * 0.15f));

        for (int n = 0; n < gapCount; n++)
        {
            int choice = Random.Range(0, remaining.Count);
            permanentGaps[remaining[choice]] = true;
            remaining.RemoveAt(choice);
        }
        roundTime -= roundTimeStep;
        if (roundTime < minRoundTime)
        {
            roundTime = minRoundTime;
        }

        Invoke(nameof(NewRound), 2f);
    }

    void Update()
    {
        if (Time.time < endTime)
        {
            label.text = "Stand on this color";
            missionCoundown.text = Mathf.CeilToInt(endTime - Time.time).ToString() + "  s" ;

        }
    }
}
