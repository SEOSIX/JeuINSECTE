using System.Collections;
using System.Collections.Generic;
using GamePlayCore;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;

public class MiniGameManager : MonoBehaviour
{
    [SerializeField] private GameObject instanceMinigameParent;
    
    private GameObject currentMiniGameInstance;
    public MiniGameUI currentMiniGameUI {get; private set;}
    public Insect currentInsect {get; private set;}

    public bool IsMiniGameActive => currentMiniGameInstance != null;
    private bool isTransitioning = false;
    private bool isSucceced;
    private float originalFov;
    private bool fovSaved;

    [HideInInspector]public Coroutine loseCoroutine;

    private InsectData _currentInsectData;
    private void Update()
    {
        if (loseCoroutine != null) return;
    }

    public void DetectForInteraction(Insect insect)
    {
        if (IsMiniGameActive) return;

        Player player = GameManager.instance.player;
        player.isInteracted = false;

        InsectData picked = insect.PickRandomInsect();
        if (picked == null) return;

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

        if (isSucceced)
        {
            isSucceced = false;
            
            gm.player._rb.rotation = Quaternion.Euler(0f, 215f, 0f);
            yield return StartCoroutine(ZoomInPlayer());
            
            // add visual on insectHand
            
            gm.M_UI.journey.getInsectUI.SetActive(true);
            gm.M_UI.journey.getInsectText.text =
                $"Vous avez attrappé un {currentInsect._insectPicked.insectName}!!\n" +
                $"T'es null , t'avais qu'a etre meilleur t'aurai eu un shiny";
            
            yield return StartCoroutine(RevealTextCoroutine(gm.M_UI.journey.getInsectText, 2.5f));
            
            yield return new WaitForSeconds(3f);
            
            gm.M_UI.journey.getInsectUI.SetActive(false);
            
            yield return StartCoroutine(ZoomOutPlayer());
            
            currentInsect = null;
            
        }
        isTransitioning = false;
    }

    private IEnumerator ZoomInPlayer()
    {
        Camera cam = GameManager.instance.cam;
        if (!fovSaved)
        {
            originalFov = cam.fieldOfView;
            fovSaved = true;
        }
        GameManager.instance.M_UI.journey._outMiniGame_UI.SetActive(false);
        PlayerController.canMove = false;
        float targetFov = 4f;
        float durationZoomIn = 0.45f;
        float startFov = cam.fieldOfView;

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / durationZoomIn;
            cam.fieldOfView = Mathf.Lerp(startFov, targetFov, t);
            yield return null;
        }
        cam.fieldOfView = targetFov;
    }

    private IEnumerator ZoomOutPlayer()
    {
        Camera cam = GameManager.instance.cam;

        float startFov = cam.fieldOfView;
        float duration = 0.65f;
        float t = 0f;

        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            cam.fieldOfView = Mathf.Lerp(startFov, originalFov, t);
            yield return null;
        }
        cam.fieldOfView = originalFov;
        fovSaved = false;
        PlayerController.canMove = true;
        GameManager.instance.M_UI.journey._outMiniGame_UI.SetActive(true);
    }
    private IEnumerator RunAwayCoroutine()
    {
        var ai = currentMiniGameUI.aiMovements;

        var text = currentMiniGameUI.loseInsectGo.GetComponent<TextMeshProUGUI>();
        StartCoroutine(RevealTextCoroutine(text, 1f));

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