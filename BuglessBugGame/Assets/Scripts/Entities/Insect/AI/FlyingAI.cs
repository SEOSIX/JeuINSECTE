using System;
using System.Collections;
using Unity.VisualScripting;
using UnityEngine;
using Random = UnityEngine.Random;

[RequireComponent(typeof(InsectStamina))]
public class FlyingAI : InsectBase
{
    private InsectStamina stamina;
    private float wavePhase;
    private float noiseSeed;
    private Vector2 currentMoveDirection;
    private Vector2 targetDirection;
    private float directionTimer;
    private bool hasEscaped;
    private bool caugth;
    private bool fleeDirectionSet;

    // Pauses
    private bool isPaused;
    private float pauseTimer;
    private float nextPauseTimer;

    protected override void Init()
    {
        base.Init();

        hasEscaped = false;
        caugth = false;
        fleeDirectionSet = false;
        noiseSeed = Random.Range(0f, 100f);
        wavePhase = Random.Range(0f, Mathf.PI * 2f);

        isPaused = false;
        ScheduleNextPause();

        direction = Random.insideUnitCircle.normalized;
        targetDirection = direction;
        currentMoveDirection = direction;
        ScheduleNextDirectionChange();

        UpdateRotation(instant: true);

        if (stamina == null) stamina = GetComponent<InsectStamina>();
        stamina.OnDepleted -= HandleStaminaDepleted;
        stamina.OnDepleted += HandleStaminaDepleted;
        stamina.Begin(data.insectBlockingData.staminaInsect);
    }

    private void HandleStaminaDepleted()
    {
        if (hasEscaped || caugth || isFleeing) return;
        miniGameManager?.OnMiniGameFailed();
    }

    private void OnDestroy()
    {
        if (stamina != null) stamina.OnDepleted -= HandleStaminaDepleted;
    }

    private void FixedUpdate()
    {
        if (data == null || miniGameManager == null) return;
        if (hasEscaped) return;
        if (caugth) return;

        if (isFleeing)
        {
            if (stamina.IsRunning) stamina.Stop();
        }
        else
        {
            UpdatePause();

            if (!isPaused)
            {
                UpdateWanderDirection();
                InsectMovements();
            }
        }

        UpdateRotation();

        if (isFleeing && IsOutsideScreen())
        {
            hasEscaped = true;
            miniGameManager?.OnMiniGameFailed();
        }
    }

    #region Pauses

    private void UpdatePause()
    {
        if (isPaused)
        {
            pauseTimer -= Time.fixedDeltaTime;
            if (pauseTimer <= 0f)
            {
                isPaused = false;
                ScheduleNextPause();
                PickNewTargetDirection();
            }
        }
        else
        {
            nextPauseTimer -= Time.fixedDeltaTime;
            if (nextPauseTimer <= 0f)
            {
                isPaused = true;
                pauseTimer = Random.Range(data.insectFlyData.pauseDurationRange.x, data.insectFlyData.pauseDurationRange.y);
            }
        }
    }

    private void ScheduleNextPause()
    {
        nextPauseTimer = Random.Range(data.insectFlyData.pauseIntervalRange.x, data.insectFlyData.pauseIntervalRange.y);
    }

    #endregion

    #region Errance

    private void UpdateWanderDirection()
    {
        directionTimer -= Time.fixedDeltaTime;
        if (directionTimer <= 0f)
            PickNewTargetDirection();

        if (IsNearEdge())
            targetDirection = GetDirectionToInside();
        
        float currentAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        float targetAngle = Mathf.Atan2(targetDirection.y, targetDirection.x) * Mathf.Rad2Deg;
        float newAngle = Mathf.MoveTowardsAngle(currentAngle, targetAngle, data.insectFlyData.turnSpeed * 
                                                                           Time.fixedDeltaTime);

        float rad = newAngle * Mathf.Deg2Rad;
        direction = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
    }

    private void PickNewTargetDirection()
    {
        targetDirection = RotateVector(direction, Random.Range(-data.insectFlyData.maxTurnAngle, 
            data.insectFlyData.maxTurnAngle)).normalized;
        ScheduleNextDirectionChange();
    }

