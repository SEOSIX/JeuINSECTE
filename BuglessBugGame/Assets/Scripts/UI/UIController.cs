using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class UIController : MonoBehaviour
{
    [Header("Buttons")]
    [SerializeField] public Button _catchButton;

    [Header("routines")]
    private Coroutine catchCoroutine;
    private bool isCatching = false;
    
    private void Start()
    {
        _catchButton.onClick.AddListener(CatchInsect);
    }

    private void CatchInsect()
    {
        if (isCatching) return;

        Player player = GameManager.instance.player;
        if (player == null) return;

        catchCoroutine = StartCoroutine(CatchInsectCoroutine(player));
    }

    private IEnumerator CatchInsectCoroutine(Player player)
    {
        isCatching = true;

        player.animationManager.SetCatch();
        yield return new WaitForSeconds(0.7f);
        
        player.isInteracted = true;

        isCatching = false;
    }
}