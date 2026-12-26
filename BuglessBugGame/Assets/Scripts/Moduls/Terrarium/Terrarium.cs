using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using FMODUnity;

public class Terrarium : MonoBehaviour
{
    private static readonly List<Terrarium> active = new();

    [SerializeField] private RectTransform dropArea;
    [SerializeField] private Camera cam; // la caméra qui rend les terrariums
    [SerializeField] private Vector2 insectSize = new Vector2(40f, 40f);
    [SerializeField] private bool clampInside = true;
    [SerializeField] private EventReference vivSFX;

    private readonly List<Image> placedInsects = new();
    public IReadOnlyList<Image> PlacedInsects => placedInsects;

    private void Awake()
    {
        if (dropArea == null) dropArea = (RectTransform)transform;
        if (cam == null)
        {
            Canvas canvas = GetComponent<Canvas>();
            cam = canvas != null && canvas.worldCamera != null ? canvas.worldCamera : Camera.main;
        }
        if (cam == null) Debug.LogWarning("Terrarium : aucune caméra assignée", this);
    }

    private void OnEnable() => active.Add(this);
    private void OnDisable() => active.Remove(this);

    public static Terrarium FindAt(Vector2 screenPos)
    {
        Terrarium best = null;
        float bestDist = float.MaxValue;

        foreach (Terrarium t in active)
        {
            if (t.cam == null) continue;
            if (!RectTransformUtility.RectangleContainsScreenPoint(t.dropArea, screenPos, t.cam)) continue;

            float d = (t.dropArea.position - t.cam.transform.position).sqrMagnitude;
            if (d < bestDist) { bestDist = d; best = t; }
        }
        return best;
    }

    public bool Drop(InsectData insect, Vector2 screenPos)
    {
        if (insect == null || insect.insectIcon == null) return false;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(dropArea, screenPos, cam, out Vector2 local))
            return false;

        if (clampInside)
        {
            Rect r = dropArea.rect;
            Vector2 half = insectSize * 0.5f;
            local.x = r.width > insectSize.x ? Mathf.Clamp(local.x, r.xMin + half.x, r.xMax - half.x) : r.center.x;
            local.y = r.height > insectSize.y ? Mathf.Clamp(local.y, r.yMin + half.y, r.yMax - half.y) : r.center.y;
        }

        GameObject go = new GameObject(insect.name, typeof(RectTransform), typeof(Image));
        go.layer = gameObject.layer;

        RectTransform rt = (RectTransform)go.transform;
        rt.SetParent(dropArea, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = insectSize;
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;
        rt.localPosition = new Vector3(local.x, local.y, 0f);

        Image img = go.GetComponent<Image>();
        img.sprite = insect.insectIcon;
        img.preserveAspect = true;
        img.raycastTarget = false;

        placedInsects.Add(img);
        RuntimeManager.PlayOneShot(vivSFX);
        return true;
    }
}