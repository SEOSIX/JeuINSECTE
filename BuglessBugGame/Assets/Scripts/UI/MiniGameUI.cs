using System;
using System.Collections;
using System.Collections.Generic;
using GamePlayCore;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class MiniGameUI : MonoBehaviour
{
    [Header("Type")]
    [SerializeField] private InsectData.TypeMiniGame miniGameType;
    [SerializeField] private InsectData.TypeCatch catchType;
    
    [Header("References")]
    [SerializeField] private TextMeshProUGUI tryCountTxt;
    [SerializeField] public RectTransform insectIconRect;
    [SerializeField] private UILineDrawer lineDrawer;
    [SerializeField] private RectTransform drawingArea;
    [SerializeField] private Canvas canvas;
    [SerializeField] public RectTransform[] hideSpot;
    [SerializeField] public Slider staminaPreview;
    [SerializeField] public GameObject loseInsectGo;

    [Header("Swipe Settings")]
    [SerializeField] private float swipeHitRadius = 40f;
    
    [Header("Net Animation")]
    [SerializeField] private RectTransform netImage;
    [SerializeField] private float netDuration = 0.6f;
    [SerializeField] private float netWaitAfterAnim = 0.5f;
    [SerializeField] private float netStartAngleX = 90f;
    [SerializeField] private Vector3 netStartScale;
    [SerializeField] private AnimationCurve netCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Header("Circle Settings")]
    [SerializeField] private float circleClosureThreshold = 50f;
    [SerializeField] private int minCirclePoints = 10;

    private MiniGameManager miniGameManager;
    private InsectData.TypeCatch typeCatch;

    private Canvas rootCanvas;
    private List<Vector2> currentPoints = new List<Vector2>();
    private List<Vector2> currentLocalPoints = new List<Vector2>();
    private bool isDrawing;
    private bool isCatching;
    
    public UILineDrawer LineDrawer => lineDrawer;
    public RectTransform DrawingArea => drawingArea;
    public BlockInsectAI blockAiMovements { get; private set; }

    [HideInInspector] public static int currentTryCount;
    public InsectBase aiMovements { get; private set; }
    public HideInsectAI hideAiMovements { get; private set; }
    public LineInsectAI lineAiMovements { get; private set; }
    public JumpingInsect jumpingAiMovements { get; private set; }

    public TextMeshProUGUI countTryText => tryCountTxt;

    public void Init(MiniGameManager manager, InsectData bug)
    {
        miniGameManager = manager;
        typeCatch = bug.typeCatch;
        rootCanvas = GameManager.instance.M_UI.journey._parentJourney.GetComponent<Canvas>();

        SetupMovements(bug.typeMiniGame);

        tryCountTxt.enabled = true;
        if (staminaPreview != null)
        {
            staminaPreview.maxValue = bug.insectBlockingData.staminaInsect;
            staminaPreview.value = staminaPreview.maxValue;
        }
    }
    private void SetupMovements(InsectData.TypeMiniGame type)
    {
        hideAiMovements = null;
        lineAiMovements = null;
        jumpingAiMovements = null;
        aiMovements = null;

        switch (type)
        {
            case InsectData.TypeMiniGame.Hider:
                hideAiMovements = GetComponent<HideInsectAI>();
                aiMovements = hideAiMovements;
                break;

            case InsectData.TypeMiniGame.Line:
                lineAiMovements = GetComponent<LineInsectAI>();
                aiMovements = lineAiMovements;
                break;

            case InsectData.TypeMiniGame.Jumper:
                jumpingAiMovements = GetComponent<JumpingInsect>();
                aiMovements = jumpingAiMovements;
                break;
            
            case InsectData.TypeMiniGame.Block:
                blockAiMovements = GetComponent<BlockInsectAI>();
                aiMovements = blockAiMovements;
                break;
        }

        if (aiMovements == null)
            Debug.LogWarning($"MiniGameUI : aucune IA trouvée pour le type {type}", this);
    }

    private void Update()
    {
        if (isCatching) return;
        if (aiMovements != null && aiMovements.isHidden) return;
        HandleInput();
        tryCountTxt.text = $"essais restant : {currentTryCount}";
    }

    private void HandleInput()
    {
        Pointer pointer = Pointer.current;
        if (pointer == null) return;

        Vector2 screenPos = pointer.position.ReadValue();
        bool pressed = pointer.press.isPressed;

        if (pressed)
        {
            if (!isDrawing) StartInput(screenPos);
            else AddPoint(screenPos);
        }
        else if (isDrawing)
        {
            EndInput();
        }
    }

    private void StartInput(Vector2 startScreenPos)
    {
        isDrawing = true;
        currentPoints.Clear();
        currentLocalPoints.Clear();

        currentPoints.Add(startScreenPos);
        AppendLocalPoint(startScreenPos);

        lineDrawer.BeginLine(currentLocalPoints[0]);
    }

    private void EndInput()
    {
        isDrawing = false;
        if (lineDrawer.CurrentDrawMode == UILineDrawer.DrawMode.StraightLine)
            return;

        switch (typeCatch)
        {
            case InsectData.TypeCatch.DrawCircle:
                CheckCircle();
                break;
            case InsectData.TypeCatch.Swipe:
                CheckSwipe();
                break;
        }

        ResetDrawing();
    }

    private void AddPoint(Vector2 screenPos)
    {
        currentPoints.Add(screenPos);
        AppendLocalPoint(screenPos);

        lineDrawer.SetPoints(currentLocalPoints);
    }

    private void AppendLocalPoint(Vector2 screenPos)
    {
        Camera cam = rootCanvas.renderMode ==
                     RenderMode.ScreenSpaceOverlay ? null : rootCanvas.worldCamera;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            drawingArea, screenPos, cam, out Vector2 localPoint);

        currentLocalPoints.Add(localPoint);
    }

    public void ResetDrawing()
    {
        isDrawing = false;
        currentPoints.Clear();
        currentLocalPoints.Clear();
        lineDrawer.ClearPoints();
    }

    private void CheckFail()
    {
        if (miniGameManager.loseCoroutine != null) return;

        currentTryCount--;
        tryCountTxt.text = $"essais restant : {currentTryCount}";
        if (currentTryCount <= 0)
        {
            tryCountTxt.enabled = false;
            Fail();
        }
    }

    #region DrawCircle

    private void CheckCircle()
    {
        if (typeCatch != InsectData.TypeCatch.DrawCircle) return;

        if (currentPoints.Count < minCirclePoints || insectIconRect == null)
        {
            CheckFail();
            ResetDrawing();
            return;
        }

        float distStartEnd = Vector2.Distance(currentPoints[0], currentPoints[^1]);
        if (distStartEnd > circleClosureThreshold)
        {
            CheckFail();
            ResetDrawing();
            return;
        }

        Vector2 insectScreenPos = insectIconRect.position;

        if (IsPointInsidePolygon(insectScreenPos, currentPoints))
            StartCoroutine(NetCatchCoroutne());
        else
        {
            CheckFail();
            ResetDrawing();
        }
    }

    private bool IsPointInsidePolygon(Vector2 point, List<Vector2> polygon)
    {
        bool inside = false;
        int j = polygon.Count - 1;

        for (int i = 0; i < polygon.Count; i++)
        {
            if ((polygon[i].y > point.y) != (polygon[j].y > point.y) &&
                point.x < (polygon[j].x - polygon[i].x) * (point.y - polygon[i].y) / (polygon[j].y - polygon[i].y) + polygon[i].x)
            {
                inside = !inside;
            }
            j = i;
        }
        return inside;
    }

    #endregion

    #region Swipe

    private void CheckSwipe()
    {
        if (typeCatch != InsectData.TypeCatch.Swipe) return;

        if (currentPoints.Count < 2 || insectIconRect == null)
        {
            ResetDrawing();
            CheckFail();
            return;
        }

        Vector2 insectScreenPos = insectIconRect.position;

        for (int i = 0; i < currentPoints.Count - 1; i++)
        {
            float dist = DistancePointToSegment(insectScreenPos, currentPoints[i], currentPoints[i + 1]);
            if (dist <= swipeHitRadius)
            {
                Success();
                return;
            }
        }
        CheckFail();
    }

    private float DistancePointToSegment(Vector2 point, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float sqrLen = ab.sqrMagnitude;
        if (sqrLen == 0f) return Vector2.Distance(point, a);

        float t = Mathf.Clamp01(Vector2.Dot(point - a, ab) / sqrLen);
        Vector2 projection = a + t * ab;
        return Vector2.Distance(point, projection);
    }

    #endregion

    #region FeedBack

    private IEnumerator NetCatchCoroutne()
    {
        isCatching = true;
        ResetDrawing();

        if (aiMovements != null) aiMovements.enabled = false;
        
        netImage.gameObject.SetActive(true);
        netImage.position = insectIconRect.position;

        float t = 0f;
        while (t < netDuration)
        {
            t +=  Time.deltaTime;
            float k = netCurve.Evaluate(Mathf.Clamp01(t / netDuration));
            float targetAlpha = 1f;

            netImage.localRotation = Quaternion.Euler(Mathf.Lerp(netStartAngleX, 0f, k), 0f, 45f);
            netImage.localScale = Vector3.Lerp(netStartScale, new Vector3(0.65f, 0.65f, 0.65f), k);

            Image alphaNet = netImage.GetComponent<Image>();
            float startAlpha = 0.25f;
            float newAlpha = Mathf.Lerp(startAlpha, targetAlpha, k);
            
            Color newColor = alphaNet.color;
            newColor.a = newAlpha;
            alphaNet.color = newColor;
            yield return null;
        }

        yield return new WaitForSeconds(netWaitAfterAnim);
        netImage.gameObject.SetActive(false);
        Success();
    }
    #endregion

    private void Success() => miniGameManager?.OnMiniGameSuccess();
    private void Fail() => miniGameManager?.OnMiniGameFailed();
}