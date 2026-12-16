using UnityEngine;

public class FallingTileGame : MonoBehaviour
{
    [SerializeField] PlatformManager platforms;
    [SerializeField] PlayerMovement[] blobs;
    [SerializeField] float spawnHeight = 1.5f;

    void Awake()
    {
        PlaceOnCorners();
    }

    void PlaceOnCorners()
    {
        float far = (platforms.size - 1) * platforms.spacing;

        Vector3[] corners = new Vector3[4];
        corners[0] = new Vector3(0f, spawnHeight, 0f);
        corners[1] = new Vector3(far, spawnHeight, far);
        corners[2] = new Vector3(far, spawnHeight, 0f);
        corners[3] = new Vector3(0f, spawnHeight, far);

        Vector3 center = new Vector3(far / 2f, spawnHeight, far / 2f);

        for (int i = 0; i < blobs.Length && i < corners.Length; i++)
        {
            blobs[i].transform.position = corners[i];
            blobs[i].transform.rotation = Quaternion.LookRotation(center - corners[i]);
        }
    }
}