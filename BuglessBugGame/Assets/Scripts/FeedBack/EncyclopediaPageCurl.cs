using System;
using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class EncyclopediaPageCurl : MonoBehaviour
{
    public enum CurlDirection
    {
        RightToLeft, // Soulève le bord droit vers la gauche
        LeftToRight  // Soulève le bord gauche vers la droite
    }

    [Header("Page, Pivot & Sprite de Référence")]
    [Tooltip("Le RectTransform de référence pour le placement (ex: BookArea)")]
    [SerializeField] private RectTransform pageRect;
    [Tooltip("Taille réelle de la page en pixels UI (indépendante de la taille du BookArea)")]
    [SerializeField] private Vector2 pageSize = new Vector2(800f, 1100f);
    [Tooltip("Centre qui servira de pivot/reliure pour le flip (si vide, utilise le centre de pageRect)")]
    [SerializeField] private RectTransform flipPivot;
    [Tooltip("Sprite de référence définissant la forme (masque) et la texture du dos de la page")]
    [SerializeField] private Sprite pageReferenceSprite;
    [SerializeField] private CurlDirection openDirection = CurlDirection.RightToLeft;

    [Header("Animation")]
    [SerializeField] private float flipDuration = 0.55f;
    [SerializeField] private Ease flipEase = Ease.InOutCubic;
    [SerializeField, Range(0.05f, 0.35f)] private float curlArcHeight = 0.18f;

    [Header("Ombres & Papier")]
    [SerializeField] private Color backPagePaperTint = new Color(0.92f, 0.88f, 0.80f, 1f);
    [SerializeField, Range(0f, 1f)] private float castShadowIntensity = 0.5f;
    [SerializeField, Range(0f, 1f)] private float creaseShadowIntensity = 0.35f;
    [SerializeField] private float castShadowWidth = 120f;
    [SerializeField] private float creaseShadowWidth = 60f;

    // Hiérarchie interne
    private RectTransform overlayRoot;
    private RectTransform pageShapeMask;
    private RawImage underneathPage;
    private RectTransform castShadowRect;
    private Image castShadowImage;

    private RectTransform remainingMask;
    private RawImage remainingPage;

    private RectTransform flapMask;
    private Image backPageImage;
    private RectTransform creaseShadowRect;
    private Image creaseShadowImage;

    private Texture2D texA;
    private Texture2D texB;
    private Sprite whiteSprite;
    private Sprite castShadowSprite;
    private Sprite creaseShadowSprite;

    private Tween activeTween;
    private bool isInitialized;

    private void BuildOverlayIfNeeded()
    {
        if (isInitialized || pageRect == null) return;

        whiteSprite = CreateSolidWhiteSprite();
        castShadowSprite = CreateGradientSprite(0f, castShadowIntensity, 1.8f);
        creaseShadowSprite = CreateGradientSprite(creaseShadowIntensity, 0f, 2.2f);

        if (flipPivot == null)
        {
            GameObject pivotObj = new GameObject("FlipPivot", typeof(RectTransform));
            pivotObj.transform.SetParent(pageRect, false);
            flipPivot = pivotObj.GetComponent<RectTransform>();
            flipPivot.anchorMin = new Vector2(0.5f, 0.5f);
            flipPivot.anchorMax = new Vector2(0.5f, 0.5f);
            flipPivot.anchoredPosition = Vector2.zero;
        }

        // Racine de l'effet dimensionnée selon pageSize (et non pageRect)
        GameObject rootObj = new GameObject("PageCurlOverlay", typeof(RectTransform));
        rootObj.transform.SetParent(pageRect, false);
        overlayRoot = rootObj.GetComponent<RectTransform>();
        CenterWithPageSize(overlayRoot);

        // 0. Masque de base de la page
        GameObject shapeMaskObj = new GameObject("PageShapeMask", typeof(RectTransform), typeof(Image), typeof(Mask));
        shapeMaskObj.transform.SetParent(overlayRoot, false);
        pageShapeMask = shapeMaskObj.GetComponent<RectTransform>();
        StretchToParent(pageShapeMask);

        Image shapeMaskImg = shapeMaskObj.GetComponent<Image>();
        shapeMaskImg.sprite = pageReferenceSprite != null ? pageReferenceSprite : whiteSprite;
        shapeMaskImg.type = Image.Type.Sliced;
        shapeMaskImg.raycastTarget = false;

        Mask baseMask = shapeMaskObj.GetComponent<Mask>();
        baseMask.showMaskGraphic = false;

        // 1. Page révélée en dessous
        underneathPage = CreateRawImage("UnderneathPage", pageShapeMask);

        // 2. Ombre portée sur la page révélée
        GameObject castObj = new GameObject("CastShadow", typeof(RectTransform), typeof(Image));
        castObj.transform.SetParent(pageShapeMask, false);
        castShadowRect = castObj.GetComponent<RectTransform>();
        castShadowRect.pivot = new Vector2(1f, 0.5f);
        castShadowImage = castObj.GetComponent<Image>();
        castShadowImage.sprite = castShadowSprite;
        castShadowImage.raycastTarget = false;

        // 3. Demi-plan de la page qui reste à plat
        remainingMask = CreateHalfPlaneMask("RemainingPageMask", pageShapeMask);
        remainingPage = CreateRawImage("RemainingPage", remainingMask);

        // 4. Demi-plan du rabat courbé
        flapMask = CreateHalfPlaneMask("CurledFlapMask", overlayRoot);

        // Dos de la page
        GameObject backObj = new GameObject("BackPage", typeof(RectTransform), typeof(Image));
        backObj.transform.SetParent(flapMask, false);
        backPageImage = backObj.GetComponent<Image>();
        backPageImage.sprite = pageReferenceSprite != null ? pageReferenceSprite : whiteSprite;
        backPageImage.type = Image.Type.Sliced;
        backPageImage.color = backPagePaperTint;
        backPageImage.raycastTarget = false;

        GameObject creaseObj = new GameObject("CreaseShadow", typeof(RectTransform), typeof(Image));
        creaseObj.transform.SetParent(backPageImage.rectTransform, false);
        creaseShadowRect = creaseObj.GetComponent<RectTransform>();
        creaseShadowRect.pivot = new Vector2(0f, 0.5f);
        creaseShadowRect.anchorMin = new Vector2(0f, 0.5f);
        creaseShadowRect.anchorMax = new Vector2(0f, 0.5f);
        creaseShadowRect.anchoredPosition = Vector2.zero;
        creaseShadowImage = creaseObj.GetComponent<Image>();
        creaseShadowImage.sprite = creaseShadowSprite;
        creaseShadowImage.raycastTarget = false;

        overlayRoot.gameObject.SetActive(false);
        isInitialized = true;
    }

    public void FlipForward(Action onBeforeSwitch, Action onSwitchData, Action onComplete = null)
    {
        StartCoroutine(AnimateForward(onBeforeSwitch, onSwitchData, onComplete));
    }

    public void FlipBackward(Action onBeforeSwitch, Action onSwitchData, Action onComplete = null)
    {
        StartCoroutine(AnimateBackward(onBeforeSwitch, onSwitchData, onComplete));
    }

    private IEnumerator AnimateForward(Action onBeforeSwitch, Action onSwitchData, Action onComplete)
    {
        BuildOverlayIfNeeded();
        yield return new WaitForEndOfFrame();

        texA = CapturePage(texA);

        SetupOverlayTextures(curlingTex: texA, bottomTex: texA);
        UpdateCurlGeometry(0.0005f);
        overlayRoot.SetAsLastSibling();
        overlayRoot.gameObject.SetActive(true);

        onSwitchData?.Invoke();
        Canvas.ForceUpdateCanvases();
        overlayRoot.gameObject.SetActive(false);
        yield return new WaitForEndOfFrame();
        texB = CapturePage(texB);

        SetupOverlayTextures(curlingTex: texA, bottomTex: texB);
        UpdateCurlGeometry(0.0005f);
        overlayRoot.SetAsLastSibling();
        overlayRoot.gameObject.SetActive(true);
        onBeforeSwitch?.Invoke();

        RunCurlTween(curlingTex: texA, bottomTex: texB, fromT: 0f, toT: 1f, onComplete);
    }

    private IEnumerator AnimateBackward(Action onBeforeSwitch, Action onSwitchData, Action onComplete)
    {
        BuildOverlayIfNeeded();
        yield return new WaitForEndOfFrame();

        texA = CapturePage(texA);

        SetupOverlayTextures(curlingTex: texA, bottomTex: texA);
        UpdateCurlGeometry(0.9995f);
        overlayRoot.SetAsLastSibling();
        overlayRoot.gameObject.SetActive(true);
        onBeforeSwitch?.Invoke();

        onSwitchData?.Invoke();
        Canvas.ForceUpdateCanvases();

        overlayRoot.gameObject.SetActive(false);
        yield return new WaitForEndOfFrame();
        texB = CapturePage(texB);

        RunCurlTween(curlingTex: texB, bottomTex: texA, fromT: 1f, toT: 0f, onComplete);
    }

    private void RunCurlTween(Texture2D curlingTex, Texture2D bottomTex, float fromT, float toT, Action onComplete)
    {
        activeTween?.Kill();

        SetupOverlayTextures(curlingTex, bottomTex);
        overlayRoot.SetAsLastSibling();
        overlayRoot.gameObject.SetActive(true);

        float t = fromT;
        UpdateCurlGeometry(t);

        activeTween = DOTween.To(() => t, val =>
        {
            t = val;
            UpdateCurlGeometry(t);
        }, toT, flipDuration)
        .SetEase(flipEase)
        .SetUpdate(true)
        .OnComplete(() =>
        {
            overlayRoot.gameObject.SetActive(false);
            onComplete?.Invoke();
        });
    }

    private void SetupOverlayTextures(Texture2D curlingTex, Texture2D bottomTex)
    {
        overlayRoot.sizeDelta = pageSize;
        float diagonal = Mathf.Sqrt(pageSize.x * pageSize.x + pageSize.y * pageSize.y);

        underneathPage.texture = bottomTex;
        underneathPage.rectTransform.sizeDelta = pageSize;
        underneathPage.rectTransform.anchoredPosition = Vector2.zero;

        remainingPage.texture = curlingTex;
        remainingPage.rectTransform.sizeDelta = pageSize;

        backPageImage.rectTransform.sizeDelta = pageSize;

        remainingMask.sizeDelta = new Vector2(diagonal * 2.5f, diagonal * 2.5f);
        flapMask.sizeDelta = new Vector2(diagonal * 2.5f, diagonal * 2.5f);

        castShadowRect.sizeDelta = new Vector2(castShadowWidth, diagonal * 2.5f);
        creaseShadowRect.sizeDelta = new Vector2(creaseShadowWidth, diagonal * 2.5f);
    }

    private void UpdateCurlGeometry(float t)
    {
        t = Mathf.Clamp(t, 0.0005f, 0.9995f);

        float w = pageSize.x;
        float h = pageSize.y;

        Vector2 pivotLocalPos = overlayRoot.InverseTransformPoint(flipPivot.position);

        bool rightToLeft = openDirection == CurlDirection.RightToLeft;
        float freeX = rightToLeft ? w * 0.5f : -w * 0.5f;
        float endX = 2f * pivotLocalPos.x - freeX;
        float bottomY = -h * 0.5f;

        Vector2 originCorner = new Vector2(freeX, bottomY);

        float cornerX = Mathf.Lerp(freeX, endX, t);
        float arcY = Mathf.Sin(t * Mathf.PI) * (h * curlArcHeight);
        Vector2 cornerPos = new Vector2(cornerX, bottomY + arcY);

        Vector2 midPoint = (originCorner + cornerPos) * 0.5f;
        Vector2 normal = (cornerPos - originCorner).normalized;
        float angleRad = Mathf.Atan2(normal.y, normal.x);
        float angleDeg = angleRad * Mathf.Rad2Deg;

        // 1. Partie qui reste à plat
        remainingMask.anchoredPosition = midPoint;
        remainingMask.localEulerAngles = new Vector3(0f, 0f, angleDeg);
        remainingPage.rectTransform.position = overlayRoot.position;
        remainingPage.rectTransform.rotation = overlayRoot.rotation;

        // 2. Rabat courbé
        flapMask.anchoredPosition = midPoint;
        flapMask.localEulerAngles = new Vector3(0f, 0f, angleDeg);

        backPageImage.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
        backPageImage.rectTransform.localEulerAngles = new Vector3(0f, 0f, angleDeg * 2f);

        Vector2 mirroredOrigin = new Vector2(-originCorner.x, originCorner.y);
        Vector2 rotatedMirroredOrigin = RotateVector(mirroredOrigin, angleRad * 2f);
        Vector2 backCenterInRoot = cornerPos - rotatedMirroredOrigin;
        backPageImage.rectTransform.position = overlayRoot.TransformPoint(backCenterInRoot);

        // 3. Ombres dynamiques
        float shadowAlpha = Mathf.Sin(t * Mathf.PI);

        castShadowRect.anchoredPosition = midPoint;
        castShadowRect.localEulerAngles = new Vector3(0f, 0f, angleDeg);
        Color cShadow = castShadowImage.color;
        cShadow.a = shadowAlpha;
        castShadowImage.color = cShadow;

        creaseShadowRect.position = overlayRoot.TransformPoint(midPoint);
        creaseShadowRect.localEulerAngles = new Vector3(0f, 0f, -angleDeg);
        Color fShadow = creaseShadowImage.color;
        fShadow.a = shadowAlpha;
        creaseShadowImage.color = fShadow;
    }

    private void CenterWithPageSize(RectTransform rt)
    {
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = pageSize;
    }

    private void StretchToParent(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.pivot = new Vector2(0.5f, 0.5f);
    }

    private Vector2 RotateVector(Vector2 v, float rad)
    {
        float cos = Mathf.Cos(rad);
        float sin = Mathf.Sin(rad);
        return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
    }

    private RectTransform CreateHalfPlaneMask(string objectName, Transform parent)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Mask));
        go.transform.SetParent(parent, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.pivot = new Vector2(0f, 0.5f);

        Image img = go.GetComponent<Image>();
        img.sprite = whiteSprite;
        img.raycastTarget = false;

        Mask mask = go.GetComponent<Mask>();
        mask.showMaskGraphic = false;

        return rt;
    }

    private RawImage CreateRawImage(string objectName, Transform parent)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform), typeof(RawImage));
        go.transform.SetParent(parent, false);
        RawImage raw = go.GetComponent<RawImage>();
        raw.raycastTarget = false;
        return raw;
    }

    private Texture2D CapturePage(Texture2D targetTex)
    {
        overlayRoot.sizeDelta = pageSize;

        Vector3[] corners = new Vector3[4];
        overlayRoot.GetWorldCorners(corners);

        Canvas rootCanvas = pageRect.GetComponentInParent<Canvas>().rootCanvas;
        Camera cam = rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : rootCanvas.worldCamera;

        Vector2 min = RectTransformUtility.WorldToScreenPoint(cam, corners[0]);
        Vector2 max = RectTransformUtility.WorldToScreenPoint(cam, corners[2]);

        int x = Mathf.Clamp(Mathf.RoundToInt(min.x), 0, Screen.width - 1);
        int y = Mathf.Clamp(Mathf.RoundToInt(min.y), 0, Screen.height - 1);
        int w = Mathf.Clamp(Mathf.RoundToInt(max.x - min.x), 1, Screen.width - x);
        int h = Mathf.Clamp(Mathf.RoundToInt(max.y - min.y), 1, Screen.height - y);

        if (targetTex == null || targetTex.width != w || targetTex.height != h)
        {
            if (targetTex != null) Destroy(targetTex);
            targetTex = new Texture2D(w, h, TextureFormat.RGB24, false);
            targetTex.wrapMode = TextureWrapMode.Clamp;
        }

        targetTex.ReadPixels(new Rect(x, y, w, h), 0, 0);
        targetTex.Apply();
        return targetTex;
    }

    private Sprite CreateSolidWhiteSprite()
    {
        Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        tex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f));
    }

    private Sprite CreateGradientSprite(float leftAlpha, float rightAlpha, float power)
    {
        int width = 64;
        Texture2D tex = new Texture2D(width, 1, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;

        for (int i = 0; i < width; i++)
        {
            float normalized = i / (float)(width - 1);
            float alpha = Mathf.Lerp(leftAlpha, rightAlpha, Mathf.Pow(normalized, 1f / power));
            tex.SetPixel(i, 0, new Color(0f, 0f, 0f, alpha));
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, width, 1), new Vector2(0f, 0.5f));
    }

    private void OnDestroy()
    {
        activeTween?.Kill();
        if (texA != null) Destroy(texA);
        if (texB != null) Destroy(texB);
    }
}