using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] public float smoothTime = 0.3f;
    [SerializeField] private Transform target;
    [SerializeField] public Vector3 offset;
    [SerializeField] public Vector3 camRotation;

    [Header("Focus Zoom")]
    public bool lookAtTarget = false;
    public float lookAtHeight = 1.0f; // Hauteur sur le joueur (1m = torse/tête)

    private Vector3 _velocity;

    private Vector3 PlayerPos => GameManager.instance.player.transform.position;

    void Start()
    {
        if (target)
            transform.position = TargetToCam(target.position);
        else
            target = GameManager.instance.player.transform;
    }

    // LateUpdate au lieu de FixedUpdate pour être synchronisé avec les coroutines et animations
    void LateUpdate()
    {
        if (!target) return;

        Vector3 desiredPosition = TargetToCam(target.position);

        if (smoothTime <= 0.001f)
        {
            transform.position = desiredPosition;
            _velocity = Vector3.zero;
        }
        else
        {
            transform.position = Vector3.SmoothDamp(
                transform.position,
                desiredPosition,
                ref _velocity,
                smoothTime
            );
        }

        if (lookAtTarget)
        {
            Vector3 focusPoint = target.position + Vector3.up * lookAtHeight;
            transform.LookAt(focusPoint);
        }
        else
        {
            transform.rotation = Quaternion.Euler(camRotation);
        }
    }

    public float GetPlayerToTargetLerp(Vector3 target)
    {
        return InverseLerp(PlayerPos, TargetToCam(target), transform.position);
    }

    private static float InverseLerp(Vector3 a, Vector3 b, Vector3 value)
    {
        if (Vector3.Distance(a, b) == 0) return 1;
        return Vector3.Distance(a, value) / Vector3.Distance(a, b);
    }

    private Vector3 TargetToCam(Vector3 target)
    {
        return target + offset;
    }

    [ContextMenu("Recenter")]
    public void Recenter()
    {
        if (!target) return;
        transform.position = target.position + offset;
        _velocity = Vector3.zero; 
    }
}