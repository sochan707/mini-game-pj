using TMPro;
using UnityEngine;
using UnityEngine.UI;

// A line at the top of the screen that shows the wave and every blob between start and finish.
// TsunamiGame adds it and it builds its own boxes, so the scene needs no setup.
public class RaceProgressBar : MonoBehaviour
{
    const float Width = 700f;

    PlayerMovement[] blobs;   // 0 is the player
    Transform wave;
    float startZ;
    float finishZ;
    RectTransform waveMarker;
    RectTransform[] blobMarkers;
    bool[] markerDead;        // true once the X is on the marker

    public void Setup(PlayerMovement[] racers, Transform tsunami, Transform finishLine)
    {
        blobs = racers;
        wave = tsunami;
        startZ = blobs[0].transform.position.z;
        finishZ = finishLine.position.z;

        GameObject canvasObject = new GameObject("Race Progress UI", typeof(Canvas), typeof(CanvasScaler));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -1;   // under the pause panel and the countdown
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        // below the mission box
        RectTransform line = NewBox(canvas.transform, "Line", new Vector2(Width, 14f), new Color(0f, 0f, 0f, 0.6f));
        line.anchorMin = new Vector2(0.5f, 1f);
        line.anchorMax = new Vector2(0.5f, 1f);
        line.anchoredPosition = new Vector2(0f, -185f);

        RectTransform finish = NewBox(line, "Finish", new Vector2(10f, 44f), Color.white);
        finish.anchoredPosition = new Vector2(Width / 2f, 0f);

        waveMarker = NewBox(line, "Wave", new Vector2(16f, 40f), new Color(0.1f, 0.5f, 1f));

        // from the last one down, so the player is drawn on top
        Sprite circle = MakeCircle();
        blobMarkers = new RectTransform[blobs.Length];
        markerDead = new bool[blobs.Length];
        for (int i = blobs.Length - 1; i >= 0; i--)
        {
            if (i == 0)
            {
                blobMarkers[i] = NewBox(line, "You", new Vector2(32f, 32f), new Color(0.2f, 0.85f, 0.25f));
                AddLabel(blobMarkers[i], "YOU", -32f, 24f);
            }
            else
            {
                blobMarkers[i] = NewBox(line, blobs[i].name, new Vector2(24f, 24f), new Color(0.9f, 0.2f, 0.2f));
            }
            blobMarkers[i].GetComponent<Image>().sprite = circle;
        }
    }

    void Update()
    {
        Place(waveMarker, wave.position.z);

        for (int i = 0; i < blobs.Length; i++)
        {
            // a drowned blob's marker stays where it died, so everyone sees how far it got
            if (!markerDead[i])
            {
                Place(blobMarkers[i], blobs[i].transform.position.z);
                if (blobs[i].IsDead())
                {
                    MarkDead(i);
                }
            }
        }
    }

    void MarkDead(int i)
    {
        markerDead[i] = true;
        blobMarkers[i].GetComponent<Image>().color = new Color(0.3f, 0.3f, 0.3f);
        AddLabel(blobMarkers[i], "X", 0f, 20f);
        // just above the wave box: behind the living blobs, but the wave does not cover it
        blobMarkers[i].SetSiblingIndex(waveMarker.GetSiblingIndex() + 1);
    }

    void Place(RectTransform marker, float z)
    {
        float progress = Mathf.InverseLerp(startZ, finishZ, z);
        marker.anchoredPosition = new Vector2(Mathf.Lerp(-Width / 2f, Width / 2f, progress), 0f);
    }

    RectTransform NewBox(Transform parent, string boxName, Vector2 size, Color color)
    {
        GameObject box = new GameObject(boxName, typeof(Image));
        box.transform.SetParent(parent, false);
        box.GetComponent<Image>().color = color;
        RectTransform rect = box.GetComponent<RectTransform>();
        rect.sizeDelta = size;
        return rect;
    }

    // a white dot drawn in code, so no image file is needed. The Image colour tints it
    Sprite MakeCircle()
    {
        const int Size = 64;
        float radius = Size / 2f;
        Texture2D texture = new Texture2D(Size, Size);

        for (int x = 0; x < Size; x++)
        {
            for (int y = 0; y < Size; y++)
            {
                float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(radius, radius));
                // fades over the last pixel, so the edge is smooth
                float alpha = Mathf.Clamp01(radius - distance);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        texture.Apply();

        return Sprite.Create(texture, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f));
    }

    void AddLabel(RectTransform parent, string text, float y, float fontSize)
    {
        GameObject label = new GameObject("Label", typeof(TextMeshProUGUI));
        label.transform.SetParent(parent, false);
        TMP_Text tmp = label.GetComponent<TMP_Text>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        label.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, y);
    }
}
