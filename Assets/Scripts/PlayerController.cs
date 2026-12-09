using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;
using RollaBallAfter.VFX;

public class PlayerController : MonoBehaviour
{
    public enum JumpMode
    {
        Infinite,
        Cooldown,
        Grounded
    }

    [Header("Movement Settings")]
    public float speed = 10f;
    public bool enableSmoothInterpolation = true;

    [Header("Jump Settings")]
    public bool jumpEnable = true;
    public JumpMode jumpMode = JumpMode.Grounded;
    public float jumpPower = 6.5f;
    [Min(0f)]
    public float jumpCooldown = 0.5f;
    [Min(0)]
    public int maxAirJumps = 0;

    [Header("Ground Check Settings")]
    public float groundCheckDistance = 0.65f;
    public float groundCheckRadius = 0.35f;
    public LayerMask groundLayer = ~0;
    public bool drawGroundCheckGizmo = true;

    [Header("Audio Settings (Optional)")]
    public AudioSource jumpAudioSource;
    public AudioClip jumpClip;
    public AudioClip landClip;
    public AudioClip heavyLandClip;
    [Range(0f, 1f)]
    public float jumpVolume = 0.85f;
    [Range(0f, 1f)]
    public float landVolume = 0.9f;
    public float landMinVelocity = 1.5f;
    public float heavyLandVelocity = 7.5f;
    public float landMaxVelocity = 16.0f;
    [Range(0f, 1f)]
    public float landSurfaceMinNormalY = 0.5f;
    public float landSoundCooldown = 0.08f;
    public float landMinPitch = 0.82f;
    public float landMaxPitch = 1.28f;
    public float landMinCutoff = 900f;
    public float landMaxCutoff = 16000f;

    [Header("VFX Settings (Optional)")]
    public PlayerVFXController vfxController;

    [Header("Score & UI Settings")]
    public int item_count = 12;
    public TextMeshProUGUI countText;
    public GameObject winTextObject;

    private Rigidbody rb;
    private int count;
    private float movementX;
    private float movementY;

    private bool canJump = true;
    private int remainingAirJumps;
    private bool isGrounded;
    private bool wasGrounded;
    private AudioSource landAudioSource;
    private AudioLowPassFilter landLowPassFilter;
    private float lastLandSoundTime = -10f;
    private Coroutine cooldownCoroutine;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        if (rb != null && enableSmoothInterpolation)
        {
            rb.interpolation = RigidbodyInterpolation.Interpolate;
        }

        if (jumpAudioSource == null)
        {
            jumpAudioSource = GetComponent<AudioSource>();
            if (jumpAudioSource == null && (jumpClip != null || landClip != null || heavyLandClip != null))
            {
                jumpAudioSource = gameObject.AddComponent<AudioSource>();
                jumpAudioSource.playOnAwake = false;
                jumpAudioSource.spatialBlend = 0f;
            }
        }

        if (landClip != null || heavyLandClip != null)
        {
            GameObject landChannel = new GameObject("LandAudioChannel");
            landChannel.transform.SetParent(transform, false);
            landAudioSource = landChannel.AddComponent<AudioSource>();
            landAudioSource.playOnAwake = false;
            landAudioSource.loop = false;
            landAudioSource.spatialBlend = 0f;
            if (jumpAudioSource != null && jumpAudioSource.outputAudioMixerGroup != null)
            {
                landAudioSource.outputAudioMixerGroup = jumpAudioSource.outputAudioMixerGroup;
            }

            landLowPassFilter = landChannel.AddComponent<AudioLowPassFilter>();
            landLowPassFilter.cutoffFrequency = landMaxCutoff;
        }

        wasGrounded = CheckGrounded();
        isGrounded = wasGrounded;

        if (vfxController == null)
        {
            vfxController = GetComponent<PlayerVFXController>();
        }

