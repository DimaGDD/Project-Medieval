using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Game.Core.Input;

namespace Game.Features.Player
{
    public class PlayerInputHandler : MonoBehaviour
    {
        public event Action JumpPressed;
        public event Action InteractPressed;

        private IA_Player _controls;

        public Vector2 LookInput { get; private set; }
        public Vector2 MoveInput { get; private set;  }

        private InputAction _lookAction;
        private InputAction _moveAction;
        private InputAction _jumpAction;
        private InputAction _interactAction;

        private void Awake()
        {
            _controls = new IA_Player();

            _lookAction = _controls.AM_PlayerMain.Look;
            _moveAction = _controls.AM_PlayerMain.Move;
            _jumpAction = _controls.AM_PlayerMain.Jump;
            _interactAction = _controls.AM_PlayerMain.Interact;
        }

        private void OnEnable()
        {
            _controls.AM_PlayerMain.Enable();

            _jumpAction.performed += OnJumpPerformed;
            _interactAction.performed += OnInteractPerformed;
        }

        private void OnDisable()
        {
            _jumpAction.performed -= OnJumpPerformed;
            _interactAction.performed -= OnInteractPerformed;

            _controls.AM_PlayerMain.Disable();
        }

        private void OnDestroy()
        {
            _controls.Dispose();
        }

        private void Update()
        {
            MoveInput = _moveAction.ReadValue<Vector2>();
            LookInput = _lookAction.ReadValue<Vector2>();
        }

        private void OnJumpPerformed(InputAction.CallbackContext context)
        {
            JumpPressed?.Invoke();
        }

        private void OnInteractPerformed(InputAction.CallbackContext context)
        {
            InteractPressed?.Invoke();
        }
    }
}