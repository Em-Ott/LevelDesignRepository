using System;
using UnityEngine;

public enum Age { None, Kitten, Adult, Sick, Dead }
public class PlayerAge : MonoBehaviour
{
    public Age Age { get; private set; }
    public event Action<float> OnChangeAgeForSpeed;
    public Rigidbody rig;
    public void Start()
    {
        DontDestroyOnLoad(this.gameObject);
        GameObject sceneObj = GameObject.FindGameObjectWithTag("SceneProgressor");
        sceneObj.GetComponent<SceneProgression>().CatAge = this;
        sceneObj.GetComponent<SceneProgression>().PlayerObj = this.gameObject;
        sceneObj.GetComponent<SceneProgression>().walkingSoundSFX = GetComponent<WalkingSoundSFX>();
        this.gameObject.GetComponent<PlayerMove>().enabled = false;
        Age = Age.None;
        ChangeAge();
    }

    private void ChangeAge(Age age)
    {
        Age = age;
        Debug.Log($"[PlayerAge] - Age: {Age}");
    }

    public void ChangeAge()
    {
        switch (Age)
        {
            case Age.None:
                ChangeAge(Age.Kitten);
                OnChangeAgeForSpeed.Invoke(4f);
                break;
            case Age.Kitten:
                ChangeAge(Age.Adult);
                OnChangeAgeForSpeed.Invoke(2.5f);
                break;
            case Age.Adult:
                ChangeAge(Age.Sick);
                OnChangeAgeForSpeed.Invoke(1.5f);
                break;
            case Age.Sick:
                ChangeAge(Age.Dead);
                rig.useGravity = false;
                rig.linearVelocity = new Vector3(0, 0, 0);
                GetComponent<PlayerMove>().AllowMove(false);
                GetComponent<PlayerLookFPov>().AllowLook(false);
                break;
            case Age.Dead:
                break;
        }

    }

    public void ChangeHeight(string scene)
    {
        switch (scene)
        {
            case "Kitchen":
                switch (Age)
                {
                    case Age.Kitten:
                        transform.localScale = new Vector3(0.25f, 0.1f, 0.6f);
                        gameObject.GetComponentInChildren<CapsuleCollider>().radius = 1.35f;
                        break;
                    case Age.Adult:
                        transform.localScale = new Vector3(0.5f, 0.25f, 1.2f);
                        gameObject.GetComponentInChildren<CapsuleCollider>().radius = 0.75f;
                        break;
                    case Age.Sick:
                        transform.localScale = new Vector3(0.35f, 0.20f, 0.84f);
                        gameObject.GetComponentInChildren<CapsuleCollider>().radius = 0.85f;
                        break;
                    case Age.Dead:
                        break;
                }
                break;
            case "Living Room":
                switch (Age)
                {
                    case Age.Kitten:
                        transform.localScale = new Vector3(0.25f, 0.1f, 0.6f);
                        break;
                    case Age.Adult:
                        transform.localScale = new Vector3(0.75f, 0.3f, 1.8f);
                        break;
                    case Age.Sick:
                        transform.localScale = new Vector3(0.35f, 0.20f, 0.84f);
                        break;
                }
                break;
        }
    }


}
