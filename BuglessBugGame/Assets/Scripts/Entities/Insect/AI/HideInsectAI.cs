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
    
    private float wavePhase;
    private float noiseSeed;
    private float speedCycleTimer;
    private Vector2 targetDirection;
    private Vector2 currentMoveDirection;

    public AiState State => aiState;
    private InsectHideData HideData => data.insectHideData;
    
    protected override void Init()
    {
        base.Init();

        parentRect = insectTransform.parent as RectTransform;
        directionChangeTimer = IntervalPickChance;
        lastPosition = insectTransform.position;

        noiseSeed = Random.Range(0f, 100f);
        wavePhase = Random.Range(0f, Mathf.PI * 2f);
        speedCycleTimer = Random.Range(0f, Mathf.Max(0.01f, HideData.speedCycleDuration));

        targetDirection = direction;
        currentMoveDirection = direction;

        aiState = AiState.InMovements;
        UpdateRotation(instant: true);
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

        UpdateRotation();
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

            if (Random.value < data.insectHideData.changeDirectionPercentage)
                targetDirection = GetRandomDirection();
        }
        direction = TurnTowards(direction, targetDirection, HideData.turnSpeed * Time.fixedDeltaTime);

        Vector2 moveDir = ApplyZigzag(direction, 1f, out float speedMult);
        currentMoveDirection = moveDir;

        Move(moveDir * data.bugSpeed * speedMult * Time.fixedDeltaTime);
        LimitToScreen();
        UpdateVelocity();
    }

    private void StartHiding(RectTransform spot)
    {
        targetSpot = spot;
        lastSpot = spot;
        arrivedAtSpot = false;
        aiState = AiState.Hide;
    }

    private void StopHiding()
    {
        aiState = AiState.InMovements;
        targetSpot = null;
        arrivedAtSpot = false;
        targetDirection = GetRandomDirection();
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
                hideTimer = HideData.hideTime;
                currentVelocity = 0f;
            }
            else
            {
                // il se dirige vers la cachette avec un normalized du Vector2 de la cachettte
                targetDirection = toTarget.normalized;
                direction = TurnTowards(direction, targetDirection, HideData.turnSpeed * Time.fixedDeltaTime);

                Vector2 moveDir = ApplyZigzag(direction, HideData.hideZigzagFactor, out float speedMult);
                currentMoveDirection = moveDir;

                float step = data.bugSpeed * speedMult * Time.fixedDeltaTime;
                step = Mathf.Min(step, toTarget.magnitude);
                Move(moveDir * step);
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
    
    private Vector2 ApplyZigzag(Vector2 baseDirection, float amplitudeFactor, out float speedMultiplier)
    {
        float speedVariation = 1f + (Mathf.PerlinNoise(Time.time * 0.8f, noiseSeed) - 0.5f) * 
            data.insectHideData.organicVariation;

        wavePhase += data.insectHideData.zigzagFrequency * speedVariation * Time.fixedDeltaTime;
        float waveAngle = Mathf.Sin(wavePhase) * data.insectHideData.zigzagAmplitude * amplitudeFactor;

        speedMultiplier = 1f;
        if (data.insectHideData.speedVariations != null && data.insectHideData.speedVariations.length > 0)
        {
            speedCycleTimer += Time.fixedDeltaTime;
            float t = Mathf.Repeat(speedCycleTimer / Mathf.Max(0.01f, HideData.speedCycleDuration), 1f);
            speedMultiplier = Mathf.Max(0f, data.insectHideData.speedVariations.Evaluate(t));
        }
        speedMultiplier *= speedVariation;

        return RotateVector(baseDirection, waveAngle).normalized;
    }

    private Vector2 TurnTowards(Vector2 from, Vector2 to, float maxDegrees)
    {
        if (from.sqrMagnitude < 0.0001f) return to;
        if (to.sqrMagnitude < 0.0001f) return from;

        float fromAngle = Mathf.Atan2(from.y, from.x) * Mathf.Rad2Deg;
        float toAngle = Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg;
        float newAngle = Mathf.MoveTowardsAngle(fromAngle, toAngle, maxDegrees) * Mathf.Deg2Rad;

        return new Vector2(Mathf.Cos(newAngle), Mathf.Sin(newAngle));
    }

    private void UpdateRotation(bool instant = false)
    {
        if (!HideData.rotateToDirection) return;
        if (aiState == AiState.Hide && arrivedAtSpot) return;

        Vector2 lookDir = currentMoveDirection;
        if (lookDir.sqrMagnitude < 0.0001f) return;
        
        float targetAngle = Mathf.Atan2(lookDir.y, lookDir.x) * Mathf.Rad2Deg + HideData.rotationOffset;

        if (instant)
        {
            insectTransform.localEulerAngles = new Vector3(0f, 0f, targetAngle);
        }
        else
        {
            float currentAngle = insectTransform.localEulerAngles.z;
            float smoothAngle = Mathf.LerpAngle(currentAngle, targetAngle, HideData.rotationSpeed * Time.fixedDeltaTime);
            insectTransform.localEulerAngles = new Vector3(0f, 0f, smoothAngle);
        }
    }

    private Vector2 RotateVector(Vector2 v, float degrees)
    {
        float rad = degrees * Mathf.Deg2Rad;
        float cos = Mathf.Cos(rad);
        float sin = Mathf.Sin(rad);
        return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
    }

    //Hiding spots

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