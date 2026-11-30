using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using DG.Tweening;

[RequireComponent(typeof(Image))]
[RequireComponent(typeof(CanvasGroup))]
public class Container : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private RectTransform rect;
    private CanvasGroup canvasGroup;
    private Canvas rootCanvas;
    private RectTransform canvasRect;

    private Transform originalParent;
    private int originalSiblingIndex;
    private bool droppedInTerrarium;
    private bool isDraggingFromSlot;
    
    public bool IsInTerrarium => droppedInTerrarium;
    public InsectData Insect { get; private set; }
    private Vector2 originalAnchorMin, originalAnchorMax, originalPivot, originalSizeDelta, originalAnchoredPos;
    private Vector3 originalScale;

    public static event System.Action<Container> Placed;

    public static Transform DraggingFromSlot { get; private set; }

    private Image image;

    private void Awake()
    {
        rect = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();
        image = GetComponent<Image>();
        rootCanvas = GetComponentInParent<Canvas>().rootCanvas;
        canvasRect = rootCanvas.transform as RectTransform;
    }
    public void Setup(InsectData insect)
    {
        Insect = insect;

        if (image == null)
            image = GetComponent<Image>();

        image.sprite = insect.insectIcon;
        image.preserveAspect = true;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (droppedInTerrarium) return;

        rect.DOKill();
        originalParent = transform.parent;
        originalSiblingIndex = transform.GetSiblingIndex();
        originalAnchorMin = rect.anchorMin;
        originalAnchorMax = rect.anchorMax;
        originalPivot = rect.pivot;
        originalSizeDelta = rect.sizeDelta;
        originalAnchoredPos = rect.anchoredPosition;
        originalScale = rect.localScale;

        DraggingFromSlot = originalParent;
        transform.SetParent(rootCanvas.transform, true);
        transform.SetAsLastSibling();
        canvasGroup.blocksRaycasts = false;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (droppedInTerrarium)
            return;
        if (RectTransformUtility.ScreenPointToWorldPointInRectangle(
                canvasRect, eventData.position, eventData.pressEventCamera, out Vector3 worldPos))
        {
            rect.position = worldPos;
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        canvasGroup.blocksRaycasts = true;
        DraggingFromSlot = null;

        Terrarium target = Terrarium.FindAt(eventData.position);
        if (target != null && target.Drop(Insect, eventData.position))
        {
            Consume();
            return;
        }

        ReturnToSlot();
    }

    private void Consume()
    {
        Placed?.Invoke(this);

        Transform slot = originalParent;
        gameObject.SetActive(false);
        Destroy(gameObject);

        if (slot != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(slot as RectTransform);
    }
    
    public void ReturnToSlot(bool animate = true)
    {
        droppedInTerrarium = false;
        if (originalParent == null) return;

        Vector3 startWorld = rect.position;

        transform.SetParent(originalParent, false);
        transform.SetSiblingIndex(originalSiblingIndex);

        rect.anchorMin = originalAnchorMin;
        rect.anchorMax = originalAnchorMax;
        rect.pivot = originalPivot;
        rect.sizeDelta = originalSizeDelta;
        rect.anchoredPosition = originalAnchoredPos;
        rect.localScale = originalScale;
        LayoutRebuilder.ForceRebuildLayoutImmediate(originalParent as RectTransform);

        if (!animate) return;

        Vector3 endWorld = rect.position;
        rect.position = startWorld;

        canvasGroup.blocksRaycasts = false;
        rect.DOKill();
        rect.DOMove(endWorld, 0.2f)
            .SetEase(Ease.OutCubic)
            .SetUpdate(true)
            .OnComplete(() => canvasGroup.blocksRaycasts = true);
    }
}