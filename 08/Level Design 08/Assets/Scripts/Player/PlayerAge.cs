using System;
using UnityEngine;

public enum Age { None, Kitten, Adult, Sick, Dead }
public class PlayerAge : MonoBehaviour
{
    public Age Age { get; private set; }
    public event Action<float> OnChangeAgeForSpeed;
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
        GameObject camera = GetComponentInChildren<Camera>().gameObject;
        float addNewY = 0.5f;
        switch (Age)
        {
            case Age.None:
                ChangeAge(Age.Kitten);
                OnChangeAgeForSpeed.Invoke(4f);
                camera.transform.position += new Vector3(0, addNewY, 0);
                break;
            case Age.Kitten:
                ChangeAge(Age.Adult);
                OnChangeAgeForSpeed.Invoke(2.5f);
                camera.transform.position += new Vector3(0, addNewY, 0);
                break;
            case Age.Adult:
                ChangeAge(Age.Sick);
                OnChangeAgeForSpeed.Invoke(1.5f);
                camera.transform.position += new Vector3(0, addNewY, 0);
                break;
            case Age.Sick:
                ChangeAge(Age.Dead);
                OnChangeAgeForSpeed.Invoke(0f);
                break;
            case Age.Dead:
                Debug.Log($"[PlayerAge] - Cat died");
                break;
        }

        Debug.Log($"[PlayerAge] - Age: {Age}");

    }

}
