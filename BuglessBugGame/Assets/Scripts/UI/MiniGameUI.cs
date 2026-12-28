using System;
using System.Collections;
using System.Collections.Generic;
using System.Numerics;
using GamePlayCore;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Matrix4x4 = UnityEngine.Matrix4x4;
using Quaternion = UnityEngine.Quaternion;
using Vector2 = UnityEngine.Vector2;
using Vector3 = UnityEngine.Vector3;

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
    [SerializeField] private GameObject tutoPrefab;
    [SerializeField] private TextMeshProUGUI countdownText;
    [SerializeField] private int loopCountTuto = 2;

    [Header("Swipe Settings")]
    [SerializeField] private float flipDeadZone = 10f;
    [SerializeField] private RectTransform swipeSprite;
    [SerializeField] private RectTransform swipeTargetSprite;
    [SerializeField] private float rotationOffset;
    [SerializeField] private float rotationSmooth;

    [Header("Net Line")] 
    [SerializeField] private float netLineLength;
    [SerializeField] private float netLineForwardOffset = 0f;
    [SerializeField] private float insectDetectRadius;

    private Vector2 lastDirectionPoint;
    private float targetAngle;
    
    
    [Header("Net Animation")]
    [SerializeField] private GameObject netImage;
    [SerializeField] private float netDuration = 0.6f;
    [SerializeField] private float netWaitAfterAnim = 0.5f;
    [SerializeField] private AnimationCurve netCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    
    private RectTransform netStartPosition;

    [Header("Circle Settings")]
    [SerializeField] private float circleClosureThreshold = 50f;
    [SerializeField] private int minCirclePoints = 10;
    
    [Header("MiniGame Area")]
    [SerializeField] private Vector2 playAreaCenter = Vector2.zero;
    [SerializeField] private Vector2 playAreaSize = new Vector2(1000f, 600f);
    
    [Header("Gizmos")]
    [SerializeField] private bool showGizmos = true;
    [SerializeField] private Color insectGizmoColor = Color.green;
    [SerializeField] private Color lineGizmoColor = Color.yellow;
    [SerializeField] private Color arrowGizmoColor = Color.red;
    [SerializeField] private Color playAreaGizmoColor;

    private MiniGameManager miniGameManager;
    private InsectData.TypeCatch typeCatch;
    private InsectData.TypeMiniGame typeMiniGame;

    private Canvas rootCanvas;
    private List<Vector2> currentPoints = new List<Vector2>();
    private List<Vector2> currentLocalPoints = new List<Vector2>();
    private bool isDrawing;
    private bool isCatching;
    private float lastLocalY;
    private bool isInputLock;

    private Vector2 insectScreenPos;
    private Vector2 swipeForward;
    private Vector2 forwardRefPoint;
    private Vector2 prevNetPos;
    private Vector2 prevInsectPos;

    [HideInInspector] public static int currentTryCount;
    //Insect AI types
    public InsectBase aiMovements { get; private set; }
    public HideInsectAI hideAiMovements { get; private set; }
    public LineInsectAI lineAiMovements { get; private set; }
    public JumpingInsect jumpingAiMovements { get; private set; }
    public FlyingAI flyingAiMovements { get; private set; }
    public BlockInsectAI blockAiMovements { get; private set; }
    
    private InsectStamina currentStamina;
    
    private Vector2 InsectLocalPos => drawingArea.InverseTransformPoint(insectIconRect.position);
    public UILineDrawer LineDrawer => lineDrawer;
    public Rect PlayArea => new Rect(playAreaCenter - playAreaSize * 0.5f, playAreaSize);
    private RectTransform RootRect => (RectTransform)transform;

    public bool IsDrawing => isDrawing;
    private bool IsInsectHidden => aiMovements != null && aiMovements.isHidden;
    
    private Camera UICam =>
        rootCanvas != null && rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? rootCanvas.worldCamera
            : null;
    
    private void OnValidate()
    {
        playAreaSize = Vector2.Max(playAreaSize, Vector2.one * 10f);
    }

    public void Init(MiniGameManager manager, InsectData bug)
    {
        StartCoroutine(gameObject.GetComponent<TutorialMiniGame>().Tutorial(bug, manager));
        
        miniGameManager = manager;
        typeCatch = bug.typeCatch;
        miniGameType = bug.typeMiniGame;
        isInputLock = false;
        rootCanvas = GameManager.instance.M_UI.journey._parentJourney.GetComponent<Canvas>();
        if (netImage != null)
            netImage.GetComponent<Animator>().enabled = false;

        currentTryCount = bug.tryCount;
        
        tryCountTxt.text = $"essais restant : {currentTryCount}";

        if (currentStamina != null) currentStamina.OnChanged -= RefreshStaminaUI;

        currentStamina = GetComponent<InsectStamina>();
        bool hasStamina = currentStamina != null && staminaPreview != null 
                                                 && bug.insectBlockingData.staminaInsect > 0f;

        if (staminaPreview != null)
            staminaPreview.gameObject.SetActive(hasStamina);

        if (hasStamina)
        {
            staminaPreview.maxValue = bug.insectBlockingData.staminaInsect;
            staminaPreview.value = staminaPreview.maxValue;
            currentStamina.OnChanged += RefreshStaminaUI;
        }
    }
    
    
    public void SetupMovements(InsectData.TypeMiniGame type)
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
            
            case InsectData.TypeMiniGame.Flying :
                flyingAiMovements = GetComponent<FlyingAI>();
                aiMovements = flyingAiMovements;
                break;
            
            case InsectData.TypeMiniGame.Block:
                blockAiMovements = GetComponent<BlockInsectAI>();
                aiMovements = blockAiMovements;
                break;
        }

        if (aiMovements == null)
            Debug.LogWarning($"aucune IA trouvée pour le type {type}", this);
    }

    private void Update()
    {
        if (isCatching) return;
        HandleInput();
    }

    private void RefreshStaminaUI(float current, float max)
    {
        staminaPreview.maxValue = max;
        staminaPreview.value = current;
    }

    private void OnDisable()
    {
        if (currentStamina != null) currentStamina.OnChanged -= RefreshStaminaUI;
    }
    
    #region MiniGameInputDraw

     private void HandleInput()
    {
        Pointer pointer = Pointer.current;
        if (pointer == null) return;

        Vector2 screenPos = pointer.position.ReadValue();
        bool pressed = pointer.press.isPressed;

        if (isInputLock)
        {
            if (!pressed) isInputLock = false;
            return;
        }

        if (pressed)
        {
            if (!isDrawing)
            {
                if (!IsInPlayArea(screenPos)) return;
                StartInput(screenPos);
            }
            else
                AddPoint(ClampToPlayArea(screenPos));
            
        }
        else if (isDrawing)
            EndInput();
    }

    private void StartInput(Vector2 startScreenPos)
    {
        isDrawing = true;
        currentPoints.Clear();
        currentLocalPoints.Clear();

        currentPoints.Add(startScreenPos);
        AppendLocalPoint(startScreenPos);
        lineDrawer.SetInvalid(IsInsectHidden);

        if (UseNetSprite())
        {
            ShowSwipeSprite(currentLocalPoints[0]);
            BeginNetLine(currentLocalPoints[0]);
        }
        else
        {
            LineDrawer.BeginLine(currentLocalPoints[0]);
        }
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
        }
        ResetDrawing();
    }

    private void AddPoint(Vector2 screenPos)
    {
        currentPoints.Add(screenPos);
        AppendLocalPoint(screenPos);
        lineDrawer.SetInvalid(IsInsectHidden);

        if (UseNetSprite())
        {
            UpdateSwipeSprite(currentLocalPoints[^1]);
        }
        else
        {
            LineDrawer.SetPoints(currentLocalPoints);
        }
        if(typeCatch == InsectData.TypeCatch.Swipe)
            CheckNetLine();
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
        lineDrawer.SetInvalid(false);
        if(swipeSprite != null) swipeSprite.gameObject.SetActive(false);
    }

    private void CheckFail()
    {
        if (IsInsectHidden) return;
        if (miniGameManager == null || miniGameManager.loseCoroutine != null) return;
        
        bool usesStaminaTimer = currentStamina != null && currentStamina.IsRunning;
        if (usesStaminaTimer && !currentStamina.IsDepleted)
            return;

        currentTryCount--;
        if (tryCountTxt != null)
            tryCountTxt.text = $"essais restant : {currentTryCount}";

        if (currentTryCount <= 0)
        {
            if (tryCountTxt != null)
                tryCountTxt.enabled = false;
            Fail();
        }
    }
    
    private bool IsInPlayArea(Vector2 screenPos)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(RootRect, screenPos, UICam, out Vector2 local);
        return PlayArea.Contains(local);
    }
    
    
    private Vector2 ClampToPlayArea(Vector2 screenPos)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(RootRect, screenPos, UICam, out Vector2 local);

        Rect r = PlayArea;
        local.x = Mathf.Clamp(local.x, r.xMin, r.xMax);
        local.y = Mathf.Clamp(local.y, r.yMin, r.yMax);

        Vector3 world = RootRect.TransformPoint(local);
        return RectTransformUtility.WorldToScreenPoint(UICam, world);
    }
    
    #endregion
    
    #region Swipe Sprite

    private void ShowSwipeSprite(Vector2 localPos)
    {
        swipeSprite.gameObject.SetActive(true);
        swipeSprite.localPosition = localPos;
        lastDirectionPoint = localPos;
    }

    private void BeginNetLine(Vector2 netLocalPos)
    {
        swipeForward = Vector2.zero;
        forwardRefPoint = netLocalPos;
        prevNetPos = netLocalPos;
        prevInsectPos = insectIconRect != null ? InsectLocalPos : netLocalPos;
    }

    private void UpdateSwipeSprite(Vector2 localPos)
    {
        swipeSprite.localPosition = localPos;

        Vector2 delta = localPos - lastDirectionPoint;
        if (delta.magnitude >= flipDeadZone)
        {
            targetAngle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg + rotationOffset;
            lastDirectionPoint = localPos;
        }

        RectTransform target = swipeTargetSprite != null ? swipeTargetSprite : swipeSprite;
        Quaternion goal = Quaternion.Euler(0f, 0f, targetAngle);
        target.localRotation = rotationSmooth <= 0f ? goal : 
            Quaternion.Slerp(target.localRotation, goal, Time.deltaTime * rotationSmooth);
        float currentRad = (target.localEulerAngles.z - rotationOffset) * Mathf.Deg2Rad;
        swipeForward = new Vector2(Mathf.Cos(currentRad), Mathf.Sin(currentRad));
    }

    private bool UseNetSprite() =>
        swipeSprite != null
        && lineDrawer.CurrentDrawMode != UILineDrawer.DrawMode.StraightLine
        && (typeCatch == InsectData.TypeCatch.Swipe
            || miniGameType == InsectData.TypeMiniGame.Line);

    #endregion

    #region DrawCircle

    private void CheckCircle()
    {
        if (typeCatch != InsectData.TypeCatch.DrawCircle) return;

        if (currentLocalPoints.Count < minCirclePoints || insectIconRect == null)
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
        
        if (IsInsectHidden)
        {
            CheckFail();
            ResetDrawing();
            return;
        }


        Vector2 insectPos = InsectLocalPos;
        if (IsPointInsidePolygon(insectPos, currentLocalPoints))
        {
            StartCoroutine(NetCatchCoroutine());
        }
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
    
    private void CheckNetLine()
    {
        if (insectIconRect == null || currentLocalPoints.Count < 2) return;

        Vector2 netPos = currentLocalPoints[^1];
        Vector2 insectPos = InsectLocalPos;

        bool hit = false;
        if (swipeForward != Vector2.zero)
        {
            Vector2 forward = swipeForward;
            Vector2 side = new Vector2(-forward.y, forward.x);

            Vector2 prevLine = prevNetPos + forward * netLineForwardOffset;
            Vector2 curLine = netPos + forward * netLineForwardOffset;
        
            float prevForward = Vector2.Dot(prevInsectPos - prevLine, forward);
            float currentForward = Vector2.Dot(insectPos - curLine, forward);
            float lateral = Vector2.Dot(insectPos - curLine, side);

            bool crossFromFront = prevForward > 0f && currentForward <= 0f;
            bool insideLine = Mathf.Abs(lateral) <= netLineLength * 0.5f + insectDetectRadius;
        
            hit = crossFromFront && insideLine;
        }
    
        prevNetPos = netPos;
        prevInsectPos = insectPos;

        if (hit)
        {
            isInputLock = true;
            ResetDrawing();
            Success();
        }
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

    public IEnumerator NetCatchCoroutine()
    {
        isCatching = true;
        ResetDrawing();
        RectTransform imgRect = netImage.GetComponent<RectTransform>();

        if (aiMovements != null) aiMovements.enabled = false;
    
        netImage.gameObject.SetActive(true);
        Vector2 startPos = imgRect.anchoredPosition;
        Vector2 targetPos = insectIconRect.anchoredPosition;
        
        float startAlpha = 0.25f;
        float targetAlpha = 1f;

        float t = 0f;
        while (t < netDuration)
        {
            t += Time.deltaTime;
            float k = netCurve.Evaluate(Mathf.Clamp01(t / netDuration));
            imgRect.anchoredPosition = Vector2.Lerp(startPos, targetPos, k);

            yield return null;
        }
        
        netImage.GetComponent<Animator>().enabled = true;
        yield return new WaitForSeconds(netWaitAfterAnim);
        netImage.gameObject.SetActive(false);
        Success();
    }

    #endregion

    private void Success() => miniGameManager?.OnMiniGameSuccess();
    private void Fail() => miniGameManager?.OnMiniGameFailed();
    
    [ContextMenu("Play Area : adapter à la racine")]
    private void FitPlayAreaToRoot()
    {
        playAreaCenter = Vector2.zero;
        playAreaSize = RootRect.rect.size;
    }
    
    private void OnDrawGizmos()
    {
        if (!showGizmos || drawingArea == null) return;
        
        Matrix4x4 prev = Gizmos.matrix;
        Gizmos.matrix = RootRect.localToWorldMatrix;

        Vector3 c = playAreaCenter;
        Vector3 s = new Vector3(playAreaSize.x, playAreaSize.y, 0f);

        Color fill = playAreaGizmoColor; fill.a = 0.08f;
        Gizmos.color = fill;
        Gizmos.DrawCube(c, s);

        Gizmos.color = playAreaGizmoColor;
        Gizmos.DrawWireCube(c, s);

        Gizmos.matrix = prev;

        if (drawingArea == null) return;

        float scale = drawingArea.lossyScale.x;

        if (insectIconRect != null)
        {
            Gizmos.color = insectGizmoColor;
            Gizmos.DrawWireSphere(insectIconRect.position, insectDetectRadius * scale);
        }

        Vector3 center;
        Vector3 fwd;

        if (Application.isPlaying && isDrawing && swipeForward != Vector2.zero && currentLocalPoints.Count > 0)
        {
            center = drawingArea.TransformPoint(currentLocalPoints[^1]);
            fwd = drawingArea.TransformDirection(swipeForward).normalized;
        }
        else if (swipeSprite != null)
        {
            center = swipeSprite.position;
            fwd = swipeSprite.right;
        }
        else return;

        Vector3 side = new Vector3(-fwd.y, fwd.x, 0f);
        float half = netLineLength * 0.5f * scale;
        center += fwd * netLineForwardOffset * scale;

        if (Application.isPlaying && isDrawing && swipeForward != Vector2.zero && currentLocalPoints.Count > 0)
        {
            center = drawingArea.TransformPoint(currentLocalPoints[^1]);
            fwd = drawingArea.TransformDirection(swipeForward).normalized;
        }
        else if (swipeSprite != null)
        {
            RectTransform target = swipeTargetSprite != null ? swipeTargetSprite : swipeSprite;
            center = swipeSprite.position;
            fwd = Quaternion.Euler(0f, 0f, -rotationOffset) * target.right;
        }
        else return;
        Gizmos.color = lineGizmoColor;
        Gizmos.DrawLine(center - side * half, center + side * half);

        float len = half;
        Vector3 start = center + fwd * len;
        Gizmos.color = arrowGizmoColor;
        Gizmos.DrawLine(start, center);
        Gizmos.DrawLine(center, center + (fwd * 0.3f + side * 0.2f) * len);
        Gizmos.DrawLine(center, center + (fwd * 0.3f - side * 0.2f) * len);
    }
}