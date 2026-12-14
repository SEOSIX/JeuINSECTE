using System;
using UnityEngine;

public class InsectStamina : MonoBehaviour
{
    public float Max { get; private set; }
    public float Current { get; private set; }
    public float Progress => 1f - Mathf.Clamp01(Current / Max);
    public bool IsDepleted => Current <= 0f;
    public bool IsRunning { get; private set; }

    public event Action<float, float> OnChanged;
    public event Action OnDepleted;

    public void Begin(float maxStamina)
    {
        Max = Mathf.Max(0.01f, maxStamina);
        Current = Max;
        IsRunning = true;
        OnChanged?.Invoke(Current, Max);
    }

    public void Stop() => IsRunning = false;

    private void Update()
    {
        if (!IsRunning) return;

        Current = Mathf.Max(0f, Current - Time.deltaTime);
        OnChanged?.Invoke(Current, Max);

        if (Current <= 0f)
        {
            IsRunning = false;
            OnDepleted?.Invoke();
        }
    }
}