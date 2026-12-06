using System.Collections;
using UnityEngine;

// Шығу есігі: монстрлар өлгенде шам жасыл болып, есік жоғары көтеріледі.
public class ExitGate : MonoBehaviour
{
    public Transform door;
    public Renderer lamp;
    public Material lampOpen;
    public float openHeight = 4.5f;
    public float openTime = 1.2f;

    bool open;

    void Start()
    {
        LevelRunner.MonstersChanged += Check;
        Check();
    }

    void OnDestroy()
    {
        LevelRunner.MonstersChanged -= Check;
    }

    void Check()
    {
        if (open || LevelRunner.Current == null || !LevelRunner.Current.ExitOpen) return;
        open = true;
        if (lamp != null && lampOpen != null) lamp.sharedMaterial = lampOpen;
        if (door != null) StartCoroutine(Open());
    }

    IEnumerator Open()
    {
        Vector3 from = door.localPosition;
        Vector3 to = from + Vector3.up * openHeight;
        for (float t = 0f; t < openTime; t += Time.deltaTime)
        {
            door.localPosition = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / openTime));
            yield return null;
        }
        door.localPosition = to;
    }
}
