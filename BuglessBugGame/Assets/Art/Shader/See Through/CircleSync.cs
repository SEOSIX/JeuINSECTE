using UnityEngine;

public class CircleSync : MonoBehaviour
{
    public static int PosID = Shader.PropertyToID("_Position");
    public static int SizeID = Shader.PropertyToID("_Size");

    public Material[] WallMaterial;
    public Camera Camera;
    public LayerMask Mask;

    [Tooltip("Vitesse de transition (unités par seconde)")]
    public float TransitionSpeed = 4f;

    private float currentSize;

    void Update()
    {
        var dir = Camera.transform.position - transform.position;
        var ray = new Ray(transform.position, dir.normalized);


        float target = Physics.Raycast(ray, 3000, Mask) ? 1f : 0f;


        currentSize = Mathf.Lerp(currentSize, target, 1f - Mathf.Exp(-TransitionSpeed * Time.deltaTime));

        var view = Camera.WorldToViewportPoint(transform.position);

        foreach (Material material in WallMaterial)
        {
            material.SetFloat(SizeID, currentSize);
            material.SetVector(PosID, view);
        }
    }
}
