using System.Collections;
using Unity.VisualScripting;
using UnityEngine;

public class OwnerBehavior : MonoBehaviour
{
    [SerializeField] BoxCollider boxCollider;
    [SerializeField] ObjectToInteractWith interactWith;
    [SerializeField] Transform Target;
    public bool StartLerp = false;
    public float Step = 0.2f;

    private void OnTriggerEnter(Collider other)
    {
        // Check if the object entering the trigger has a specific tag
        if (other.transform.root.CompareTag("Player"))
        {
            Debug.Log("Player entered the trigger!");
            interactWith.OwnerInTheWay = true;
            StartCoroutine(OwnerWait());

        }
    }

    private IEnumerator OwnerWait()
    {
        yield return new WaitForSeconds(5f);
        boxCollider.enabled = false;
        interactWith.OwnerInTheWay = false;
        StartLerp = true;
    }

    public void Lerp()
    {
        Vector3 currentPos = transform.position;
        transform.position = new Vector3(
            Mathf.Lerp(currentPos.x, Target.position.x, Step * Time.deltaTime),
            currentPos.y,
            Mathf.Lerp(currentPos.z, Target.position.z, Step * Time.deltaTime)
        );
    }

    void FixedUpdate()
    {
        if (StartLerp) { Lerp(); }

    }

}
