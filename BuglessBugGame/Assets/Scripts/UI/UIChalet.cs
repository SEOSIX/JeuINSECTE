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

    [Header("Slide")]
    [SerializeField] private float _slideDuration = 0.5f;
    [SerializeField] private Ease _slideEase = Ease.InOutQuad;

    private RectTransform _mapContent;
    private Vector2 _mapTargetPos;
    private Tween _slideTween;

    void Start()
    {
        _mapContent = _parentMapUI.transform.GetChild(0).GetComponent<RectTransform>();
        _mapTargetPos = _mapContent.anchoredPosition;
        _goWalkButton.onClick.AddListener(GoToMap);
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

    private void OnDestroy()
    {
        _slideTween?.Kill();
        _goWalkButton.onClick.RemoveListener(GoToMap);
    }
}