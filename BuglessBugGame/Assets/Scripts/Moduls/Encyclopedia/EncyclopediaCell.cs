using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace Moduls
{
    public class EncyclopediaCell : MonoBehaviour
    {
        [Header("RefsUI")]
        [SerializeField] private Image icon;
        [SerializeField] private Button button;
        
        [Header("Zoom")]
        [SerializeField] private int zoomSortingOrder = 500;

        private InsectData currentInsect;
        private CanvasGroup canvasGroup;
        private RectTransform iconRect;
        private Canvas overrideCanvas;

        private Vector3 baseLocalPos;
        private Vector3 baseScale;
        private bool isZoomed;

        public event Action<EncyclopediaCell, InsectData> OnCellClicked;

        private void Awake()
        {
            if (button == null)
                button = GetComponent<Button>();

            if (button != null)
                button.onClick.AddListener(HandleClick);

            canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup == null)
                canvasGroup = gameObject.AddComponent<CanvasGroup>();

            iconRect = icon.rectTransform;
        }

        private void Update()
        {
            if (currentInsect == null) return;
            icon.color = currentInsect.isUnlocked ? Color.white : Color.black;
        }

        public void SetupInsectEncyclopedia(InsectData bug)
        {
            currentInsect = bug;

            if (icon != null)
                icon.sprite = bug.insectIcon;
        }

        #region Animations

        public void SetInteractable(bool value) => canvasGroup.blocksRaycasts = value;

        public void FadeTo(float alpha, float duration)
        {
            canvasGroup.DOKill();
            if (duration <= 0f) canvasGroup.alpha = alpha;
            else canvasGroup.DOFade(alpha, duration);
        }

        public Tween ZoomIn(Vector3 worldCenter, float scaleMultiplier, float duration, Ease ease)
        {
            iconRect.DOKill();

            if (!isZoomed)
            {
                baseLocalPos = iconRect.localPosition;
                baseScale = iconRect.localScale;
                isZoomed = true;
            }

            Canvas parentCanvas = icon.GetComponentInParent<Canvas>();

            overrideCanvas = icon.gameObject.GetComponent<Canvas>();
            if (overrideCanvas == null)
                overrideCanvas = icon.gameObject.AddComponent<Canvas>();

            overrideCanvas.overrideSorting = true;
            overrideCanvas.sortingLayerID = parentCanvas.sortingLayerID;
            overrideCanvas.sortingOrder = zoomSortingOrder;

            Sequence seq = DOTween.Sequence();
            seq.Join(iconRect.DOMove(worldCenter, duration).SetEase(ease));
            seq.Join(iconRect.DOScale(baseScale * scaleMultiplier, duration).SetEase(ease));
            return seq;
        }

        public Tween ZoomOut(float duration, Ease ease)
        {
            iconRect.DOKill();

            Sequence seq = DOTween.Sequence();
            seq.Join(iconRect.DOLocalMove(baseLocalPos, duration).SetEase(ease));
            seq.Join(iconRect.DOScale(baseScale, duration).SetEase(ease));
            return seq;
        }
        public void ResetVisual()
        {
            if (iconRect == null) return;

            iconRect.DOKill();
            canvasGroup.DOKill();

            if (isZoomed)
            {
                iconRect.localPosition = baseLocalPos;
                iconRect.localScale = baseScale;
                isZoomed = false;
            }

            if (overrideCanvas != null)
            {
                Destroy(overrideCanvas);
                overrideCanvas = null;
            }

            canvasGroup.alpha = 1f;
            canvasGroup.blocksRaycasts = true;
        }

        private void HandleClick()
        {
            if (currentInsect != null)
                OnCellClicked?.Invoke(this, currentInsect);
        }

        #endregion
    }
}