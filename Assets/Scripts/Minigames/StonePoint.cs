using UnityEngine;

// Sits on the rock prefab (or an empty on the beach). It lists where a bot can jump to from here.
public class StonePoint : MonoBehaviour
{
    public StonePoint[] next;

    // lines in the Scene view, so the paths can be checked while placing
    void OnDrawGizmos()
    {
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, 0.5f);

        if (next == null)
        {
            return;
        }
        for (int i = 0; i < next.Length; i++)
        {
            if (next[i] != null)
            {
                Gizmos.DrawLine(transform.position, next[i].transform.position);
            }
        }
    }
}