    private void ScheduleNextDirectionChange()
    {
        directionTimer = Random.Range(data.insectFlyData.directionChangeInterval.x, data.insectFlyData.directionChangeInterval.y);
    }

    private bool IsNearEdge()
    {
        Vector2 half = canvasRectTransform.rect.size * 0.5f - Vector2.one * data.insectFlyData.screenMargin;
        Vector2 pos = insectTransform.anchoredPosition;

        return (pos.x > half.x && direction.x > 0f) ||
               (pos.x < -half.x && direction.x < 0f) ||
               (pos.y > half.y && direction.y > 0f) ||
               (pos.y < -half.y && direction.y < 0f);
    }

    private Vector2 GetDirectionToInside()
    {
        Vector2 half = canvasRectTransform.rect.size * 0.5f - Vector2.one * data.insectFlyData.screenMargin;
        Vector2 pos = insectTransform.anchoredPosition;

        Vector2 inside = new Vector2(
            Random.Range(-half.x * 0.5f, half.x * 0.5f),
            Random.Range(-half.y * 0.5f, half.y * 0.5f));

        Vector2 dir = inside - pos;
        return dir.sqrMagnitude < 0.0001f ? -direction : dir.normalized;
    }

    #endregion

    //Mouvements de l'insect
    public override void InsectMovements()
    {
        var blockingData = miniGameManager.currentInsect._insectPicked.insectBlockingData;

        float speedVariation = 1f + (Mathf.PerlinNoise(Time.time * 0.8f, noiseSeed) - 0.5f) *
            blockingData.organicVariation;

        wavePhase += blockingData.zigzagFrequency * speedVariation * Time.fixedDeltaTime;

        float waveAngle = Mathf.Sin(wavePhase) * blockingData.zigzagAmplitude;
        currentMoveDirection = RotateVector(direction, waveAngle).normalized;

        float curveMultiplier = 1f;
        if (blockingData.speedVariations != null && blockingData.speedVariations.length > 0)
            curveMultiplier = Mathf.Max(0f, blockingData.speedVariations.Evaluate(stamina.Progress));

        float stepDistance = data.bugSpeed * curveMultiplier * Time.fixedDeltaTime;

        insectTransform.anchoredPosition += currentMoveDirection * stepDistance;

        //ClampToScreen();
    }

    private void ClampToScreen()
    {
        Vector2 half = canvasRectTransform.rect.size * 0.5f;
        Vector2 pos = insectTransform.anchoredPosition;

        pos.x = Mathf.Clamp(pos.x, -half.x, half.x);
        pos.y = Mathf.Clamp(pos.y, -half.y, half.y);

        insectTransform.anchoredPosition = pos;
    }

    //rotation selon la direction de l'insect
    private void UpdateRotation(bool instant = false)
    {
        Vector2 lookDir = isFleeing ? direction : currentMoveDirection;
        if (lookDir.sqrMagnitude < 0.0001f) return;

        var blockingData = miniGameManager.currentInsect._insectPicked.insectBlockingData;
        float targetAngle = Mathf.Atan2(lookDir.y, lookDir.x) * Mathf.Rad2Deg + blockingData.rotationOffset;

        if (instant)
        {
            insectTransform.localEulerAngles = new Vector3(0f, 0f, targetAngle);
        }
        else
        {
            float currentAngle = insectTransform.localEulerAngles.z;
            float smoothAngle = Mathf.LerpAngle(currentAngle, targetAngle, blockingData.rotationSpeed * Time.fixedDeltaTime);
            insectTransform.localEulerAngles = new Vector3(0f, 0f, smoothAngle);
        }
    }

    //rotate le sprite de l'insecte
    private Vector2 RotateVector(Vector2 v, float degrees)
    {
        float rad = degrees * Mathf.Deg2Rad;
        float cos = Mathf.Cos(rad);
        float sin = Mathf.Sin(rad);
        return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
    }
    
}