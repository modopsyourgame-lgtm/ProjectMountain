using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectMountain
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class FirstPersonMotor : MonoBehaviour
    {
        private CharacterController body;
        private Camera eyes;
        private GameBalance balance;
        private float pitch, verticalSpeed;

        public void Initialize(Camera camera, GameBalance settings)
        {
            body = GetComponent<CharacterController>();
            balance = settings;
            body.height = balance.playerHeight;
            body.radius = balance.playerRadius;
            body.center = Vector3.up * (body.height * .5f);
            body.slopeLimit = balance.slopeLimit;
            body.stepOffset = balance.stepHeight;
            body.minMoveDistance = 0;
            eyes = camera;
            eyes.transform.SetParent(transform, false);
            eyes.transform.localPosition = Vector3.up * balance.eyeHeight;
            eyes.transform.localRotation = Quaternion.identity;
        }

        public void Tick(Keyboard keys, Mouse mouse, float speedMultiplier)
        {
            if (mouse != null)
            {
                Vector2 look = mouse.delta.ReadValue() * balance.mouseSensitivity;
                transform.Rotate(Vector3.up, look.x);
                pitch = Mathf.Clamp(pitch - look.y, -balance.lookLimit, balance.lookLimit);
                eyes.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
            }

            var direction = Vector2.zero;
            bool sprint = false;
            bool jump = false;
            if (keys != null)
            {
                direction.x = (keys.dKey.isPressed ? 1 : 0) - (keys.aKey.isPressed ? 1 : 0);
                direction.y = (keys.wKey.isPressed ? 1 : 0) - (keys.sKey.isPressed ? 1 : 0);
                sprint = keys.shiftKey.isPressed;
                jump = keys.spaceKey.wasPressedThisFrame;
            }

            if (body.isGrounded && verticalSpeed <= 0)
                verticalSpeed = jump ? Mathf.Sqrt(2 * balance.gravity * balance.jumpHeight) : -balance.gravity * Time.deltaTime;
            verticalSpeed -= balance.gravity * Time.deltaTime;
            direction = Vector2.ClampMagnitude(direction, 1);
            float speed = balance.walkSpeed * speedMultiplier * (sprint ? balance.sprintMultiplier : 1);
            Vector3 movement = (transform.right * direction.x + transform.forward * direction.y) * speed;
            body.Move((movement + Vector3.up * verticalSpeed) * Time.deltaTime);
            if (transform.position.y < -balance.playerHeight)
            {
                body.enabled = false;
                transform.position = balance.spawnPosition;
                body.enabled = true;
                verticalSpeed = 0;
            }
        }
    }
}
