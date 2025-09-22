using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameManager : Singleton<GameManager>
{
    [SerializeField] private HPBarController hpBarController;
    
    private Canvas _canvas;
    private AsyncOperationHandle<GameObject> _playerObjectHandle;
    
    private void Start()
    {
        
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }
    }

    public void SetHP(float hp)
    {
        if (hpBarController != null)
            hpBarController.SetHP(hp);
    }
    
    protected override void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        _canvas = FindCanvas();

        if (scene.name == "Main")
        {
            if (_playerObjectHandle.IsValid())
            {
                Addressables.ReleaseInstance(_playerObjectHandle);
            }
        }
        // InstantiateAsync=생성 ReleaseInstance=제거 (addressable)
        else
        {
            // 커서 설정
            Cursor.visible = false;
            Cursor.lockState = CursorLockMode.Locked;

            // 체력 바 설정
            hpBarController = _canvas.GetComponentInChildren<HPBarController>();
            
            var spawnPoint = GameObject.Find("SpawnPoint");

            if (!_playerObjectHandle.IsValid())
            {
                _playerObjectHandle = Addressables.InstantiateAsync("Ellen"
                    , spawnPoint.transform.position, spawnPoint.transform.rotation);

                _playerObjectHandle.Completed += handle =>
                {
                    DontDestroyOnLoad(handle.Result);
                };
            }
            else
            {
                var playerObject = _playerObjectHandle.Result;
                
                playerObject.transform.position = spawnPoint.transform.position;
                playerObject.transform.rotation = spawnPoint.transform.rotation;
                
                var playerController = playerObject.GetComponent<PlayerController>();
                playerController.Init();
                
                playerObject.SetActive(true);
            }
        }
    }

    protected override void OnSceneUnloaded(Scene scene)
    {
        _canvas = null;

        if (scene.name == "Main")
        {
            
        }
        else
        {
            if (_playerObjectHandle.IsValid())
            {
                var playerObject = _playerObjectHandle.Result;
                playerObject.SetActive(false);
            }
        }
    }

    public void LoadSceneAsync(string sceneName)
    {
        StartCoroutine(LoadSceneAsyncCoroutine(sceneName));
    }

    //비동기로 씬 로드하는 코루틴 함수
    private IEnumerator LoadSceneAsyncCoroutine(string sceneName)
    {
        var loadingPanelPrefab = Resources.Load<GameObject>("Common/LoadingPanel");
        var loadingPanelObject = Instantiate(loadingPanelPrefab, _canvas.transform);
        var loadingPanelController = loadingPanelObject.GetComponent<LoadingPanelController>();
        
        AsyncOperation asyncOperation = SceneManager.LoadSceneAsync(sceneName);
        asyncOperation.allowSceneActivation = false;

        // .Single=일반적인 하나의 씬 로드, .Additive=추가적인 로드(이전 씬이 사라지지 않고 추가로 로드 ex.방 추가 등)
        // SceneManager.LoadScene("Character", LoadSceneMode.Additive)
        
        while (asyncOperation.progress < 0.9f)
        {
            loadingPanelController.SetLoadingBar(asyncOperation.progress);
            yield return null;
        }
        loadingPanelController.SetLoadingBar(1);
        asyncOperation.allowSceneActivation = true;
        
        Destroy(loadingPanelObject);
    }

    public Canvas FindCanvas()
    {
        var canvasObject = GameObject.FindGameObjectWithTag("MainCanvas");
        Canvas canvas;

        if (canvasObject == null)
        {
            canvasObject = new GameObject("MainCanvas");
            canvasObject.AddComponent<Canvas>();
            canvasObject.AddComponent<CanvasScaler>();
            canvasObject.AddComponent<GraphicRaycaster>();
            
            canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObject.tag = "MainCanvas";
        }
        else
        {
            canvas = canvasObject.GetComponent<Canvas>();
        }
        return canvas;
    }
}
