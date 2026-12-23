using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using UnityEngine.EventSystems;

public class TerrariumManager : MonoBehaviour
{
    public static TerrariumManager Instance { get; private set; }

    [Header("UI")]
    [SerializeField] private GameObject slotsContainer;

    [Header("Animation")]
    [SerializeField] private float slideDuration = 0.3f;
    [SerializeField] private Ease slideEase = Ease.OutCubic;

    [Header("Terrariums")]
    [SerializeField] private Transform terrariumsContainer;
    [SerializeField] private float terrariumsHiddenOffset = 6f;
    [SerializeField] private TerrariumFocus focus;

    [Header("Background Parallax")]
    [SerializeField] private Transform backgroundTransform;
    [SerializeField] private float backgroundParallaxFactor = 0.5f;

    [Header("Terrariums Scroll")]
    [SerializeField] private float minScroll = 0f;
    [SerializeField] private float maxScroll = 10f;
    [SerializeField] private float scrollSmoothing = 15f;
    [SerializeField] private Camera cam;

    [Header("Terrariums Touch")]
    [SerializeField] private float tapThreshold = 20f;
    [SerializeField] private LayerMask terrariumsLayerMask;

    [Header("Input")]
    [SerializeField] private InputAction position, press;

    public Action<Transform> terrariumSelected;

    private Vector2 initialPos;
    private Vector2 lastPos;
    private Vector2 currentPos => position.ReadValue<Vector2>();

    private Vector3 terrariumsShownPos, terrariumsHiddenPos;
    private Vector3 backgroundShownPos;

    private bool pressBlocked;
    private PointerEventData pointerData;
    private readonly List<RaycastResult> uiHits = new();

    private bool wasAtMaxOnPress;
    private bool isDragging;
    public bool inLobby;
    private bool canScroll;
    private float scroll, targetScroll;

    public bool WasAtMaxOnPress => wasAtMaxOnPress;

    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        terrariumsShownPos = terrariumsContainer.localPosition;
        terrariumsHiddenPos = terrariumsShownPos + Vector3.left * terrariumsHiddenOffset;

        if (backgroundTransform != null)
        {
            backgroundShownPos = backgroundTransform.localPosition;
        }