        count = 0;
        canJump = true;
        remainingAirJumps = maxAirJumps;
        SetCountText();
        if (winTextObject != null)
        {
            winTextObject.SetActive(false);
        }
    }

    void OnMove(InputValue movementValue)
    {
        Vector2 movementVector = movementValue.Get<Vector2>();
        movementX = movementVector.x;
        movementY = movementVector.y;
    }

    public void SetExternalMovement(float x, float y)
    {
        movementX = x;
        movementY = y;
    }

    void OnJump(InputValue value)
    {
        if (!value.isPressed) return;
        TryJump();
    }

    public void TryJump()
    {
        if (!jumpEnable || rb == null) return;

        switch (jumpMode)
        {
            case JumpMode.Infinite:
                ExecuteJump();
                break;

            case JumpMode.Cooldown:
                if (!canJump) return;
                ExecuteJump();
                StartJumpCooldown();
                break;

            case JumpMode.Grounded:
                bool groundedNow = CheckGrounded();
                if (groundedNow)
                {
                    remainingAirJumps = maxAirJumps;
                    ExecuteJump(false);
                }
                else if (remainingAirJumps > 0)
                {
                    remainingAirJumps--;
                    ExecuteJump(true);
                }
                break;
        }
    }

    private void ExecuteJump(bool isAirJump = false)
    {
        Vector3 vel = rb.linearVelocity;
        if (vel.y < 0f)
        {
            vel.y = 0f;
            rb.linearVelocity = vel;
        }
        rb.AddForce(Vector3.up * jumpPower, ForceMode.Impulse);

        if (jumpAudioSource != null && jumpClip != null)
        {
            jumpAudioSource.pitch = isAirJump ? 1.15f : 1.0f;
            jumpAudioSource.PlayOneShot(jumpClip, jumpVolume);
        }

        if (vfxController != null)
        {
            vfxController.PlayJumpThruster(transform.position, isAirJump);
        }
    }

    private void StartJumpCooldown()
    {
        canJump = false;
        if (cooldownCoroutine != null)
        {
            StopCoroutine(cooldownCoroutine);
        }
        cooldownCoroutine = StartCoroutine(DelayMethod(jumpCooldown, () =>
        {
            canJump = true;
            cooldownCoroutine = null;
        }));
    }

    public bool CheckGrounded()
    {
        Vector3 origin = transform.position;
        float castDistance = Mathf.Max(0.01f, groundCheckDistance - groundCheckRadius);
        return Physics.SphereCast(
            origin,
            groundCheckRadius,
            Vector3.down,
            out _,
            castDistance,
            groundLayer,
            QueryTriggerInteraction.Ignore
        );
    }

    void SetCountText()
    {
        if (countText != null)
        {
            countText.text = "Count: " + count.ToString();
        }

        if (count >= item_count)
        {
            if (winTextObject != null)
            {
                winTextObject.SetActive(true);
            }

            StartCoroutine(DelayMethod(5.0f, () =>
            {
                int totalScore = PlayerPrefs.GetInt("TotalScore", 0) + count;
                PlayerPrefs.SetInt("TotalScore", totalScore);
                PlayerPrefs.Save();

                int sceneIndex = SceneManager.GetActiveScene().buildIndex;
                SceneManager.LoadScene(sceneIndex + 1);
            }));
        }
    }

    private IEnumerator DelayMethod(float waitTime, Action action)
    {
        yield return new WaitForSeconds(waitTime);
        action();
    }

    private void FixedUpdate()
    {
        if (rb == null) return;

        Vector3 movement = new Vector3(movementX, 0.0f, movementY);
        rb.AddForce(movement * speed);

        isGrounded = CheckGrounded();
        if (isGrounded && !wasGrounded)
        {
            remainingAirJumps = maxAirJumps;
        }
        wasGrounded = isGrounded;
    }

    private void OnCollisionEnter(Collision collision)
    {
        bool hasAudio = (landClip != null || heavyLandClip != null) && landAudioSource != null;
        if (!hasAudio && vfxController == null) return;
        if (Time.time - lastLandSoundTime < landSoundCooldown) return;
        if ((groundLayer.value & (1 << collision.gameObject.layer)) == 0) return;

        Vector3 normalSum = Vector3.zero;
        Vector3 pointSum = Vector3.zero;
        int upwardContacts = 0;
        for (int i = 0; i < collision.contactCount; i++)
        {
            ContactPoint cp = collision.GetContact(i);
            if (cp.normal.y >= landSurfaceMinNormalY)
            {
                normalSum += cp.normal;
                pointSum += cp.point;
                upwardContacts++;
            }
        }
        if (upwardContacts == 0) return;

        Vector3 avgNormal = normalSum.normalized;
        Vector3 avgPoint = pointSum / upwardContacts;
        float impactSpeed = Mathf.Max(
            Mathf.Abs(Vector3.Dot(collision.relativeVelocity, avgNormal)),
            Mathf.Abs(collision.relativeVelocity.y)
        );
        if (impactSpeed < landMinVelocity) return;

        lastLandSoundTime = Time.time;

        if (hasAudio)
        {
            float norm = Mathf.Clamp01(Mathf.InverseLerp(landMinVelocity, landMaxVelocity, impactSpeed));
            if (landLowPassFilter != null)
            {
                landLowPassFilter.cutoffFrequency = Mathf.Lerp(landMinCutoff, landMaxCutoff, norm);
            }

            if (impactSpeed >= heavyLandVelocity && heavyLandClip != null)
            {
                float heavyNorm = Mathf.Clamp01(Mathf.InverseLerp(heavyLandVelocity, landMaxVelocity, impactSpeed));
                landAudioSource.pitch = Mathf.Lerp(0.85f, 1.15f, heavyNorm);
                landAudioSource.PlayOneShot(heavyLandClip, Mathf.Lerp(0.8f, 1.0f, heavyNorm) * landVolume);
            }
            else if (landClip != null)
            {
                float midNorm = Mathf.Clamp01(Mathf.InverseLerp(landMinVelocity, heavyLandVelocity, impactSpeed));
                landAudioSource.pitch = Mathf.Lerp(landMinPitch, landMaxPitch, midNorm);
                landAudioSource.PlayOneShot(landClip, Mathf.Lerp(0.35f, 0.95f, midNorm) * landVolume);
            }
        }

        if (vfxController != null)
        {
            vfxController.PlayLandingRipple(avgPoint, avgNormal, impactSpeed, landMinVelocity, heavyLandVelocity, landMaxVelocity);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.CompareTag("PickUp"))
        {
            other.gameObject.GetComponent<Renderer>().enabled = false;
            other.gameObject.GetComponent<BoxCollider>().enabled = false;
            count = count + 1;
            SetCountText();
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (!drawGroundCheckGizmo) return;
        Gizmos.color = isGrounded ? Color.green : Color.yellow;
        float castDistance = Mathf.Max(0.01f, groundCheckDistance - groundCheckRadius);
        Gizmos.DrawWireSphere(transform.position + Vector3.down * castDistance, groundCheckRadius);
    }
}
