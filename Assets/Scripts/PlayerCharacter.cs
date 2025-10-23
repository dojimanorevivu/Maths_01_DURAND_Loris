using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using Unity.VisualScripting;
using System.Runtime.CompilerServices;
using UnityEngine.Rendering;

[RequireComponent(typeof(Rigidbody2D))]

public class PlayerCharacter : MonoBehaviour
{
    #region DataStructure
    public enum PhysicState
    {
        Ground,
        Air
    }

    [Serializable]
    private struct MovementValues
    {
        public float MaxSpeed;
        public float Acceleration;
        public float MaxAcceleration;
        public float MaxRun;
        public float AccelerationRun;
        public float MaxAccelerationRun;
        [Tooltip("Range[-1, 1]")] public AnimationCurve AccelerationRunRemapFromVelocityDot;
        [Tooltip("Range[-1, 1]")] public AnimationCurve AccelerationRemapFromVelocityDot;
    }

    [Serializable]
    private struct GravityValues
    {
        public float MaxForce;
        public float Acceleration;
        public float MaxAcceleration;
        public float CoyoteTime;

        public float MaxForceInverted;
        public float AccelerationInverted;
        public float MaxAccelerationInverted;
        public float CoyoteTimeInverted;
        [Tooltip("Range [0,1]")] public AnimationCurve GravityRemapFromCoyoteTime;
    }

    [Serializable]

    private struct JumpValues
    {
        public float ImpulseForce;
        public float Deceleration;
        public float MaxDeceleration;
        [Tooltip("Range [0, 1]")] public AnimationCurve DecelerationFromAirTimer;
        public float Height;
        public float BufferTime;

        public float ImpulseForceInverted;
        public float DecelerationInverted;
        public float MaxDecelerationInverted;
        public float HeightInverted;
        public float BufferTimeInverted;
    }

    #endregion DataStructure

    [Header("Gameplay")]
    [SerializeField] private MovementValues _groundPhysic = new MovementValues();
    [SerializeField] private MovementValues _airPhysic = new MovementValues();
    [SerializeField] private GravityValues _gravityParameters = new GravityValues();
    [SerializeField] private JumpValues _jumpParameters = new JumpValues();
    [SerializeField] private ContactFilter2D _groundContactFilter = new ContactFilter2D();

    [Header("Setup")]
    [SerializeField] private Transform _mesh = null;
    [SerializeField] private float _meshRotationSpeed = 10.0f;

    //Components
    private Rigidbody2D _rigidbody = null;

    //Force
    private Vector2 _forceToAdd = Vector2.zero;
    private Vector2 _forceGravity = Vector2.zero;

    //Mouvement horizontal
    private float _currentHorizontalVelocity = 0.0f;
    private float _movementInput = 0.0f;
    private MovementValues _horizontalPhysics = new MovementValues();

    //Gravité
    private float _currentGravity = 0.0f;
    public bool _isGravityInverted = false;

    //Run
    public bool _isRunning = false;

    //Ground
    private bool _isGrounded  = true;

    //Air
    private float _airTime = 0.0f;
    private bool _isInCoyoteTime = false;

    //Jump
    private float _currentJumpForce = 0.0f;
    private bool _isJumping = false;
    private float _jumpTime = 0.0f;
    private float _startJumpTimer = 0.0f;
    private bool _bufferJump = false;

    //Event appelé quand on touche le sol
    public event Action<PhysicState> OnPhysicStateChanged;
    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody2D>();
        _horizontalPhysics = _groundPhysic;
        CalculateJumpTime();

        // On enregistre le changement de physic à l'event qui détecte le changement d'état du sol
        OnPhysicStateChanged += ChangePhysic;
        OnPhysicStateChanged += ResetGravity;
        OnPhysicStateChanged += CancelJump;
        OnPhysicStateChanged += TryJumpBuffer;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        CalculateJumpTime();
    }
