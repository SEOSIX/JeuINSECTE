using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class UIChalet : MonoBehaviour
{
    [Header("RefUI")]
    [SerializeField] public Button _goWalkButton;
    [SerializeField] public GameObject _parentLobbyUI;
    [SerializeField] public GameObject _parentMapUI;
    [SerializeField] public GameObject buttonsUI;
    [SerializeField] public GameObject containersLeft;

    [Header("Slide")]
    [SerializeField] private float _slideDuration = 0.5f;
    [SerializeField] private Ease _slideEase = Ease.InOutQuad;

    private RectTransform _mapContent;
    private Vector2 _mapTargetPos;
    private Tween _slideTween;
    
    private RectTransform _containersLeftRect;
    private Vector2 _containersLeftHomePos;
    private Tween _containersTween;

    private void OnEnable()
    {
        TerrariumFocus.OnFocused += HandleFocusChanged;
    }

    private void OnDisable()
    {
        TerrariumFocus.OnFocused -= HandleFocusChanged;
    }
    
    private void OnDestroy()
    {
        _slideTween?.Kill();
        _containersTween?.Kill();
        _goWalkButton.onClick.RemoveListener(GoToMap);
    }

    void Start()
    {
        _mapContent = _parentMapUI.transform.GetChild(0).GetComponent<RectTransform>();
        _mapTargetPos = _mapContent.anchoredPosition;
        _goWalkButton.onClick.AddListener(GoToMap);

        if (containersLeft != null)
        {
            _containersLeftRect = containersLeft.GetComponent<RectTransform>();
            _containersLeftHomePos = _containersLeftRect.anchoredPosition;
        }
    }

    private float GetSlideDistance()
    {
        Canvas.ForceUpdateCanvases();
        return _mapContent.rect.width;
    }

    private Vector2 GetOffscreenPos()
    {
        return _mapTargetPos + Vector2.left * GetSlideDistance();
    }

    private void GoToMap()
    {
        _goWalkButton.interactable = false;
        GameManager.instance.player.playerData.playerInventoryData.insects.Clear();

        _parentMapUI.SetActive(true);
        Canvas.ForceUpdateCanvases();

        Vector2 offscreen = GetOffscreenPos();
        _mapContent.anchoredPosition = offscreen;

        StartSlide(_mapTargetPos, () =>
        {
            _parentLobbyUI.SetActive(false);
            _goWalkButton.interactable = true;
        });
    }

    public void GoToLobby(Action onComplete = null)
    {
        _parentLobbyUI.SetActive(true);

        StartSlide(GetOffscreenPos(), () =>
        {
            _parentMapUI.SetActive(false);
            _mapContent.anchoredPosition = _mapTargetPos;
            onComplete?.Invoke();
        });
    }

    private void StartSlide(Vector2 to, Action onComplete)
    {
        _slideTween?.Kill();

        _slideTween = _mapContent
            .DOAnchorPos(to, _slideDuration)
            .SetEase(_slideEase)
            .SetUpdate(true)
            .OnComplete(() =>
            {
                _slideTween = null;
                onComplete?.Invoke();
            });
    }

    private void HandleFocusChanged(bool isFocused)
    {
        AnimateContainersLeft(isFocused);
    }

    private void SetButtonsActive(bool isActive)
    {
        if (buttonsUI != null)
            buttonsUI.SetActive(isActive);
    }
    
    private void AnimateContainersLeft(bool hide)
    {
        if (_containersLeftRect == null) return;
        containersLeft.SetActive(true);

        _containersTween?.Kill();

        Canvas.ForceUpdateCanvases();
        float width = _containersLeftRect.rect.width;

        Vector2 hiddenPos = _containersLeftHomePos + Vector2.right * width;
        Vector2 targetPos = hide ? hiddenPos : _containersLeftHomePos;

        if (hide)
        {
            SetButtonsActive(false);
        }
        else
        {
            containersLeft.SetActive(true);
        }

        _containersTween = _containersLeftRect
            .DOAnchorPos(targetPos, _slideDuration)
            .SetEase(_slideEase)
            .SetUpdate(true)
            .OnComplete(() =>
            {
                _containersTween = null;

                if (hide)
                {
                    containersLeft.SetActive(true);
                    SetButtonsActive(false);
                }
                else
                {
                    containersLeft.SetActive(false);
                    SetButtonsActive(true);
                }
            });
    }
}