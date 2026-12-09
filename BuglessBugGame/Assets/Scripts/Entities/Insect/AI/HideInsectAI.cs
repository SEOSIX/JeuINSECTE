using System.Collections.Generic;
using GamePlayCore;
using UnityEngine;

public class HideInsectAI : InsectBase
{
    public enum AiState
    {
        Idle,
        InMovements,
        Hide,
        Catched
    }

    [Header("Cachette")]
    [SerializeField] private float arriveDistance = 5f;
    [SerializeField] private bool debugLogs = false;

    private const float IntervalPickChance = 1.5f;

    private AiState aiState;
    private RectTransform targetSpot;
    private RectTransform lastSpot;
    private RectTransform parentRect;
    private bool arrivedAtSpot;
    private float hideTimer;
    private float directionChangeTimer;
    private float currentVelocity;
    private Vector3 lastPosition;

    public AiState State => aiState;

    protected override void Init()
    {
        base.Init();

        parentRect = insectTransform.parent as RectTransform;
        directionChangeTimer = IntervalPickChance;
        lastPosition = insectTransform.position;
        aiState = AiState.InMovements;
    }

    private void FixedUpdate()
    {
        if (aiState == AiState.Catched || aiState == AiState.Idle)
            return;
        if (isFleeing)
        {
            if (aiState == AiState.Hide)
                StopHiding();
        }
        else
        {
            InsectMovements();
        }

        CheckPosition();
    }

    public override void InsectMovements()
    {
        if (aiState == AiState.Hide)
        {
            HideBehaviour();
            return;
        }

        directionChangeTimer -= Time.fixedDeltaTime;
        if (directionChangeTimer <= 0f)
        {
            directionChangeTimer = IntervalPickChance;

            float roll = Random.value;
            bool wantsToHide = roll < data.insectHideData.hideChance;

            if (wantsToHide && TryGetNearestSpot(out RectTransform spot))
            {
                StartHiding(spot);
                return;
            }

            if (debugLogs)
                Debug.Log($"[{name}] pas de cachette. roll={roll:F2} hideChance={data.insectHideData.hideChance}", this);

            if (Random.value < data.insectHideData.changeDirectionPercentage)
                direction = GetRandomDirection();
        }

        Move(direction * data.bugSpeed * Time.fixedDeltaTime);
        LimitToScreen();
        UpdateVelocity();
    }

    private void StartHiding(RectTransform spot)
    {
        targetSpot = spot;
        lastSpot = spot;
        arrivedAtSpot = false;
        //aiState = AiState.Hide;

        if (debugLogs)
            Debug.Log($"[{name}] va se cacher dans {spot.name}", this);
    }

    private void StopHiding()
    {
        aiState = AiState.InMovements;
        targetSpot = null;
        arrivedAtSpot = false;
        direction = GetRandomDirection();
        directionChangeTimer = IntervalPickChance;
    }

    private void HideBehaviour()
    {
        if (targetSpot == null)
        {
            StopHiding();
            return;
        }

        if (!arrivedAtSpot)
        {
            Vector2 toTarget = GetVectorToSpot(targetSpot);

            if (toTarget.magnitude <= arriveDistance)
            {
                arrivedAtSpot = true;
                hideTimer = data.insectHideData.hideTime;
                currentVelocity = 0f;

                if (debugLogs)
                    Debug.Log($"[{name}] arrivé, caché pendant {hideTimer}s", this);
            }
            else
            {
                Move(Vector2.ClampMagnitude(toTarget, data.bugSpeed * Time.fixedDeltaTime));
                UpdateVelocity();
            }
        }
        else
        {
            currentVelocity = 0f;
            hideTimer -= Time.fixedDeltaTime;

            if (hideTimer <= 0f)
                StopHiding();
        }
    }
    private bool TryGetNearestSpot(out RectTransform nearest)
    {
        nearest = null;

        RectTransform[] spots = miniGameManager?.currentMiniGameUI?.hideSpot;
        if (spots == null || spots.Length == 0)
            return false;

        bool canExcludeLast = spots.Length > 1;
        float best = float.MaxValue;

        foreach (RectTransform spot in spots)
        {
            if (spot == null) continue;
            if (canExcludeLast && spot == lastSpot) continue;

            float d = GetVectorToSpot(spot).sqrMagnitude;
            if (d < best)
            {
                best = d;
                nearest = spot;
            }
        }

        return nearest != null;
    }
    private Vector2 GetVectorToSpot(RectTransform spot)
    {
        if (parentRect == null)
            return spot.position - insectTransform.position;

        Vector3 spotLocal = parentRect.InverseTransformPoint(spot.position);
        Vector3 insectLocal = parentRect.InverseTransformPoint(insectTransform.position);
        return spotLocal - insectLocal;
    }
    private void Move(Vector2 delta)
    {
        insectTransform.anchoredPosition += delta;
    }

    private void UpdateVelocity()
    {
        currentVelocity = (insectTransform.position - lastPosition).magnitude / Time.fixedDeltaTime;
        lastPosition = insectTransform.position;
    }
}