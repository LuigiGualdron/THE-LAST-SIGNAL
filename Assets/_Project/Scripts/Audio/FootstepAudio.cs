
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class FootstepAudio : MonoBehaviour
{
    [Header("REFERENCES")]
    [SerializeField] private CharacterController characterController;
    [SerializeField] private AudioSource footstepSource;

    [Header("FOOTSTEP CLIPS")]
    [SerializeField] private AudioClip[] footstepClips;

    [Header("STEP INTERVALS")]
    [SerializeField] private float walkInterval = 0.55f;
    [SerializeField] private float sprintInterval = 0.36f;
    [SerializeField] private float crouchInterval = 0.72f;

    [Header("MOVEMENT DETECTION")]
    [SerializeField] private float movementThreshold = 0.15f;
    [SerializeField] private float crouchHeightThreshold = 1.25f;
    [SerializeField] private float sprintSpeedThreshold = 5.5f;

    [Header("AUDIO VARIATION")]
    [SerializeField] private float minPitch = 0.92f;
    [SerializeField] private float maxPitch = 1.08f;

    private float stepTimer;

    private void Awake()
    {
        if (characterController == null)
            characterController = GetComponent<CharacterController>();

        stepTimer = 0f;
    }

    private void Update()
    {
        if (characterController == null || footstepSource == null)
            return;

        if (!characterController.isGrounded)
        {
            stepTimer = 0f;
            return;
        }

        Vector3 horizontalVelocity = characterController.velocity;
        horizontalVelocity.y = 0f;

        float currentSpeed = horizontalVelocity.magnitude;

        if (currentSpeed < movementThreshold)
        {
            stepTimer = 0f;
            return;
        }

        float interval = GetStepInterval(currentSpeed);

        stepTimer += Time.deltaTime;

        if (stepTimer >= interval)
        {
            PlayFootstep();
            stepTimer = 0f;
        }
    }

    private float GetStepInterval(float speed)
    {
        if (characterController.height < crouchHeightThreshold)
            return crouchInterval;

        if (speed >= sprintSpeedThreshold)
            return sprintInterval;

        return walkInterval;
    }

    private void PlayFootstep()
    {
        if (footstepClips == null || footstepClips.Length == 0)
            return;

        AudioClip clip = footstepClips[
            Random.Range(0, footstepClips.Length)
        ];

        if (clip == null)
            return;

        footstepSource.pitch = Random.Range(minPitch, maxPitch);
        footstepSource.PlayOneShot(clip);
    }
}
