using System;
using UnityEngine;

public class BillBoard : MonoBehaviour
{

    private enum CameraMode
    {
        Perspective,
        Orthographic
    }
    [SerializeField] private CameraMode cameraMode = CameraMode.Perspective;
    [SerializeField] private bool onlyOnStart = false;
    
    private Camera _camera;
    
    private void Awake()
    {
        _camera = Camera.main;
    }

    private void Start()
    {
        UpdateBillBoard();
    }

    private void Update()
    {
        if (onlyOnStart) return;
        
        UpdateBillBoard();
    }

    private void UpdateBillBoard()
    {
        switch (cameraMode)
        {
            case CameraMode.Perspective:
                PerspectiveBillBoard();
                break;
            case CameraMode.Orthographic:
                OrthographicBillBoard();
                break;
        }
    }
    
    private void PerspectiveBillBoard()
    {
        transform.LookAt(2 * transform.position - _camera.transform.position);
    }
    
    private void OrthographicBillBoard()
    {
        transform.rotation = _camera.transform.rotation;
        transform.eulerAngles = new Vector3(_camera.transform.eulerAngles.x, 
            _camera.transform.eulerAngles.y, 
            _camera.transform.eulerAngles.z);
    }
}