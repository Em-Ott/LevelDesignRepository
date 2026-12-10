using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMove : MonoBehaviour
{
    [SerializeField]
    private float _moveSpeed;

    [Header("Proximity Slowdown")]
    [SerializeField]
    private Transform _slowTarget; //The owner
    [SerializeField]
    private float _slowRadius = 10f;
    [SerializeField]
    private float _minSpeed = 1f;

    private Rigidbody _rigidBody;
    private InputAction _movementAction;
    private Transform _playerTransform;
    private Vector2 _movementInput = Vector2.zero;
    private bool _allowMove = true;

    public bool _oppositeDir = false;
    public Transform Target { get; set; }
    public float Step { get; set; }

    void Awake()
    {
        _movementAction = InputSystem.actions.FindAction("Move");
        _movementAction.performed += HandleMovement;
        _movementAction.canceled += HandleMovement;
        _rigidBody = GetComponentInChildren<Rigidbody>();
        if (!_rigidBody) { Debug.Log("Please attach a rigidbody to player."); }
        _playerTransform = _rigidBody.transform;
        GetComponent<PlayerAge>().OnChangeAgeForSpeed += ChangeSpeed;
    }

    void FixedUpdate()
    {
        if (!_allowMove) { return; }
        if (_oppositeDir)
        {
            Lerp();
        }

        float effectiveSpeed = _moveSpeed;

        // checking the movement direction first
        Vector3 moveDir = (_playerTransform.forward * _movementInput.y) + (_playerTransform.right * _movementInput.x);

        if (_slowTarget != null && _slowRadius > 0f && moveDir.sqrMagnitude > 0.001f)
        {
            Vector3 toTarget = _slowTarget.position - _playerTransform.position;
            toTarget.y = 0f;

            float distance = toTarget.magnitude;

            if (distance < _slowRadius)
            {
                float towardFactor = Vector3.Dot(moveDir.normalized, toTarget.normalized); // > 0 means moving towards, <= 0 moving away

                if (towardFactor > 0f)
                {
                    float t = Mathf.Clamp01(distance / _slowRadius);
                    float clampedMinSpeed = Mathf.Min(_minSpeed, _moveSpeed);
                    float slowedSpeed = Mathf.Lerp(clampedMinSpeed, _moveSpeed, t);

                    effectiveSpeed = Mathf.Lerp(_moveSpeed, slowedSpeed, towardFactor);
                }
            }
        }

        _rigidBody.linearVelocity = moveDir * effectiveSpeed;
    }


    public void Lerp()
    {
        _rigidBody.position = Vector3.Lerp(_rigidBody.position, Target.position, Step * Time.deltaTime);

        float sqrDistance = (_rigidBody.position - Target.position).sqrMagnitude;

        if (sqrDistance <= 0.5f)
        {
            _rigidBody.position = Target.position;
            _oppositeDir = false;
            Debug.Log("[PlayerMove] - opposite direction is false now");
            return;
        }
    }

    public void AllowMove(bool allowed)
    {
        _allowMove = allowed;
        if (!allowed)
        {
            _rigidBody.linearVelocity = Vector3.zero;
        }
    }

    public void HandleMovement(InputAction.CallbackContext movementInformation)
    {
        if (movementInformation.performed)
        {
            _movementInput = movementInformation.ReadValue<Vector2>();
        }
        else if (movementInformation.canceled)
        {
            _movementInput = Vector2.zero;
        }
    }

    private void ChangeSpeed(float speed)
    {
        _moveSpeed = speed;
    }

    public void SetSlowTarget(Transform newTarget)
    {
        _slowTarget = newTarget;

        if (GetComponent<PlayerAge>().Age != Age.Kitten)
        {
            _slowTarget = null;
        }
    }


    void OnDrawGizmosSelected()
    {
        if (_slowTarget != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(_slowTarget.position, _slowRadius);
        }
    }
}
