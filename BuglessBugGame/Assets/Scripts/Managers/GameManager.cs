using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    [Serializable]
    public class SceneSpawn
    {
        public string sceneName;
        public Transform spawnPoint;
    }

    public static GameManager instance { get; private set; }

    private UIManager uiManager;
    private MiniGameManager miniGameManager;
    private Encyclopedia moduleEncyclopedia;

    [Header("Public")]
    public Player player;
    public Camera cam;

    [Header("Spawns")]
    [SerializeField] private SceneSpawn[] sceneSpawns;

    [Header("ScenesName")]
    public string _lobbySceneName;

    public UIManager M_UI => uiManager;
    public MiniGameManager M_MiniGameManager => miniGameManager;

    private void Awake()
    {
        Application.targetFrameRate = 30;
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else { Destroy(gameObject); return; }

        Init();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void Init()
    {
        uiManager = GetComponent<UIManager>();
        miniGameManager = GetComponent<MiniGameManager>();
        moduleEncyclopedia = GetComponentInChildren<Encyclopedia>();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        StartCoroutine(ApplyAfterFrame(scene.name));
    }

    private System.Collections.IEnumerator ApplyAfterFrame(string sceneName)
    {
        yield return null;
        ViewManaging(sceneName);
    }

    private Transform GetSpawn(string sceneName)
    {
        foreach (var s in sceneSpawns)
        {
            if (s.sceneName == sceneName && s.spawnPoint != null)
                return s.spawnPoint;
        }
        return null;
    }

    private void MovePlayerTo(Transform spawn)
    {
        if (spawn == null) return;

        var cc = player.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;

        var agent = player.GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (agent != null) agent.Warp(spawn.position);

        player.transform.SetPositionAndRotation(spawn.position, spawn.rotation);

        var rb = player.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.position = spawn.position;
            rb.rotation = spawn.rotation;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        Physics.SyncTransforms();

        if (cc != null) cc.enabled = true;
    }

    private void ViewManaging(string sceneName)
    {
        bool isLobby = sceneName == _lobbySceneName;

        MovePlayerTo(GetSpawn(sceneName));

        M_UI.lobby._parentLobbyUI.SetActive(isLobby);
        M_UI.journey._parentJourney.SetActive(!isLobby);
        M_UI.isUiActive = isLobby;
        cam.gameObject.SetActive(!isLobby);
        PlayerController.canMove = !isLobby;
    }
}