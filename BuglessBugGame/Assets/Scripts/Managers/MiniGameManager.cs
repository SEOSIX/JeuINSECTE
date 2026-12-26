using System.Collections;
using System.Collections.Generic;
using GamePlayCore;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using FMODUnity;

public class MiniGameManager : MonoBehaviour
{
    [SerializeField] private GameObject instanceMinigameParent;
    [SerializeField] private GameObject insectGetGameObject;
    
    private GameObject currentMiniGameInstance;
    public MiniGameUI currentMiniGameUI {get; private set;}
    public Insect currentInsect {get; private set;}

    public bool IsMiniGameActive => currentMiniGameInstance != null;
    private bool isTransitioning = false;
    private bool isSucceced;
    private float originalFov;
    private bool cameraStateSaved;
    private float originalSmoothTime;
    private Vector3 originalOffset;
    private Vector3 originalCamRotation;
    [SerializeField] private EventReference insectlost;
    [SerializeField] private EventReference insectwon;


    [HideInInspector]public Coroutine loseCoroutine;

    private InsectData _currentInsectData;

    private void Awake()
    {
        Init();
    }
    private void Init()
    {
        insectGetGameObject.SetActive(false);
    }
    private void Update()
    {
        if (loseCoroutine != null) return;
    }

    public void DetectForInteraction(Insect insect)
    {
        if (IsMiniGameActive || isTransitioning) return;

        Player player = GameManager.instance.player;
        player.isInteracted = false;

        InsectData picked = insect.PickRandomInsect();
        if (picked == null) return;
        insectGetGameObject.GetComponent<SpriteRenderer>().sprite = picked.insectIcon;

        var insectList = player.playerData.playerInventoryData.insects;
        for (int i = 0; i < insectList.Count; i++)
        {
            if (insectList[i].insect == picked && insectList[i].count == picked.catchCount)
                return;
        }

        if (picked.catchMiniGamePrefabUI == null)
            return;

        StartCoroutine(StartMiniGameRoutine(insect, picked));
    }

    private IEnumerator StartMiniGameRoutine(Insect insect, InsectData picked)
    {
        isTransitioning = true;
        currentInsect = insect;
        _currentInsectData = picked;
        GameManager.instance.M_UI.isUiActive = true;

        yield return TransitionManager.Instance.IrisOut();

        GameManager.instance.M_UI.journey._outMiniGame_UI.SetActive(false);

        currentMiniGameInstance = Instantiate(picked.catchMiniGamePrefabUI, instanceMinigameParent.transform);
        currentMiniGameUI = currentMiniGameInstance.GetComponent<MiniGameUI>();
        
        currentMiniGameUI.Init(this, picked);

        if (currentMiniGameUI.aiMovements != null)
        {
            currentMiniGameUI.aiMovements.InitializeInsect(this);
        }

        currentMiniGameUI.loseInsectGo.SetActive(false);
        MiniGameUI.currentTryCount = picked.tryCount;
        
        yield return TransitionManager.Instance.IrisIn();

        isTransitioning = false;
    }

    public void OnMiniGameSuccess()
    {
        if (currentInsect == null) return;

        GameManager.instance.player.insectPickUp.AddItem(_currentInsectData);
        Destroy(currentInsect.gameObject);

        Player player = GameManager.instance.player;
        player.isInteracted = false;
        isSucceced = true;
        StartCoroutine(CloseMiniGameRoutine());
    }

    public void OnMiniGameFailed()
    {
        MiniGameUI.currentTryCount = currentInsect._insectPicked.tryCount;

        if (loseCoroutine != null) return;
        loseCoroutine = StartCoroutine(RunAwayCoroutine());
        
    }

