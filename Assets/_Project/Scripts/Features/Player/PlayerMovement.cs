using UnityEngine;
using UnityEngine.InputSystem;
using Game.Features.LevelingSystem;

namespace Game.Features.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMovement : MonoBehaviour, Game.Features.Core.Combat.ITerrainMovement
    {
        public float TerrainSpeed { get; private set; } = 1;
        public float Grip { get; private set; } = 1;
        public void SetTerrain(float speedFactor, float grip)
        {
            TerrainSpeed = Mathf.Clamp01(speedFactor);
            Grip = Mathf.Clamp(grip, .01f, 1);
        }

        public Vector3 TerrainVelocity(Vector3 current, Vector3 desired, float dt)
        {
            var target = desired * TerrainSpeed;
            return Grip >= 1 ? target : Vector3.MoveTowards(current, target, 24f * Grip * dt);
        }
        [Header("Ссылки")]
        [SerializeField] private Transform _cameraTransform;
        [SerializeField] private SO_MovementSettings _movementData;
        [SerializeField] private CharacterStats _stats;

        private PlayerInputHandler _playerInputHandler;

        private float _moveSpeed;
        private float _rotationSpeed;
        private float _gravity;
        private float _jumpHeight;

        private CharacterController _characterController;
        private float _verticalVelocity;
        private Vector3 _horizontalMovement;

        private float _jumpBufferTime;
        private float _coyoteTime;
        private float _jumpBufferCounter;
        private float _coyoteCounter;

        private void Awake()
        {
            _characterController = GetComponent<CharacterController>();
            _playerInputHandler = GetComponent<PlayerInputHandler>();
            _cameraTransform = Camera.main.transform;

            _rotationSpeed = _movementData.RotationSpeed;
            _gravity = _movementData.Gravity;
            _jumpHeight = _movementData.JumpHeight;

            _jumpBufferTime = _movementData.JumpBufferTime;
            _coyoteTime = _movementData.CoyoteTime;

            UpdateMoveSpeed();
        }

        private void Update()
        {
            MoveCharacter();
            UpdateTimers();
            CheckJump();
        }

        private void MoveCharacter()
        {
            CalculateHorizontalMovement();
            CalculateGravity();

            Vector3 finalMovement = _horizontalMovement + new Vector3(0, _verticalVelocity, 0);
            _characterController.Move(finalMovement * Time.deltaTime);
        }

        private void CalculateHorizontalMovement()
        {
            Vector2 input = _playerInputHandler.MoveInput;

            Vector3 forward = _cameraTransform.forward;
            Vector3 right = _cameraTransform.right;

            forward.y = 0f;
            right.y = 0f;
            forward.Normalize();
            right.Normalize();

            Vector3 moveDirection = forward * input.y + right * input.x;

            if (moveDirection.sqrMagnitude > 0.01f)
            {
                float targetAngle = Mathf.Atan2(moveDirection.x, moveDirection.z) * Mathf.Rad2Deg;
                Quaternion targetRotation = Quaternion.Euler(0f, targetAngle, 0f);

                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, _rotationSpeed * Time.deltaTime);

                _horizontalMovement = TerrainVelocity(_horizontalMovement, moveDirection.normalized * _moveSpeed, Time.deltaTime);
            }
            else
            {
                _horizontalMovement = TerrainVelocity(_horizontalMovement, Vector3.zero, Time.deltaTime);
            }
        }

        private void CalculateGravity()
        {
            if (_characterController.isGrounded && _verticalVelocity < 0f)
                _verticalVelocity = -2f;

            _verticalVelocity += _gravity * Time.deltaTime;
        }

        private void OnJumpPerformed()
        {
            _jumpBufferCounter = _jumpBufferTime;
        }

        private void CheckJump()
        {
            if (_jumpBufferCounter > 0f && (_characterController.isGrounded || _coyoteCounter > 0f))
            {
                _verticalVelocity = Mathf.Sqrt(_jumpHeight * -2f * _gravity);

                _jumpBufferCounter = 0f;
                _coyoteCounter = 0f;
            }
        }

        private void UpdateTimers()
        {
            if (_characterController.isGrounded)
                _coyoteCounter = _coyoteTime;
            else
                _coyoteCounter -= Time.deltaTime;

            if (_jumpBufferCounter > 0f)
                _jumpBufferCounter -= Time.deltaTime;
        }

        private void OnEnable()
        {
            _playerInputHandler.JumpPressed += OnJumpPerformed;

            if (_stats != null) _stats.OnStatChanged += HandleStatChanged;
        }

        private void OnDisable()
        {
            _playerInputHandler.JumpPressed -= OnJumpPerformed;

            if (_stats != null) _stats.OnStatChanged -= HandleStatChanged;
        }

        private void HandleStatChanged(StatType type)
        {
            if (type == StatType.MovementSpeed) UpdateMoveSpeed();
        }

        private void UpdateMoveSpeed()
        {
            float bonus = _stats != null ? _stats.GetStat(StatType.MovementSpeed) : 0f;
            _moveSpeed = _movementData.MoveSpeed + bonus;
        }
    }
}
