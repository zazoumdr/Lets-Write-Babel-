using UnityEngine;

namespace Babel
{
    /// <summary>
    /// Simple first-person movement: WASD to walk, Shift to run, mouse to look.
    /// Click the game view to capture the mouse; Esc opens the pause menu.
    /// Needs a CharacterController on the same object.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [Header("Caméra")]
        [Tooltip("L'objet qui porte la caméra, à hauteur des yeux (environ 1,65 m). Il tourne de haut en bas ; le joueur tourne de gauche à droite.")]
        public Transform cameraPivot;
        [Tooltip("Sensibilité de la souris.")]
        [Range(0.1f, 10f)] public float lookSensitivity = 2f;
        [Tooltip("Inverse le regard haut/bas.")]
        public bool invertY;
        [Tooltip("Angle maximum pour regarder vers le haut ou le bas, en degrés.")]
        [Range(10f, 89f)] public float maxLookAngle = 85f;

        [Header("Déplacement")]
        [Tooltip("Vitesse de marche, en mètres par seconde.")]
        [Min(0)] public float walkSpeed = 4f;
        [Tooltip("Vitesse de course (Maj), en mètres par seconde.")]
        [Min(0)] public float runSpeed = 6.5f;
        [Tooltip("Gravité, en m/s² (négatif = vers le bas).")]
        public float gravity = -20f;

        /// <summary>True while the player is sitting: no walking, no looking around.</summary>
        public bool Locked { get; set; }

        CharacterController controller;
        float pitch;
        float verticalSpeed;

        void Awake() { controller = GetComponent<CharacterController>(); }

        void Start() { SetCursorLocked(true); }

        /// <summary>Points the camera up (negative) or down (positive), in degrees.</summary>
        public void SetPitch(float degrees)
        {
            pitch = Mathf.Clamp(degrees, -maxLookAngle, maxLookAngle);
            if (cameraPivot != null) cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        public static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        void Update()
        {
            if (InputShim.UIOpen || Locked) return;

            if (Cursor.lockState != CursorLockMode.Locked)
            {
                if (InputShim.ClickPressed()) SetCursorLocked(true);
            }
            else
            {
                Vector2 look = InputShim.Look() * lookSensitivity;
                transform.Rotate(0f, look.x, 0f);
                pitch = Mathf.Clamp(pitch + (invertY ? look.y : -look.y), -maxLookAngle, maxLookAngle);
                if (cameraPivot != null) cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }

            Vector2 move = InputShim.Move();
            float speed = InputShim.Sprint() ? runSpeed : walkSpeed;
            Vector3 velocity = (transform.right * move.x + transform.forward * move.y) * speed;
            if (controller.isGrounded && verticalSpeed < 0f) verticalSpeed = -1f;
            verticalSpeed += gravity * Time.deltaTime;
            velocity.y = verticalSpeed;
            controller.Move(velocity * Time.deltaTime);
        }
    }
}