    private IEnumerator CloseMiniGameRoutine()
    {
        if (isTransitioning) yield break;
        isTransitioning = true;

        GameManager gm = GameManager.instance;
        
        yield return TransitionManager.Instance.IrisOut();

        if (currentMiniGameInstance != null)
        {
            Destroy(currentMiniGameInstance);
        }
        currentMiniGameInstance = null;
        currentMiniGameUI = null;
    
        gm.M_UI.isUiActive = false;
        gm.player.isInteracted = false;
        gm.M_UI.journey._outMiniGame_UI.SetActive(true);

        // Réouverture sur le jeu principal
        yield return TransitionManager.Instance.IrisIn();

        if (isSucceced) //&& !_currentInsectData.isUnlocked)
        {
            isSucceced = false;
            _currentInsectData.isUnlocked = true;
            
            gm.player._rb.rotation = Quaternion.Euler(0f, 245f, 0f);
            gm.player.animationManager.SetGetInsect(true);
            yield return StartCoroutine(ZoomInPlayer());
            
            //visual Insect in HAND + SFX
            insectGetGameObject.SetActive(true);
            RuntimeManager.PlayOneShot(insectwon);
            
            gm.M_UI.journey.getInsectUI.SetActive(true);
            
            //add a specigic description for each insect
            gm.M_UI.journey.getInsectText.text =
                $"Vous avez attrappé un {currentInsect._insectPicked.insectName}!!\n" +
                $"t'avais qu'a etre meilleur t'aurai eu un shiny";
            
            
            yield return StartCoroutine(RevealTextCoroutine(gm.M_UI.journey.getInsectText, 2.5f));
            
            yield return new WaitForSeconds(3f);
            
            gm.M_UI.journey.getInsectUI.SetActive(false);
            
            yield return StartCoroutine(ZoomOutPlayer());
            
            gm.player.animationManager.SetGetInsect(false);
            
            currentInsect = null;
            
        }
        isTransitioning = false;
    }
    private IEnumerator ZoomInPlayer()
    {
        Camera cam = GameManager.instance.cam;
        CameraFollow cameraFollow = cam.GetComponent<CameraFollow>();

        if (!cameraStateSaved)
        {
            originalFov = cam.fieldOfView;
            originalOffset = cameraFollow.offset;
            originalCamRotation = cameraFollow.camRotation;
            originalSmoothTime = cameraFollow.smoothTime;
            cameraStateSaved = true;
        }

        GameManager.instance.M_UI.journey._outMiniGame_UI.SetActive(false);
        PlayerController.canMove = false;
        
        cameraFollow.smoothTime = 0f;
        cameraFollow.lookAtTarget = true;

        float durationZoomIn = 0.85f;
        float startFov = cam.fieldOfView;
        Vector3 startOffset = cameraFollow.offset;

        float targetFov = 16f; 
        Vector3 targetOffset = new Vector3(-4.75f, 1.75f, -5f);

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / durationZoomIn;
            float v = GameManager.instance.M_UI.journey.zoomInSpeedCurve.Evaluate(Mathf.Clamp01(t));
            
            cam.fieldOfView = Mathf.Lerp(startFov, targetFov, v);
            cameraFollow.offset = Vector3.Lerp(startOffset, targetOffset, v);
            
            yield return null;
        }

        cam.fieldOfView = targetFov;
        cameraFollow.offset = targetOffset;
        cameraFollow.camRotation = new Vector3(10f, 45f, 0f);
    }

    private IEnumerator ZoomOutPlayer()
    {
        Camera cam = GameManager.instance.cam;
        CameraFollow cameraFollow = cam.GetComponent<CameraFollow>();
        
        float startFov = cam.fieldOfView;
        Vector3 startOffset = cameraFollow.offset;

        float duration = 0.85f;
        float t = 0f;

        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            float v = GameManager.instance.M_UI.journey.zoomOutSpeedCurve.Evaluate(Mathf.Clamp01(t));
            
            cam.fieldOfView = Mathf.Lerp(startFov, originalFov, v);
            cameraFollow.offset = Vector3.Lerp(startOffset, originalOffset, v);
            
            yield return null;
        }

        cam.fieldOfView = originalFov;
        cameraFollow.offset = originalOffset;
        cameraFollow.camRotation = originalCamRotation;
        cameraFollow.lookAtTarget = false;
        cameraFollow.smoothTime = originalSmoothTime;

        cameraStateSaved = false;
        PlayerController.canMove = true;
        GameManager.instance.M_UI.journey._outMiniGame_UI.SetActive(true);
    }

    private IEnumerator RunAwayCoroutine()
    {
        var ai = currentMiniGameUI.aiMovements;

        var text = currentMiniGameUI.loseInsectGo.GetComponent<TextMeshProUGUI>();
        StartCoroutine(RevealTextCoroutine(text, 1f));
        RuntimeManager.PlayOneShot(insectlost);

        if (ai != null)
        {
            while (!ai.IsOutsideScreen())
            {
                ai.RunAway();
                yield return null;
            }
        }

        yield return new WaitForSeconds(1.5f);

        StartCoroutine(CloseMiniGameRoutine());
        loseCoroutine = null;
    }

    IEnumerator RevealTextCoroutine(TextMeshProUGUI text, float duration)
    {
        if (currentMiniGameUI != null)
        {
            currentMiniGameUI.loseInsectGo.SetActive(true);
        }

        text.maxVisibleCharacters = 0;
        text.ForceMeshUpdate();

        int totalCharacters = text.textInfo.characterCount;
        float t = 0f;

        while (text.maxVisibleCharacters < totalCharacters)
        {
            t += Time.deltaTime;
            text.maxVisibleCharacters = Mathf.Min(totalCharacters, Mathf.FloorToInt(t / duration * totalCharacters));
            yield return null;
        }

        text.maxVisibleCharacters = totalCharacters;
    }
}