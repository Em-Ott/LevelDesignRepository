using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMove : MonoBehaviour
{
    [SerializeField]
    private float _moveSpeed;

    [Header("Proximity Slowdown")]
    [SerializeField]
    private Transform _slowTarget;
    [SerializeField]
    private float _slowRadius = 10f;
    [SerializeField]
    private float _minSpeed = 1f;

    [Header("Cat Jump Settings")]
    [SerializeField]
    private Transform _cameraTransform;
    [SerializeField]
    private float _crouchDepth = 0.25f;
    [SerializeField]
    private float _prepDuration = 0.15f;
    [SerializeField]
    private float _kittenJumpForce = 5.5f;
    [SerializeField]
    private float _kittenRandomPush = 4.5f;
    [SerializeField]
    private float _adultJumpForce = 8.5f;
    [SerializeField]
    private float _sickJumpForce = 3.5f;

    [Header("Ground Check")]
    [SerializeField]
    private LayerMask _groundLayer;
    [SerializeField]
    private float _groundCheckOffset = 0.5f;
    [SerializeField]
    private float _groundCheckRadius = 0.25f;

    private Rigidbody _rigidBody;
    private InputAction _movementAction;
    private InputAction _jumpAction;
    private Transform _playerTransform;
    private PlayerAge _playerAge;

    private Vector2 _movementInput = Vector2.zero;
    private bool _allowMove = true;
    private bool _isGrounded;
    private bool _isPreparingJump;
    private Vector3 _defaultCameraLocalPos;
    private Vector3 _kittenAirVelocity = Vector3.zero;
    private bool _isKittenJumping = false;
    private float _kittenJumpStartTime = 0f;

    private bool _wasGrounded;
    private Vector3 _wallNormal = Vector3.zero;
    private CatNoisePicker _catNoisePicker;
    private float _lastSickLandTime = -10f;
    private const float SICK_LAND_COOLDOWN = 0.5f;
    public SceneProgression _sceneProgression;


    public bool _oppositeDir = false;
    public Transform Target { get; set; }
    public float Step { get; set; }

    void Awake()
    {
        _movementAction = InputSystem.actions.FindAction("Move");
        _movementAction.performed += HandleMovement;
        _movementAction.canceled += HandleMovement;

        _jumpAction = InputSystem.actions.FindAction("Jump");
        if (_jumpAction != null)
        {
            _jumpAction.performed += HandleJump;
        }

        _rigidBody = GetComponentInChildren<Rigidbody>();
        if (!_rigidBody) { Debug.Log("Please attach a rigidbody to player."); }
        _playerTransform = _rigidBody.transform;

        if (_cameraTransform == null)
        {
            Camera cam = GetComponentInChildren<Camera>();
            if (cam != null) { _cameraTransform = cam.transform; }
        }

        if (_cameraTransform != null)
        {
            _defaultCameraLocalPos = _cameraTransform.localPosition;
        }

        _playerAge = GetComponent<PlayerAge>();
        _playerAge.OnChangeAgeForSpeed += ChangeSpeed;
        _catNoisePicker = GetComponent<CatNoisePicker>();

    }


    void FixedUpdate()
    {
        CheckGrounded();

        if (!_allowMove) { return; }
        if (_oppositeDir)
        {
            Lerp();
        }

        float effectiveSpeed = _moveSpeed;
        Vector3 moveDir = (_playerTransform.forward * _movementInput.y) + (_playerTransform.right * _movementInput.x);
        moveDir.y = 0f;

        if (_wallNormal != Vector3.zero && Vector3.Dot(moveDir, _wallNormal) < 0f)
        {
            moveDir = Vector3.ProjectOnPlane(moveDir, _wallNormal);
        }

        if (_slowTarget != null && _slowRadius > 0f && moveDir.sqrMagnitude > 0.001f)
        {
            Vector3 toTarget = _slowTarget.position - _playerTransform.position;
            toTarget.y = 0f;
            float distance = toTarget.magnitude;

            if (distance < _slowRadius)
            {
                float towardFactor = Vector3.Dot(moveDir.normalized, toTarget.normalized);
                if (towardFactor > 0f)
                {
                    float t = Mathf.Clamp01(distance / _slowRadius);
                    float clampedMinSpeed = Mathf.Min(_minSpeed, _moveSpeed);
                    float slowedSpeed = Mathf.Lerp(clampedMinSpeed, _moveSpeed, t);
                    effectiveSpeed = Mathf.Lerp(_moveSpeed, slowedSpeed, towardFactor);
                }
            }
        }

        Vector3 horizontalVelocity = moveDir * effectiveSpeed;

        if (_isKittenJumping)
        {
            horizontalVelocity = _kittenAirVelocity;
        }

        _rigidBody.linearVelocity = new Vector3(
            horizontalVelocity.x,
            _rigidBody.linearVelocity.y,
            horizontalVelocity.z
        );

        _wallNormal = Vector3.zero;
    }

    private void CheckGrounded()
    {
        Vector3 checkPos = _playerTransform.position + Vector3.down * _groundCheckOffset;
        _isGrounded = Physics.CheckSphere(checkPos, _groundCheckRadius, _groundLayer);

        // Only trigger if:
        // 1. Just became grounded (!_wasGrounded && _isGrounded)
        // 2. We are in scene play-third
        // 3. Cat was actually falling or descending (_rigidBody.linearVelocity.y <= 0.1f)
        // 4. Cooldown has passed so physics micro-bounces don't double-trigger
        if (!_wasGrounded && _isGrounded && _sceneProgression.Phase == GamePhases.Play_Third)
        {
            if (_rigidBody.linearVelocity.y <= 0.1f && Time.time >= _lastSickLandTime + SICK_LAND_COOLDOWN)
            {
                _lastSickLandTime = Time.time;
                OnSickLandedOnGround();
            }
        }

        if (_isKittenJumping && Time.time > _kittenJumpStartTime + 0.15f && _isGrounded && _rigidBody.linearVelocity.y <= 0.05f)
        {
            _isKittenJumping = false;
            _kittenAirVelocity = Vector3.zero;
        }

        _wasGrounded = _isGrounded;
    }

    private void OnSickLandedOnGround()
    {
        int rand = Random.Range(0, 3);
        if (_catNoisePicker != null && rand == 2)
        {
            _catNoisePicker.InPain();
        }
    }


    void OnCollisionStay(Collision collision)
    {
        foreach (ContactPoint contact in collision.contacts)
        {
            if (contact.normal.y < 0.5f)
            {
                _wallNormal = contact.normal;
            }
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        if (_isKittenJumping && Time.time > _kittenJumpStartTime + 0.1f)
        {
            _isKittenJumping = false;
            _kittenAirVelocity = Vector3.zero;
        }
    }

    private void HandleJump(InputAction.CallbackContext context)
    {
        if (!_allowMove || !_isGrounded || _isPreparingJump) { return; }
        StartCoroutine(CatJumpRoutine());
    }

    private IEnumerator CatJumpRoutine()
    {
        _isPreparingJump = true;

        float elapsed = 0f;
        Vector3 crouchedPos = _defaultCameraLocalPos - new Vector3(0f, _crouchDepth, 0f);

        while (elapsed < _prepDuration)
        {
            elapsed += Time.deltaTime;
            if (_cameraTransform != null)
            {
                _cameraTransform.localPosition = Vector3.Lerp(_defaultCameraLocalPos, crouchedPos, elapsed / _prepDuration);
            }
            yield return null;
        }

        // jump depending on age
        float jumpForce = _adultJumpForce;
        _kittenAirVelocity = Vector3.zero;

        switch (_playerAge.Age)
        {
            case Age.Kitten:
                jumpForce = _kittenJumpForce;
                Vector2 randomCircle = UnityEngine.Random.insideUnitCircle.normalized;
                _kittenAirVelocity = new Vector3(randomCircle.x, 0f, randomCircle.y) * _kittenRandomPush;
                _isKittenJumping = true;
                _kittenJumpStartTime = Time.time;
                break;

            case Age.Adult:
                jumpForce = _adultJumpForce;
                break;

            case Age.Sick:
                jumpForce = _sickJumpForce;
                break;
        }

        _rigidBody.linearVelocity = new Vector3(_rigidBody.linearVelocity.x, jumpForce, _rigidBody.linearVelocity.z);

        elapsed = 0f;
        float recoverDuration = _prepDuration * 0.75f;
        while (elapsed < recoverDuration)
        {
            elapsed += Time.deltaTime;
            if (_cameraTransform != null)
            {
                _cameraTransform.localPosition = Vector3.Lerp(crouchedPos, _defaultCameraLocalPos, elapsed / recoverDuration);
            }
            yield return null;
        }

        if (_cameraTransform != null)
        {
            _cameraTransform.localPosition = _defaultCameraLocalPos;
        }

        _isPreparingJump = false;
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
    }

    void OnDrawGizmosSelected()
    {
        if (_slowTarget != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(_slowTarget.position, _slowRadius);
        }

        // Visualizes the ground check sphere at the cat's feet in red/green
        Transform origin = _playerTransform != null ? _playerTransform : transform;
        Gizmos.color = _isGrounded ? Color.green : Color.red;
        Gizmos.DrawWireSphere(origin.position + Vector3.down * _groundCheckOffset, _groundCheckRadius);
    }


}
