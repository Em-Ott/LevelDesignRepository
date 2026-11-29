using Unity.VisualScripting;
using UnityEngine;

public class Avoidance : MonoBehaviour
{
    private PlayerMove _playerMove;
    public Transform Target;
    public float Step = 0.5f;


    void Start()
    {
        _playerMove = GameObject.FindGameObjectWithTag("Player").GetComponent<PlayerMove>();
        _playerMove.Target = Target;
        _playerMove.Step = Step;
    }
    private void OnTriggerEnter(Collider other)
    {
        // Check if the object entering the trigger has a specific tag
        if (other.CompareTag("Player"))
        {
            Debug.Log("Player entered the avoidance zone!");
            _playerMove._oppositeDir = true;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        // Check if the object entering the trigger has a specific tag
        if (other.CompareTag("Player"))
        {
            Debug.Log("Player exited the avoidance zone!");
        }
    }

}
