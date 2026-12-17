using System.Collections;
using System.Threading.Tasks;   
using Unity.VisualScripting;
using UnityEngine;

public class OwnerBehavior : MonoBehaviour
{
    [SerializeField] BoxCollider boxCollider;
    [SerializeField] ObjectToInteractWith interactWith;
    [SerializeField] Transform Target;
    [SerializeField] private OwnerAnimator _animator;
    public bool StartLerp = false;
    public float Step = 0.2f;
    private float _timeWalked = 0f;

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
        _animator.SetAnimation(AnimationType.WALK);
        boxCollider.enabled = false;
        interactWith.OwnerInTheWay = false;
        StartLerp = true;
    }

    private void Lerp()
    {
        
        Vector3 originalPosition = this.gameObject.transform.position;
        Vector3 newPosition = new Vector3(Target.position.x, originalPosition.y, Target.position.z);

        Debug.Log(_timeWalked);

        this.gameObject.transform.position = new Vector3(
            Mathf.Lerp(originalPosition.x, newPosition.x, _timeWalked / 500f),
            originalPosition.y,
            Mathf.Lerp(originalPosition.z, newPosition.z, _timeWalked / 500f)
        );

        if (_timeWalked >= 7f)
        {
            this.gameObject.transform.position = newPosition;
            _animator.SetAnimation(AnimationType.STAND);
            StartLerp = false;
            return;
        }
    }

    void FixedUpdate()
    {
        if (StartLerp) 
        { 
            _timeWalked += Time.deltaTime;
            Lerp(); 
        }
    }

}
