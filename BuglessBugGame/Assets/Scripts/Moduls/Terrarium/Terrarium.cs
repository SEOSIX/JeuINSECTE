using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using FMODUnity;

public class Terrarium : MonoBehaviour
{
    private static readonly List<Terrarium> active = new();

    [SerializeField] private RectTransform dropArea;
    [SerializeField] private Transform insectParent;
    [SerializeField] private Camera cam;
    [SerializeField] private Vector2 insectSize = new Vector2(40f, 40f);
    [SerializeField] private bool clampInside = true;
    [SerializeField] private float worldSpawnDepth = 10f;
    [SerializeField] private EventReference vivSFX;

    private readonly List<GameObject> placedInsects = new();
    public IReadOnlyList<GameObject> PlacedInsects => placedInsects;

    private void Awake()
    {
        if (dropArea == null) dropArea = (RectTransform)transform;
        if (cam == null)
        {
            Canvas canvas = GetComponent<Canvas>();
            cam = canvas != null && canvas.worldCamera != null ? canvas.worldCamera : Camera.main;
        }
        if (cam == null) Debug.LogWarning("Terrarium: aucune caméra assignée", this);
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
        if (insect == null || insect.insectPrefab == null) return false;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(dropArea, screenPos, cam, out Vector2 local))
            return false;

        if (clampInside)
        {
            Rect r = dropArea.rect;
            Vector2 half = insectSize * 0.5f;
            local.x = r.width > insectSize.x ? Mathf.Clamp(local.x, r.xMin + half.x, r.xMax - half.x) : r.center.x;
            local.y = r.height > insectSize.y ? Mathf.Clamp(local.y, r.yMin + half.y, r.yMax - half.y) : r.center.y;
        }

        GameObject instance;

        Transform parent = insectParent != null ? insectParent : dropArea;

        if (insect.insectPrefab.GetComponent<RectTransform>() != null)
        {
            instance = Instantiate(insect.insectPrefab, parent, false);
            instance.name = insect.name;
            instance.layer = parent.gameObject.layer;

            RectTransform rt = (RectTransform)instance.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = insectSize;
            rt.localScale = Vector3.one;
            rt.localRotation = Quaternion.identity;
            rt.localPosition = new Vector3(local.x, local.y, 0f);

            foreach (Graphic graphic in instance.GetComponentsInChildren<Graphic>(true))
                graphic.raycastTarget = false;
        }
        else
        {
            if (cam == null) return false;

            Vector3 worldDropAreaPos = dropArea.TransformPoint(new Vector3(local.x, local.y, 0f));
            Vector3 screenClamped = RectTransformUtility.WorldToScreenPoint(cam, worldDropAreaPos);
            float depth = Mathf.Abs(cam.WorldToScreenPoint(dropArea.position).z);
            if (depth <= 0.01f) depth = worldSpawnDepth;

            Vector3 worldPos = cam.ScreenToWorldPoint(new Vector3(screenClamped.x, screenClamped.y, depth));

            float scaleFactor = Mathf.Max(0.01f, insectSize.x / 40f);
            instance = Instantiate(insect.insectPrefab, parent);
            instance.name = insect.name;
            instance.transform.position = worldPos;
            instance.transform.rotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one * scaleFactor;
        }

        placedInsects.Add(instance);
        return true;
    }
}