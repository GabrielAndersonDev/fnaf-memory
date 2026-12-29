using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

// controls the game from main menu to gameplay
public class GameManager : MonoBehaviour
{
    public static GameManager Singleton { get; private set; }

    public int night;

    [SerializeField]
    public AnimDifficulty[] defaultDifficulties;
    public AnimDifficulty CustomDifficulty;

    public AnimData[] Anims;
    [SerializeField]
    private AnimData[] baseAnimArr;

    public event Action KillPlayer;
    public event Action NightWin;

    public bool isGameOver;

    public InputSystemUIInputModule inputSystem;

    public InputAction point;
    public Vector2 mousePos;

    public InputAction interact;
    public InputAction move;

    public void Awake()
    {
        if (Singleton != null && Singleton != this)
        {
            Destroy(gameObject);
            return;
        }

        Singleton = this;
        DontDestroyOnLoad(gameObject);


        inputSystem = GameObject.FindWithTag("EventSystem").GetComponent<InputSystemUIInputModule>();
        CustomDifficulty = AnimDifficulty.CreateInstance<AnimDifficulty>();
        AnimsOrder();
    }

    private void AnimsOrder()
    {
        Anims = new AnimData[baseAnimArr.Length];

        foreach (AnimData anim in baseAnimArr)
        {
            Debug.Log(anim.animatronic);
            Debug.Log((int)anim.animatronic);
            Anims[(int)anim.animatronic] = anim;
        }
    }

    private void OnEnable()
    {
        inputSystem.actionsAsset.Enable();
        point = inputSystem.point;
        interact = inputSystem.leftClick;
        move = inputSystem.move;
    }

    private void Update()
    {
        mousePos = point.ReadValue<Vector2>();
    }

    public void StartGame(int night)
    {
        StartCoroutine(StartGameRoutine(night));
    }

    public IEnumerator StartGameRoutine(int night)
    {
        this.night = night;
        isGameOver = false;
        bool isNewSave = SaveManager.Singleton.isNewSave;

        // Function for swapping scenes to gaameplay and taking in night and difficulty info

        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);

        while (!asyncLoad.isDone)
        {
            yield return null;
        }

        StartCoroutine(GameUIManager.Singleton.StartNightDisplay(isNewSave));
    }

    public void StartCustomNight(AnimDifficulty difficulty)
    {
        if (difficulty.difficulty[0] == 1
            && difficulty.difficulty[1] == 9
            && difficulty.difficulty[2] == 8
            && difficulty.difficulty[3] == 7)
        {
            GoldenFreddyKill();
            return;
        }

        CustomDifficulty = difficulty;
        StartGame(difficulty.night);
    }

    public void BeginNight()
    {
        NightManager.Singleton.BeginNightManager();
        PowerManager.Singleton.BeginPowerManager();
        AIManager.Singleton.BeginAIManager();
        OfficeManager.Singleton.BeginOfficeManager();
        CamsManager.Singleton.BeginCamManager();
        GameUIManager.Singleton.BeginUIManager();
    }

    public void OnKillPlayer()
    {
        Debug.LogError("Player was killed, uniplemented");
        isGameOver = true;
        KillPlayer.Invoke();

        EndGame(false);
    }

    public void OnNightWin()
    {
        isGameOver = true;
        NightWin.Invoke();

        EndGame(true);
    }

    private void EndGame(bool isNightWon)
    {
        SceneManager.LoadScene("MainMenu", LoadSceneMode.Single);
        inputSystem = GameObject.FindWithTag("EventSystem").GetComponent<InputSystemUIInputModule>();
        SaveManager.Singleton.SaveNight(isNightWon);
    }

    public void GoldenFreddyKill()
    {
        Debug.LogError("GameManager: Golden Freddy kill not implemented");
        Debug.Break();
    }
}