#endif

    private void CalculateJumpTime()
    {
        _jumpTime = _jumpParameters.Height / _jumpParameters.ImpulseForce;
    }

    private void Update()
    {
        RotateMesh(); // dans l'update parce que osef de la physique c'est du visuel
    }

    // pas dépendant du framerate et appelé tous les x temps (project settings > temps)
    private void FixedUpdate()
    {
        //On reset la force à ajouter cette boucle de fixed update
        _forceToAdd = Vector2.zero;

        // Fonction qui détecte si on touche le sol ou non
        // Et on appelle les events associés
        GroundDetection();

        ManageAirTime();

        //Si les inputs étaient dans ce script, la fonction Movement serait appelée ici
        //On effectue tous les calculs physiques
        Movement();
        Gravity();
        JumpForce();        
        //On rajoute la force to add a la vélocité de notre personnage
        _rigidbody.velocity += _forceToAdd;
    }

    private void GroundDetection()
    {
        //On utilise le filtre qui contient l'inclinaison du sol pour savoir si le rigidbody touche le sol ou non
        bool isTouchingGround = _rigidbody.IsTouching(_groundContactFilter);

        //Si le rigidbody touche le sol mais on a en mémoire qu'il ne le touche pas, on est sur la frame où il touche le sol
        if (isTouchingGround && !_isGrounded)
        {
            _isGrounded = true;
            OnPhysicStateChanged.Invoke(PhysicState.Ground);
        }
        //Si le rigidbody ne touche pas le son mais on a en mémoire qu'il le touche, on est sur la frame où il quitte le sol
        else if (!isTouchingGround && _isGrounded)
        {
            _isGrounded = false;
            if (!_isJumping)
                _isInCoyoteTime = true;
            OnPhysicStateChanged.Invoke(PhysicState.Air);
        }
    }

    private void ManageAirTime()
    {
        if (!_isGrounded) 
            _airTime += Time.fixedDeltaTime;
    }

    private void ManageCoyoteTime()
    {
        if (_airTime > _gravityParameters.CoyoteTime)
            _isInCoyoteTime = false;
    }
    private void ChangePhysic(PhysicState groundState)
    {
        // On change la physique en fonction de si le joueur est au sol ou non
        if (groundState == PhysicState.Ground)
            _horizontalPhysics = _groundPhysic;
        else if (groundState == PhysicState.Air)
            _horizontalPhysics = _airPhysic;
    }

    public void Movement()
    {

        float wantedSpeed = _isRunning ? _horizontalPhysics.MaxRun : _horizontalPhysics.MaxSpeed;
        float wantedAcceleration = _isRunning ? _horizontalPhysics.AccelerationRun : _horizontalPhysics.Acceleration;
        float maxSpeed = wantedSpeed * _movementInput;

        float velocityDot = Mathf.Clamp(_rigidbody.velocity.x * maxSpeed, -1.0f, 1.0f);
        velocityDot = _horizontalPhysics.AccelerationRemapFromVelocityDot.Evaluate(velocityDot);
        //velocityDot = _isRunning ? _horizontalPhysics.AccelerationRemapFromVelocityDot.Evaluate(velocityDot) : _horizontalPhysics.AccelerationRunRemapFromVelocityDot.Evaluate(velocityDot);
        float acceleration = wantedAcceleration * velocityDot * Time.fixedDeltaTime;
        

        //On fait avancer notre vitesse actuelle vers la max speed en fonction de l'acceleration
        _currentHorizontalVelocity = Mathf.MoveTowards(_currentHorizontalVelocity, maxSpeed, acceleration);

        //On calcul l'écart entre la vélocité actuelle du rigidbody et la vélocité cible
        float velocityDelta = _currentHorizontalVelocity - _rigidbody.velocity.x;

        //On clamp le delta de vélocité avec l'acceleration maximum en négatif et positif pour éviter des bugs dans la physic
        velocityDelta = Mathf.Clamp(velocityDelta, -_horizontalPhysics.MaxAcceleration, _horizontalPhysics.MaxAcceleration);

        _forceToAdd.x += velocityDelta;

    }

    private void RotateMesh()
    {
        if (_currentHorizontalVelocity == 0.0f) // s'il bouge pas osef
            return;

        //On récupère la rotation actuelle du mesh
        float currentRotation = _mesh.eulerAngles.y;

        // On définit la rotation cible en fonction de la vélocité du personnage
        //90 à droite / 270 à gauche
        float targetRotation = _currentHorizontalVelocity > 0.0f ? 90.0f : 270f;


        // On interpole les rotations
        float newRotation = Mathf.MoveTowards(currentRotation, targetRotation, _meshRotationSpeed * Time.deltaTime);

        // On applique la nouvelle rotation au mesh
        _mesh.rotation = Quaternion.Euler(0.0f, newRotation, 0.0f);
    }

    private void Gravity()
    {
        if (_isGrounded || _isJumping)
            return;

        float coyoteTimeRatio = _isGravityInverted ? Mathf.Clamp01(_airTime / _gravityParameters.CoyoteTimeInverted) : Mathf.Clamp01(_airTime / _gravityParameters.CoyoteTime);
        float coyoteTimeFactor = _isInCoyoteTime ? _gravityParameters.GravityRemapFromCoyoteTime.Evaluate(coyoteTimeRatio) : 1.0f;
        float acceleration = _isGravityInverted ? _gravityParameters.AccelerationInverted * _gravityParameters.GravityRemapFromCoyoteTime.Evaluate(coyoteTimeRatio) * Time.fixedDeltaTime : _gravityParameters.Acceleration * _gravityParameters.GravityRemapFromCoyoteTime.Evaluate(coyoteTimeRatio) * Time.fixedDeltaTime;

        _currentGravity = _isGravityInverted ? Mathf.MoveTowards(_currentGravity, _gravityParameters.MaxForceInverted, acceleration) : Mathf.MoveTowards(_currentGravity, _gravityParameters.MaxForce, acceleration);

        float velocityDelta = _currentGravity - _rigidbody.velocity.y;
        velocityDelta = _isGravityInverted ? Mathf.Clamp(velocityDelta, -_gravityParameters.MaxAccelerationInverted, 0.0f) : Mathf.Clamp(velocityDelta, -_gravityParameters.MaxAcceleration, 0.0f);

        _forceToAdd.y += velocityDelta;
    }

    private void ResetGravity(PhysicState physicState)
    {
        if (physicState != PhysicState.Air)
        {
            _currentGravity = 0.0f;
            _rigidbody.velocity = new Vector2(_rigidbody.velocity.x, 0.0f);
            _airTime = 0.0f;
        }
    }

    public void GetMovementInput(float input)
    {
        _movementInput = input;
    }

    public void StartJump()
    {
        if((!_isGrounded && !_isInCoyoteTime) || _isJumping)
        {
            _bufferJump = true;
            Invoke(nameof(StopJumpBuffer), _jumpParameters.BufferTime);
            return;
        }
            

        _currentJumpForce = _jumpParameters.ImpulseForce;
        _rigidbody.velocity = new Vector2(_rigidbody.velocity.x, _currentJumpForce);
        _isJumping = true;
        _isInCoyoteTime = false;
        _startJumpTimer = _airTime;
    }

    private void StopJumpBuffer()
    {
        _bufferJump = false;
    }

    public void JumpForce()
    {
        if (!_isJumping) 
            return;

        float jumpTimeRatio = Mathf.Clamp01((_airTime - _startJumpTimer) / _jumpTime);
        float deceleration = _jumpParameters.Deceleration *_jumpParameters.DecelerationFromAirTimer.Evaluate(jumpTimeRatio) * Time.fixedDeltaTime;

        _currentJumpForce = Mathf.MoveTowards(_currentJumpForce, 0.0f, deceleration);

        float velocityDelta = _currentJumpForce - _rigidbody.velocity.y;
        velocityDelta = Mathf.Clamp(velocityDelta, -_jumpParameters.MaxDeceleration, 0.0f);

        _forceToAdd.y += velocityDelta;

        if(jumpTimeRatio >= 1)
        {
            _isJumping = false;
            _currentJumpForce = 0.0f;
        }
    }

    private void CancelJump(PhysicState state)
    {
        if (state != PhysicState.Air)
        {
            _isJumping = false;
            _currentJumpForce = 0.0f;
        }
    }

    private void TryJumpBuffer(PhysicState state)
    {
        if (state != PhysicState.Air && _bufferJump)
        {
            StartJump();
            _bufferJump = false;
            CancelInvoke(nameof(StopJumpBuffer));
        }
    }
    public void ActionOne()
    {
        _isRunning = !_isRunning;
    }

    public void ActionTwo()
    {
        _isGravityInverted = !_isGravityInverted;
    }   

}