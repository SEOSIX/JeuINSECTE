using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public class UILineDrawer : Graphic
{
    public enum DrawMode
    {
        Freehand,
        StraightLine
    }

    [Header("Mode")]
    [SerializeField] private DrawMode drawMode = DrawMode.Freehand;

    [Header("Settings")]
    [SerializeField] private float lineThickness = 8f;
    [SerializeField] private float maxLineLength = 1300f;
    [SerializeField] private float fadeDuration = 0.4f;
    [SerializeField] private Color invalidColor = Color.red;

    [Header("Trail & Smoothness")]
    [Tooltip("Nombre de subdivisions entre chaque point pour lisser les courbes")]
    [Range(1, 12)]
    [SerializeField] private int curveSubdivisions = 5;
    [Tooltip("Pourcentage de la longueur du trail qui s'estompe en alpha à l'arrière (0 = aucun, 0.5 = moitié arrière)")]
    [Range(0f, 1f)]
    [SerializeField] private float tailFadeRatio = 0.35f;
    [Tooltip("Distance minimale en pixels entre deux points capturés")]
    [SerializeField] private float minPointDistance = 4f;

    private readonly List<Vector2> points = new List<Vector2>();
    private readonly List<Vector2> smoothedPoints = new List<Vector2>();
    private readonly List<float> cumulativeDistances = new List<float>();
    private float currentLength = 0f;
    private Color normalColor;
    private bool isInvalid;


    private struct FadingSegment
    {
        public Vector2 start;
        public Vector2 end;
        public float alpha;
    }

    private readonly List<FadingSegment> fadingSegments = new List<FadingSegment>();

    public DrawMode CurrentDrawMode
    {
        get => drawMode;
        set => drawMode = value;
    }

    public float CurrentLength => currentLength;
    public float MaxLineLength => maxLineLength;
    public bool IsAtMaxLength => currentLength >= maxLineLength;

    public bool HasActiveLine => points.Count >= 2;
    public Vector2 ActiveStart => points.Count >= 2 ? points[0] : Vector2.zero;
    public Vector2 ActiveEnd => points.Count >= 2 ? points[points.Count - 1] : Vector2.zero;
    
    protected override void Awake()
    {
        base.Awake();
        normalColor = color;
    }


    private void Update()
    {
        if (fadingSegments.Count == 0) return;

        for (int i = fadingSegments.Count - 1; i >= 0; i--)
        {
            FadingSegment seg = fadingSegments[i];
            seg.alpha -= Time.deltaTime / fadeDuration;

            if (seg.alpha <= 0f)
                fadingSegments.RemoveAt(i);
            else
                fadingSegments[i] = seg;
        }

        SetVerticesDirty();
    }

    public void BeginLine(Vector2 startPoint)
    {
        if (drawMode == DrawMode.StraightLine && points.Count >= 2)
        {
            fadingSegments.Add(new FadingSegment
            {
                start = points[0],
                end = points[points.Count - 1],
                alpha = 1f
            });
        }

        points.Clear();
        points.Add(startPoint);
        currentLength = 0f;
        SetVerticesDirty();
    }
    
    public void SetInvalid(bool invalid)
    {
        if (isInvalid == invalid) return;
        isInvalid = invalid;
        color = invalid ? invalidColor : normalColor;
    }

    public void SetPoints(List<Vector2> newPoints)
    {
        if (newPoints == null || newPoints.Count == 0)
        {
            points.Clear();
            currentLength = 0f;
            SetVerticesDirty();
            return;
        }

        if (drawMode == DrawMode.StraightLine)
        {
            UpdateStraightLine(newPoints[0], newPoints[newPoints.Count - 1]);
            return;
        }

        points.Clear();
        currentLength = 0f;

        foreach (var p in newPoints)
        {
            AddTrailPoint(p);
        }

        SetVerticesDirty();
    }

    public bool AddPoint(Vector2 newPoint)
    {
        if (drawMode == DrawMode.StraightLine)
        {
            Vector2 start = points.Count > 0 ? points[0] : newPoint;
            UpdateStraightLine(start, newPoint);
            return true;
        }

        bool added = AddTrailPoint(newPoint);
        if (added)
            SetVerticesDirty();

        return true;
    }

    private void UpdateStraightLine(Vector2 start, Vector2 target)
    {
        Vector2 delta = target - start;
        float dist = delta.magnitude;

        Vector2 end = dist > maxLineLength
            ? start + delta.normalized * maxLineLength
            : target;

        currentLength = Mathf.Min(dist, maxLineLength);

        points.Clear();
        points.Add(start);
        points.Add(end);

        SetVerticesDirty();
    }

    private bool AddTrailPoint(Vector2 newPoint)
    {
        if (points.Count == 0)
        {
            points.Add(newPoint);
            return true;
        }

        Vector2 last = points[points.Count - 1];
        float segmentLength = Vector2.Distance(last, newPoint);
        if (segmentLength < minPointDistance)
            return false;

        points.Add(newPoint);
        currentLength += segmentLength;

        while (currentLength > maxLineLength && points.Count >= 2)
        {
            float firstSegLen = Vector2.Distance(points[0], points[1]);
            float excess = currentLength - maxLineLength;

            if (firstSegLen <= excess)
            {
                points.RemoveAt(0);
                currentLength -= firstSegLen;
            }
            else
            {
                float t = excess / firstSegLen;
                points[0] = Vector2.Lerp(points[0], points[1], t);
                currentLength = maxLineLength;
                break;
            }
        }

        return true;
    }

    public void ClearPoints()
    {
        points.Clear();
        smoothedPoints.Clear();
        fadingSegments.Clear();
        currentLength = 0f;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        int vertIndex = 0;
        foreach (var faded in fadingSegments)
        {
            Color c = color;
            c.a *= faded.alpha;
            DrawSingleSegment(vh, faded.start, faded.end, vertIndex, c);
            vertIndex += 4;
        }

        if (points.Count < 2) return;

        if (drawMode == DrawMode.StraightLine || points.Count == 2 || curveSubdivisions <= 1)
        {
            DrawContinuousRibbon(vh, points, vertIndex, applyTrailFade: drawMode == DrawMode.Freehand);
            return;
        }

        BuildSmoothedPoints();
        DrawContinuousRibbon(vh, smoothedPoints, vertIndex, applyTrailFade: true);
    }

    private void BuildSmoothedPoints()
    {
        smoothedPoints.Clear();
        int count = points.Count;

        for (int i = 0; i < count - 1; i++)
        {
            Vector2 p0 = i == 0 ? points[i] : points[i - 1];
            Vector2 p1 = points[i];
            Vector2 p2 = points[i + 1];
            Vector2 p3 = (i + 2 < count) ? points[i + 2] : points[i + 1];

            for (int step = 0; step < curveSubdivisions; step++)
            {
                float t = step / (float)curveSubdivisions;
                smoothedPoints.Add(CatmullRom(p0, p1, p2, p3, t));
            }
        }

        smoothedPoints.Add(points[count - 1]);
    }

    private static Vector2 CatmullRom(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
    {
        float t2 = t * t;
        float t3 = t2 * t;

        return 0.5f * (
            (2f * p1) +
            (-p0 + p2) * t +
            (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
            (-p0 + 3f * p1 - 3f * p2 + p3) * t3
        );
    }

    private void DrawContinuousRibbon(VertexHelper vh, List<Vector2> ribbonPoints, int startVertIndex, bool applyTrailFade)
    {
        int count = ribbonPoints.Count;
        if (count < 2) return;
        
        cumulativeDistances.Clear();
        cumulativeDistances.Add(0f);
        float totalLen = 0f;

        for (int i = 1; i < count; i++)
        {
            totalLen += Vector2.Distance(ribbonPoints[i - 1], ribbonPoints[i]);
            cumulativeDistances.Add(totalLen);
        }

        if (totalLen < 0.001f) return;

        float halfWidth = lineThickness * 0.5f;
        int vIdx = startVertIndex;

        for (int i = 0; i < count; i++)
        {
            Vector2 tangent;
            if (i == 0)
                tangent = (ribbonPoints[1] - ribbonPoints[0]).normalized;
            else if (i == count - 1)
                tangent = (ribbonPoints[count - 1] - ribbonPoints[count - 2]).normalized;
            else
            {
                Vector2 dirA = (ribbonPoints[i] - ribbonPoints[i - 1]).normalized;
                Vector2 dirB = (ribbonPoints[i + 1] - ribbonPoints[i]).normalized;
                tangent = (dirA + dirB).normalized;
                if (tangent.sqrMagnitude < 0.001f) tangent = dirB;
            }

            Vector2 normal = new Vector2(-tangent.y, tangent.x) * halfWidth;

            float normalizedPos = cumulativeDistances[i] / totalLen;
            float alphaMultiplier = 1f;

            if (applyTrailFade && tailFadeRatio > 0f)
            {
                alphaMultiplier = Mathf.Clamp01(normalizedPos / tailFadeRatio);
                alphaMultiplier = alphaMultiplier * alphaMultiplier * (3f - 2f * alphaMultiplier);
            }

            Color vColor = color;
            vColor.a *= alphaMultiplier;

            UIVertex leftVert = UIVertex.simpleVert;
            leftVert.color = vColor;
            leftVert.position = ribbonPoints[i] - normal;
            vh.AddVert(leftVert);

            UIVertex rightVert = UIVertex.simpleVert;
            rightVert.color = vColor;
            rightVert.position = ribbonPoints[i] + normal;
            vh.AddVert(rightVert);

            if (i > 0)
            {
                int prevLeft = vIdx - 2;
                int prevRight = vIdx - 1;
                int currLeft = vIdx;
                int currRight = vIdx + 1;

                vh.AddTriangle(prevLeft, currLeft, currRight);
                vh.AddTriangle(prevLeft, currRight, prevRight);
            }

            vIdx += 2;
        }
    }

    private void DrawSingleSegment(VertexHelper vh, Vector2 a, Vector2 b, int startIndex, Color segColor)
    {
        if (Vector2.SqrMagnitude(b - a) < 0.001f) return;

        Vector2 dir = (b - a).normalized;
        Vector2 normal = new Vector2(-dir.y, dir.x) * (lineThickness * 0.5f);

        UIVertex vertex = UIVertex.simpleVert;
        vertex.color = segColor;

        vertex.position = a - normal;
        vh.AddVert(vertex);

        vertex.position = a + normal;
        vh.AddVert(vertex);

        vertex.position = b + normal;
        vh.AddVert(vertex);

        vertex.position = b - normal;
        vh.AddVert(vertex);

        vh.AddTriangle(startIndex, startIndex + 1, startIndex + 2);
        vh.AddTriangle(startIndex + 2, startIndex + 3, startIndex);
    }
}