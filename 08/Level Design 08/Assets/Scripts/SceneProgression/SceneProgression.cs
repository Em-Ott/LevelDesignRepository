using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using System.Threading.Tasks;
using System.Collections;


/// <summary>
/// Enum of all the phases in the game
/// _L is for scenes that happen in the living room
/// _K is for scenes that happen in the kitchen
/// </summary>
public enum GamePhases
{
    Title,
    InShelter,
    Play_First,
    Eat_First,
    Play_Second,
    Eat_Second,
    Play_Third,
    Eat_Third,
    Death,
    End
}

/// <summary>
/// A script that handles all of the scene progression from title to end.
/// </summary>
public class SceneProgression : MonoBehaviour
{
    public GamePhases Phase { get; private set; }
    public PlayerAge CatAge { get; set; }
    public GameObject PlayerObj { get; set; }
    public ObjectToInteractWith TargetObjects { get; set; }
    public GameObject ContentWarningScreen;
    public ScreenBlink ScreenBlink;
    public WalkingSoundSFX walkingSoundSFX;
    [SerializeField] private float ShelterWait = 45;

    public void Start()
    {
        Phase = GamePhases.Title;
        ScreenBlink = GetComponent<ScreenBlink>();
        DontDestroyOnLoad(this.gameObject);
        walkingSoundSFX = GetComponent<WalkingSoundSFX>();
    }

    public void Update()
    {
        if (Keyboard.current != null && Keyboard.current.pKey.wasPressedThisFrame)
        {
            ChangePhase();
        }
    }

    public void ChangePlayerPos(Transform transform)
    {
        if (PlayerObj == null)
        {
            PlayerObj = GameObject.FindGameObjectWithTag("Player");
        }

        if (PlayerObj != null)
        {
            PlayerObj.transform.position = transform.position;
        }

        if (CatAge.Age == Age.Dead)
        {
            PlayerObj.transform.localRotation = transform.rotation;
        }

        Debug.Log($"[SceneProgression] - PlayerObj null?: {PlayerObj == null}");
    }

    public void ShowContentWarning()
    {
        _ = WaitForContentWarning();
    }

    public async Task WaitForContentWarning()
    {
        if (!ContentWarningScreen)
        {
            ChangePhase();
            return;
        }

        ContentWarningScreen.SetActive(true);
        float time = 0f;
        while (time < 1f)
        {
            await Awaitable.WaitForSecondsAsync(0.01f);
            time += 0.01f;
        }
        ChangePhase();
    }

    public void ToShelter()
    {
        LoadSceneByName("Shelter");
        StartCoroutine(ToMoveToKitchen());
    }

    private IEnumerator ToMoveToKitchen()
    {
        yield return new WaitForSeconds(ShelterWait);
        ChangePhase();
    }

    public void ToLivingRoom()
    {
        LoadSceneByName("Living Room");
    }

    public void ToKitchen()
    {
        LoadSceneByName("Kitchen");
    }

    public void ToEnd()
    {
        // this is optional, don't know if we're going to implement.
    }

    private void LoadSceneByName(string name)
    {
        SceneManager.LoadScene(name);
    }

    public void ChangePhase()
    {
        switch (Phase)
        {
            case GamePhases.Title:                         // Check the current GamePhase
                Phase = GamePhases.InShelter;              // Change the current to the next corresponding phase
                ToShelter(); // Change the Scene
                break;
            case GamePhases.InShelter:
                Phase = GamePhases.Eat_First;
                ScreenBlink.TriggerBlink("Kitchen", this);
                PlayerObj.GetComponent<PlayerMove>().enabled = true;
                CatAge.ChangeHeight("Kitchen");
                walkingSoundSFX.currentClip = walkingSoundSFX.audioClips[0];
                PlayerObj.GetComponent<PlayerMove>()._sceneProgression = this;
                break;
            case GamePhases.Eat_First:
                Phase = GamePhases.Play_First;
                ScreenBlink.TriggerBlink("Living Room", this);
                CatAge.ChangeHeight("Living Room");
                walkingSoundSFX.currentClip = walkingSoundSFX.audioClips[1];
                break;
            case GamePhases.Play_First:
                Phase = GamePhases.Eat_Second;
                CatAge.ChangeAge();
                ScreenBlink.TriggerBlink("Kitchen", this);
                CatAge.ChangeHeight("Kitchen");
                walkingSoundSFX.currentClip = walkingSoundSFX.audioClips[0];
                break;
            case GamePhases.Eat_Second:
                Phase = GamePhases.Play_Second;
                ScreenBlink.TriggerBlink("Living Room", this);
                CatAge.ChangeHeight("Living Room");
                walkingSoundSFX.currentClip = walkingSoundSFX.audioClips[1];
                break;
            case GamePhases.Play_Second:
                Phase = GamePhases.Eat_Third;
                CatAge.GetComponent<PlayerAge>().ChangeAge();
                ScreenBlink.TriggerBlink("Kitchen", this);
                CatAge.ChangeHeight("Kitchen");
                walkingSoundSFX.currentClip = walkingSoundSFX.audioClips[0];
                break;
            case GamePhases.Eat_Third:
                Phase = GamePhases.Play_Third;
                ScreenBlink.TriggerBlink("Living Room", this);
                CatAge.ChangeHeight("Living Room");
                walkingSoundSFX.currentClip = walkingSoundSFX.audioClips[1];
                break;
            case GamePhases.Play_Third:
                AudioManager audioManager = FindFirstObjectByType<AudioManager>();
                if (audioManager != null && audioManager.TryPlayFarewell(EnterFinalKitchen)) return;
                EnterFinalKitchen();
                return;
            case GamePhases.Death:
                Phase = GamePhases.End;
                ScreenBlink.TriggerBlink("End", this);
                break;
        }

        Debug.Log($"[SceneProgression] - changed to {Phase}");
    }

    private void EnterFinalKitchen()
    {
        Phase = GamePhases.Death;
        CatAge.ChangeAge();
        ScreenBlink.TriggerBlink("Kitchen", this);
        CatAge.ChangeHeight("Kitchen");
        PlayerObj.GetComponent<PlayerMove>().AllowMove(false);
    }
}