        ResetLobbyState();
        inLobby = SceneManager.GetActiveScene().name == "SC_Lobby";
    }

    private void OnEnable()
    {
        if (Instance != this) return;
        position.Enable();
        press.Enable();
        press.performed += OnPressStarted;
        press.canceled += OnPressEnded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        if (focus != null) TerrariumFocus.exited += OnFocusExited;
    }

    private void OnDisable()
    {
        if (Instance != this) return;
        press.performed -= OnPressStarted;
        press.canceled -= OnPressEnded;
        position.Disable();
        press.Disable();
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (focus != null) TerrariumFocus.exited -= OnFocusExited;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        inLobby = scene.name == "SC_Lobby";
        if (inLobby)
        {
            ResetLobbyState();
            OpenTerrariums();
        }
        else
        {
            terrariumsContainer.gameObject.SetActive(false);
            cam.gameObject.SetActive(false);
            canScroll = false;
            isDragging = false;
        }
    }

    private void ResetLobbyState()
    {
        terrariumsContainer.DOKill();
        if (backgroundTransform != null) backgroundTransform.DOKill();

        slotsContainer.SetActive(false);
        cam.gameObject.SetActive(true);

        scroll = targetScroll = Mathf.Clamp(0f, minScroll, maxScroll);
        terrariumsContainer.localPosition = terrariumsHiddenPos;
        terrariumsContainer.gameObject.SetActive(false);

        if (backgroundTransform != null)
        {
            backgroundTransform.localPosition = backgroundShownPos;
        }

        canScroll = false;
        isDragging = false;
    }

    private void OnDestroy()
    {
        if (terrariumsContainer != null) terrariumsContainer.DOKill();
        if (backgroundTransform != null) backgroundTransform.DOKill();
    }

    private void OnValidate()
    {
        if (maxScroll < minScroll) maxScroll = minScroll;
    }

    private void Update()
    {
        if (!inLobby) return;

        if (focus != null && focus.IsFocused)
        {
            if (isDragging)
            {
                Vector2 delta = currentPos - lastPos;
                lastPos = currentPos;
                focus.Drag(delta);
            }
            return;
        }

        if (!canScroll)
        {
            if (isDragging) lastPos = currentPos;
            return;
        }

        if (isDragging)
        {
            float deltaPx = currentPos.x - lastPos.x;
            lastPos = currentPos;
            targetScroll = Mathf.Clamp(targetScroll + deltaPx * WorldUnitsPerPixel(), minScroll, maxScroll);
        }

        float k = 1f - Mathf.Exp(-scrollSmoothing * Time.unscaledDeltaTime);
        scroll = Mathf.Lerp(scroll, targetScroll, k);
        
        terrariumsContainer.localPosition = terrariumsShownPos + Vector3.right * scroll;

        if (backgroundTransform != null)
        {
            backgroundTransform.localPosition = backgroundShownPos + Vector3.right * (scroll * backgroundParallaxFactor);
        }
    }

    private float WorldUnitsPerPixel()
    {
        if (cam.orthographic)
            return cam.orthographicSize * 2f / Screen.height;

        float dist = Vector3.Dot(terrariumsContainer.position - cam.transform.position, cam.transform.forward);
        return 2f * dist * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / Screen.height;
    }

    #region Input

    private void OnPressStarted(InputAction.CallbackContext ctx)
    {
        initialPos = lastPos = currentPos;

        pressBlocked = IsPointerOverInsect(initialPos);
        isDragging = !pressBlocked;

        wasAtMaxOnPress = canScroll && targetScroll >= maxScroll - 0.01f;
    }

    private void OnPressEnded(InputAction.CallbackContext ctx)
    {
        if (pressBlocked)
        {
            pressBlocked = false;
            isDragging = false;
            return;
        }

        isDragging = false;

        bool isTap = (lastPos - initialPos).magnitude < tapThreshold;

        if (focus != null && focus.IsFocused)
        {
            if (isTap)
            {
                Transform tapped = RaycastItem(lastPos);
                if (tapped != focus.FocusedItem) focus.Exit();
            }
            else
            {
                focus.ReleaseDrag();
            }
            return;
        }

        if (canScroll && isTap)
        {
            Transform item = RaycastItem(lastPos);
            if (item != null && focus.Enter(item, terrariumsShownPos + Vector3.right * scroll))
            {
                canScroll = false;
                terrariumSelected?.Invoke(item);
            }
        }
    }

    private bool IsPointerOverInsect(Vector2 screenPos)
    {
        if (EventSystem.current == null) return false;

        pointerData ??= new PointerEventData(EventSystem.current);
        pointerData.position = screenPos;

        uiHits.Clear();
        EventSystem.current.RaycastAll(pointerData, uiHits);

        foreach (RaycastResult hit in uiHits)
        {
            Container c = hit.gameObject.GetComponentInParent<Container>();
            if (c != null && !c.IsInTerrarium) return true;
        }
        return false;
    }

    private Transform RaycastItem(Vector2 screenPos)
    {
        Ray ray = cam.ScreenPointToRay(screenPos);
        if (!Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, terrariumsLayerMask, QueryTriggerInteraction.Collide))
            return null;

        Transform item = hit.transform;
        while (item != null && item.parent != terrariumsContainer)
            item = item.parent;

        return item;
    }

    public void OpenTerrariums()
    {
        if (focus != null && focus.IsFocused) return;
        
        slotsContainer.SetActive(true);
        terrariumsContainer.gameObject.SetActive(true);
        
        terrariumsContainer.DOKill();
        terrariumsContainer.DOLocalMove(terrariumsShownPos + Vector3.right * scroll, slideDuration)
            .SetEase(slideEase)
            .SetUpdate(true)
            .OnComplete(() => canScroll = true);

        if (backgroundTransform != null)
        {
            backgroundTransform.DOKill();
            backgroundTransform.DOLocalMove(backgroundShownPos + Vector3.right * (scroll * backgroundParallaxFactor), slideDuration)
                .SetEase(slideEase)
                .SetUpdate(true);
        }
    }

    public void CloseTerrariums()
    {
        if (focus != null && focus.IsFocused) focus.Exit();

        canScroll = false;
        isDragging = false;
        slotsContainer.SetActive(false);
        
        terrariumsContainer.DOKill();
        terrariumsContainer.DOLocalMove(terrariumsHiddenPos, slideDuration)
            .SetEase(slideEase)
            .SetUpdate(true)
            .OnComplete(() => terrariumsContainer.gameObject.SetActive(false));
    }

    private void OnFocusExited()
    {
        canScroll = terrariumsContainer.gameObject.activeSelf;
    }

    #endregion
}