using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;

public class TerrariumFocus : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform terrariumsContainer;
    [SerializeField] private Camera cam;

    [Header("Focus")]
    [SerializeField] private float focusDuration = 0.4f;
    [SerializeField] private Ease focusEase = Ease.OutCubic;
    [SerializeField] private float focusZoomFactor = 0.5f;
    [SerializeField] private float offscreenMargin = 2f;

    [Header("Orbit")]
    [SerializeField] private float maxOrbitAngle = 12f;
    [SerializeField] private float orbitSensitivity = -0.05f;
    [SerializeField] private float orbitSmoothing = 12f;
    [SerializeField] private bool returnOnRelease = true;

    [Header("Gyroscope")]
    [SerializeField] private bool useGyro = true;
    [SerializeField] private float gyroSensitivity = 1f;
    private bool isgyroActive;

    public bool IsFocused { get; private set; }
    public Transform FocusedItem { get; private set; }
    public static event Action<bool> OnFocused;
    public static event Action exited;

    private float baseOrthoSize;
    private readonly Dictionary<Transform, Vector3> itemsHomePos = new();

    private bool orbitActive;
    private float orbitYaw, orbitTargetYaw;
    private float orbitPitch, orbitTargetPitch;
    private Vector3 orbitPivot;
    private Vector3 baseCamPos;
    private Vector3 homeCamPos;
    private Quaternion baseCamRot;
    private Tween camMoveTween;

    private void OnDestroy()
    {
        if (terrariumsContainer != null) terrariumsContainer.DOKill();
        if (cam != null) cam.DOKill();
        camMoveTween?.Kill();
    }

    private void Update()
    {
        if (IsFocused && isgyroActive)
        {
            Vector3 rotationRate = Vector3.zero;
            
            if (AttitudeSensor.current != null && AttitudeSensor.current.enabled)
            {
                //Quaternion attitude = AttitudeSensor.current.attitude.ReadValue();
            }

            if (UnityEngine.InputSystem.Gyroscope.current != null)
            {
                rotationRate = UnityEngine.InputSystem.Gyroscope.current.angularVelocity.ReadValue();
            }

            float rateY = rotationRate.y * Mathf.Rad2Deg;
            float rateX = rotationRate.x * Mathf.Rad2Deg;

            orbitTargetYaw = Mathf.Clamp(orbitTargetYaw + rateY * gyroSensitivity * Time.unscaledDeltaTime,
                                         -maxOrbitAngle, maxOrbitAngle);
            orbitTargetPitch = Mathf.Clamp(orbitTargetPitch + rateX * gyroSensitivity * Time.unscaledDeltaTime,
                -maxOrbitAngle, maxOrbitAngle);
        }
        UpdateOrbit();
    }

    public bool Enter(Transform item, Vector3 restLocalPos)
    {
        if (!GameManager.instance.M_UI.CanOpenTerrariums) return false;
        if (orbitActive) cam.transform.SetPositionAndRotation(baseCamPos, baseCamRot);
        else homeCamPos = cam.transform.position;

        baseCamPos = cam.transform.position;
        baseCamRot = cam.transform.rotation;
        orbitYaw = orbitTargetYaw = 0f;
        orbitPitch = orbitTargetPitch = 0f;

        orbitActive = true;

        IsFocused = true;
        FocusedItem = item;

        cam.DOKill();
        camMoveTween?.Kill();
        itemsHomePos.Clear();

        baseOrthoSize = cam.orthographicSize;
        float halfWidth = baseOrthoSize * cam.aspect;

        Vector3 center = GetBounds(item).center;
        Vector3 toCenter = center - cam.transform.position;
        float dx = Vector3.Dot(toCenter, cam.transform.right);
        float dy = Vector3.Dot(toCenter, cam.transform.up);

        orbitPivot = center;
        Vector3 targetCamPos = cam.transform.position
                               + cam.transform.right * dx
                               + cam.transform.up * dy;

        camMoveTween = DOTween.To(() => baseCamPos, v => baseCamPos = v, targetCamPos, focusDuration)
            .SetEase(focusEase).SetUpdate(true).SetTarget(cam);

        foreach (Transform other in terrariumsContainer)
        {
            if (other == item || !other.gameObject.activeSelf) continue;

            itemsHomePos[other] = other.localPosition;

            float side = Mathf.Sign(Vector3.Dot(other.position - item.position, cam.transform.right));
            Vector3 worldPush = cam.transform.right * side * (halfWidth + offscreenMargin);
            Vector3 localPush = terrariumsContainer.InverseTransformVector(worldPush);

            Transform o = other;
            o.DOKill();
            o.DOLocalMove(other.localPosition + localPush, focusDuration)
                .SetEase(focusEase).SetUpdate(true)
                .OnComplete(() =>
                {
                    if (IsFocused) o.gameObject.SetActive(false);
                });
        }
        OnFocused?.Invoke(true);
        cam.DOOrthoSize(baseOrthoSize * focusZoomFactor, focusDuration)
            .SetEase(focusEase).SetUpdate(true);

        isgyroActive = useGyro;
        if (isgyroActive && UnityEngine.InputSystem.Gyroscope.current != null)
        {
            InputSystem.EnableDevice(UnityEngine.InputSystem.Gyroscope.current);
        }
        return true;
    }

    public void Exit()
    {
        if (!IsFocused) return;
        IsFocused = false;
        FocusedItem = null;
        orbitTargetYaw = 0f;
        orbitTargetPitch = 0f;

        OnFocused?.Invoke(false);

        cam.DOKill();
        camMoveTween?.Kill();
        cam.DOOrthoSize(baseOrthoSize, focusDuration).SetEase(focusEase).SetUpdate(true);

        foreach (var kv in itemsHomePos)
        {
            kv.Key.gameObject.SetActive(true);
            kv.Key.DOKill();
            kv.Key.DOLocalMove(kv.Value, focusDuration).SetEase(focusEase).SetUpdate(true);
        }
        itemsHomePos.Clear();

        camMoveTween = DOTween.To(() => baseCamPos, v => baseCamPos = v, homeCamPos, focusDuration)
            .SetEase(focusEase).SetUpdate(true).SetTarget(cam)
            .OnComplete(() => exited?.Invoke());

        if (isgyroActive && UnityEngine.InputSystem.Gyroscope.current != null)
        {
            InputSystem.DisableDevice(UnityEngine.InputSystem.Gyroscope.current);
            isgyroActive = false;
        }
    }

    public void Drag(Vector2 deltaXPixels)
    {
        float dt = Time.unscaledDeltaTime;

        orbitTargetYaw = Mathf.Clamp(orbitTargetYaw + deltaXPixels.x * gyroSensitivity * dt,
            -maxOrbitAngle, maxOrbitAngle);
        orbitTargetPitch = Mathf.Clamp(orbitTargetPitch + -deltaXPixels.y * gyroSensitivity * dt,
            -maxOrbitAngle, maxOrbitAngle);
    }

    public void ReleaseDrag()
    {
        if (IsFocused && returnOnRelease)
        {
            orbitTargetYaw = 0f;
            orbitTargetPitch = 0f;
        }
    }

    private void UpdateOrbit()
    {
        if (!orbitActive) return;

        float k = 1f - Mathf.Exp(-orbitSmoothing * Time.unscaledDeltaTime);
        orbitYaw = Mathf.Lerp(orbitYaw, orbitTargetYaw, k);
        orbitPitch = Mathf.Lerp(orbitPitch, orbitTargetPitch, k);

        bool camTweenRunning = camMoveTween != null && camMoveTween.IsActive();
        if (!IsFocused && !camTweenRunning && Mathf.Abs(orbitYaw) < 0.01f && Mathf.Abs(orbitPitch) < 0.01f)
        {
            orbitYaw = orbitTargetYaw = 0f;
            orbitPitch = orbitTargetPitch = 0f;
            orbitActive = false;
        }

        Quaternion yawRot = Quaternion.AngleAxis(orbitYaw, Vector3.up);
        Vector3 camRight = baseCamRot * Vector3.right;
        Quaternion pitchRot = Quaternion.AngleAxis(orbitPitch, camRight);

        Quaternion rot = yawRot * pitchRot;
        cam.transform.SetPositionAndRotation(
            orbitPivot + rot * (baseCamPos - orbitPivot),
            rot * baseCamRot);
    }

    private Bounds GetBounds(Transform item)
    {
        var renderers = item.GetComponentsInChildren<Renderer>();
        Bounds b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
        return b;
    }
}