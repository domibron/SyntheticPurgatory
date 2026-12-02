using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

// [System.Flags]
// public enum DaysOfWeek
// {
//     None = 0,
//     Sunday = 1 << 0,
//     Monday = 1 << 1,
//     Tuesday = 1 << 2,
//     Wednesday = 1 << 3,
//     Thursday = 1 << 4,
//     Friday = 1 << 5,
//     Saturday = 1 << 6,

//     Weekdays = Monday | Tuesday | Wednesday | Thursday | Friday,
//     Weekend = Saturday | Sunday,
// }

// TODO: separate the camera controller from the movement.

/// <summary>
/// The player movement and camera controller.
/// </summary>
public class PlayerMovement : MonoBehaviour
{
    // =============
    //   VARIABLES
    // =============


    #region Non changing

    /// <summary>
    /// All the layers that the player can run and jump on.
    /// </summary>
    [SerializeField]
    LayerMask m_groundLayer = Physics.AllLayers;

    /// <summary>
    /// Gravity scale for making the player feel heavier or lighter.
    /// </summary>
    [SerializeField]
    float m_gravityScalar = 1f;

    /// <summary>
    /// The attached capsule collider to adjust for crouching.
    /// </summary>
    CapsuleCollider m_col;

    /// <summary>
    /// The attached rigidbody.
    /// </summary>
    Rigidbody m_rb;

    /// <summary>
    /// The moveable camera object that is moved separately from the player.
    /// <br></br>The camera is still a child of the player.
    /// </summary>
    [SerializeField, FormerlySerializedAs("m_cameraTarget")]
    Transform m_moveableCamera;

    /// <summary>
    /// The target socket for the camera to socket into.
    /// </summary>
    [SerializeField]
    Transform m_cameraTarget;

    /// <summary>
    /// The current rotation of the player. (Rotating this and not the rigid body.)
    /// </summary>
    [SerializeField]
    Transform m_orientation;

    /// <summary>
    /// Camera FOV changing system.
    /// </summary>
    PlayerFovController m_playerFovController;

    /// <summary>
    /// Player disabling system.
    /// </summary>
    PlayerDisabling m_playerDisabling;


    /// <summary>
    /// Weapon movement for subtle weapon movement effects.
    /// </summary>
    WeaponMovement m_weaponMovement;


    /// <summary>
    /// The angle threshold before the surface is considered steep.
    /// </summary>
    const float k_slopeToSteepSlopeThreshold = 50;

    /// <summary>
    /// The angle threshold before the surface is considered a slight slope.
    /// </summary>
    const float k_floorToSlopeThreshold = 1;

    // TODO: remove.
    /// <summary>
    /// Minimum acceleration rate allowed.
    /// </summary>
    [Obsolete("Used for old movement implementation and is scheduled for removal.")]
    const float k_minAccelRate = 0.01f;

    #endregion



    #region Audio

    [SerializeField]
    private AudioSource m_singleStepAS;

    private bool m_wasStepPlayed = false;

    [SerializeField]
    private AudioSource m_jumpAS;

    [SerializeField]
    private AudioSource m_landAS;

    #endregion



    #region Input related

    //TODO: remove from imp. default input should be set correctly.
    // ^ This referring to the constants, should be baked into the input default values.
    /// <summary>
    /// The multiplier to sensitivity to decrease the base sensitivity. 
    /// </summary>
    const float k_mouseSensitivityMult = 0.01f;

    /// <summary>
    /// The multiplier to sensitivity to increase the base sensitivity. 
    /// </summary>
    const float k_gamepadSensitivityMult = 10f;

    /// <summary>
    /// Look input vector.
    /// </summary>
    Vector2 m_lookDelta = Vector2.zero;

    /// <summary>
    /// The current camera vertical look.
    /// </summary>
    float m_camXRot = 0f;

    // Input
    Vector3 m_inputWishDirWorld = Vector3.zero;
    bool m_isJumpKeyDown;
    bool m_isCrouchKeyDown;
    bool m_isSprintKeyDown;

    // Movement Binds.
    InputAction m_movementInputAction;
    InputAction m_jumpInputAction;
    InputAction m_crouchInputAction;
    InputAction m_lookInputAction;
    InputAction m_sprintInputAction;


    #endregion



    #region States

    /// <summary>
    /// The normal up vector for a perfectly level ground.
    /// </summary>
    Vector3 m_groundNormalAverage = Vector3.up;

    [ReadOnly]
    float m_groundAngle = 0f;

    /// <summary>
    /// Is the player grounded.
    /// </summary>
    public bool IsGrounded { get; private set; }

    /// <summary>
    /// Delayed version of the <see cref="IsGrounded"/> variable to remove any one frame changes.
    /// </summary>
    private bool m_lateGrounded = false;

    /// <summary>
    /// The current time left until the <see cref="m_lateGrounded"/> can be updated.
    /// </summary>
    private float m_currentWaitTilLateGroundedRefresh = 0f;

    /// <summary>
    /// The delay for when the <see cref="m_lateGrounded"/> can be updated.
    /// </summary>
    private const float k_lateGroundedRefreshDelay = 0.2f;

    /// <summary>
    /// Ground slope states.
    /// </summary>
    private enum SlopeState : byte
    {
        /// <summary>
        /// The ground is level.
        /// </summary>
        FlatGround,

        /// <summary>
        /// The ground has a slight slope but the player can still walk on it.
        /// </summary>
        SlightSlope,

        /// <summary>
        /// The ground is too steep for the player to walk on.
        /// </summary>
        SteepSlope,
    }

    SlopeState m_currentSlopeState = SlopeState.FlatGround;

    SlopeState m_unconfirmedSlopeState = SlopeState.FlatGround;

    // Was going to use a timer to reset the ground detection to prevent the player from 
    // being stuck in a floating / sliding state.
    // const float k_lastKnowDuration = 0.1f;

    // float m_currentLastKnown = 0;

    /// <summary>
    /// Is the player character currently crouched.
    /// </summary>
    bool m_isCrouched = false;

    /// <summary>
    /// Is the player character currently sprinting.
    /// </summary>
    bool m_isSprinting = false;

    /// <summary>
    /// Is the player performing a jump.
    /// </summary>
    bool m_isJumping = false;

    /// <summary>
    /// Is the player performing a jump.
    /// </summary>
    bool m_isSliding = false;

    bool m_wasSlideBootApplied = false;

    /// <summary>
    /// Delay before resetting the ability to jump.
    /// </summary>
    const float k_waitBeforeEnableJumpReset = 0.4f;

    /// <summary>
    /// The current time left until the player is allowed to jump again.
    /// </summary>
    float m_currentWaitUntilJumpRestAllowed = 0f;

    #endregion



    #region Velocities

    Vector3 m_linearVel = Vector3.zero;
    Vector3 m_verticalVel = Vector3.zero;

    float m_defaultRadius = 0f;
    float m_defaultHeight = 0f;

    [SerializeField]
    float m_crouchedHeight = 0.6f;

    Vector3 m_lastSpeed = Vector3.zero;

    #endregion



    #region Camera

    float m_fovAccelLerp = 0f;
    float m_fovMaxSpeedLerp = 0f;
    float m_vertFovSmoothing = 0f;

    Vector3 m_cameraPosWorld = Vector3.zero;
    Vector3 m_cameraAdditionalOffset = Vector3.zero;

    Vector3 m_cameraRot = Vector3.zero;

    Vector3 m_cameraMovementRot = Vector3.zero;

    float m_movementTimeForBobbing = 0f;
    float m_linearVelMagLerp = 0f;

    Vector3 m_cameraPunt = Vector3.zero;
    Vector3 m_cameraPuntForce = Vector3.zero;

    #endregion



    #region Movement Related


    [StatAssignable(nameof(PlayerStats.RunSpeed))]
    float m_maxSprintSpeed = 8;

    [StatAssignable(nameof(PlayerStats.WalkSpeed))]
    float m_maxWalkSpeed = 5;

    [StatAssignable(nameof(PlayerStats.WalkAccelRate))]
    float m_walkAccelRate = 0.2f;

    [StatAssignable(nameof(PlayerStats.RunAccelRate))]
    float m_sprintAccelRate = 0.2f;

    [StatAssignable(nameof(PlayerStats.AirAccelRate))]
    float m_airAccelRate = 0.5f;

    [StatAssignable(nameof(PlayerStats.JumpHeight))]
    float m_jumpHeight = 2f;

    [StatAssignable(nameof(PlayerStats.SlideForce))]
    float m_slideForce = 5f;

    [StatAssignable(nameof(PlayerStats.SlideFriction))]
    float m_slideFriction = 0.5f;

    float m_stamina = 1;

    float m_totalStaminaDuration = 10f;

    float m_staminaRecoveryTime = 13f;

    float m_minStaminaBeforeAllowSprintAgain = 0.5f;

    bool m_isWaitingForStamina = false;

    float m_slideBoostStaminaCost = 0.1f;


    #endregion

    [SerializeField]
    bool m_debugInfo = false;


    // =============
    //   FUNCTIONS
    // =============

    #region Monobehaviours


    void Awake()
    {
        // ===================
        //   Get Components.
        // ===================
        m_rb = GetComponent<Rigidbody>();
        m_col = GetComponent<CapsuleCollider>();
        m_playerFovController = GetComponent<PlayerFovController>();
        m_playerDisabling = GetComponent<PlayerDisabling>();
        m_weaponMovement = GetComponentInChildren<WeaponMovement>(); // Only one on children so it should be fine.


        // ==================
        //   Input Binding.
        // ==================
        m_movementInputAction = InputSystem.actions.FindAction("Move");
        m_jumpInputAction = InputSystem.actions.FindAction("Jump");
        m_crouchInputAction = InputSystem.actions.FindAction("Crouch");
        m_lookInputAction = InputSystem.actions.FindAction("Look");
        m_sprintInputAction = InputSystem.actions.FindAction("Sprint");


        // =======================
        //   Get Default Values.
        // =======================
        m_cameraPosWorld = m_moveableCamera.position;
        m_cameraRot = m_moveableCamera.localRotation.eulerAngles;

        m_defaultRadius = m_col.radius;
        m_defaultHeight = m_col.height;



        // TODO: Remove this. This should not be here and be moved to a dedicated script.
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;

    }

    void Start()
    {
        GetComponent<Health>().OnDeath += RagdollCamera;
    }



    void Update()
    {
        // ===============================
        //   Input Polling and Updating.
        // ===============================
        PollInput();



        // ======================
        //   Camera Movement.
        // ======================
        HandleCameraMovement();


        if (m_rb.isKinematic && !m_playerDisabling.IsDisabled(PlayerDisabling.DisabledType.Look)) m_moveableCamera.localRotation = Quaternion.Euler(m_cameraRot);
        if (m_rb.isKinematic || m_playerDisabling.IsDisabled(PlayerDisabling.DisabledType.Look)) return;

        // =====================
        //   Jump reset timer.
        // =====================
        if (m_currentWaitUntilJumpRestAllowed > 0)
        {
            m_currentWaitUntilJumpRestAllowed -= Time.deltaTime;
        }



        // ============
        //   Stamina.
        // ============

        if (m_stamina <= 0)
        {
            m_isWaitingForStamina = true;
        }

        if (m_isSprinting && m_stamina > 0)
        {
            m_stamina -= Time.deltaTime * (1 / m_totalStaminaDuration);
        }
        else if (!m_isSprinting && m_stamina < 1)
        {
            m_stamina += Time.deltaTime * (1 / m_staminaRecoveryTime);

            if (m_stamina >= m_minStaminaBeforeAllowSprintAgain)
            {
                m_isWaitingForStamina = false;
            }
        }

        m_stamina = Mathf.Clamp01(m_stamina);



        // ===========================
        //   Late Grounded Updating.
        // ===========================
        // * NOTE: I also update late grounded when hitting the floor with camera punt in fixed update.
        // Reset timer when in sync.
        if (m_lateGrounded == IsGrounded) m_currentWaitTilLateGroundedRefresh = k_lateGroundedRefreshDelay;

        // Tick down and update late grounded after delay.
        if (m_currentWaitTilLateGroundedRefresh > 0) m_currentWaitTilLateGroundedRefresh -= Time.deltaTime;
        else
        {
            m_lateGrounded = IsGrounded;
        }



        // =====================
        //   Apply Velocities.
        // =====================
        m_rb.linearVelocity = m_linearVel + m_verticalVel;



        // ====================
        //   Camera Movement.
        // ====================
        // Camera target position in world with smoothing.
        m_cameraPosWorld = Vector3.Lerp(m_cameraPosWorld, m_cameraTarget.position, 30f * Time.deltaTime);


        // Head bobbing.
        // Smooth out velocity for bobbing.
        m_linearVelMagLerp = Mathf.Lerp(m_linearVelMagLerp, m_linearVel.magnitude, 10f * Time.deltaTime);

        // Head bob time.
        if (m_linearVel.magnitude > 1f && m_lateGrounded && !m_isSliding)
        {
            m_movementTimeForBobbing += Time.deltaTime * m_linearVelMagLerp * 1.75f;

            // Calculate the needed offset for head bobbing.
            float sideOffset = Mathf.Sin(m_movementTimeForBobbing);
            float heightOffset = Mathf.Cos(sideOffset * (Mathf.PI / 2f)) - 1f;


            if (heightOffset < -0.9f && !m_wasStepPlayed && IsGrounded)
            {
                m_wasStepPlayed = true;
                m_singleStepAS.Play();
            }
            else if (heightOffset > -0.5)
            {
                m_wasStepPlayed = false;
            }

            // Apply head bobbing to the camera offset.
            m_cameraAdditionalOffset = m_moveableCamera.transform.right * sideOffset * GetHalfHeight() * 0.1f;
            m_cameraAdditionalOffset += m_moveableCamera.transform.up * heightOffset * GetHalfHeight() * 0.1f;
        }
        else
        {
            m_movementTimeForBobbing = 0;

            m_cameraAdditionalOffset = Vector3.Lerp(m_cameraAdditionalOffset, Vector3.zero, 10f * Time.deltaTime);
        }




        // Apply all camera movements and offsets.
        m_moveableCamera.position = m_cameraPosWorld + m_cameraAdditionalOffset;



        // ====================
        //   Camera Rotation.
        // ====================
        // Camera punting.
        m_cameraPunt = Vector3.Lerp(m_cameraPunt, m_cameraPuntForce, 40f * Time.deltaTime); // Move camera towards punt.
        m_cameraPuntForce = Vector3.Lerp(m_cameraPuntForce, Vector3.zero, 10f * Time.deltaTime); // Slowly reset punt.

        // Camera rotation based of velocity.
        const float k_bankAngleMax = 1f;

        // Camera vert fov smoothing.
        m_vertFovSmoothing = Mathf.Lerp(m_vertFovSmoothing, Vector3.Dot(m_orientation.up.normalized, m_rb.linearVelocity) * (m_lateGrounded ? 0f : 1f), 5 * Time.deltaTime);

        // Combine all movement fov effects.
        m_cameraMovementRot = new Vector3(Vector3.Dot(-m_orientation.forward.normalized, m_rb.linearVelocity) + m_vertFovSmoothing, 0,
            Vector3.Dot(-m_orientation.right.normalized, m_rb.linearVelocity)) / m_maxSprintSpeed * k_bankAngleMax;

        // Apply all rotations together.
        m_moveableCamera.localRotation = Quaternion.Euler(m_cameraRot + m_cameraPunt + m_cameraMovementRot);



        // ===============
        //   Camera FOV.
        // ===============
        // Get the diff.
        float diff = m_linearVel.magnitude - m_lastSpeed.magnitude;
        m_lastSpeed = m_linearVel;

        // Fov based on the acceleration.
        m_fovAccelLerp = Mathf.Lerp(m_fovAccelLerp, diff, 5f * Time.fixedDeltaTime);

        // Fov change based off of current linear velocity.
        m_fovMaxSpeedLerp = Mathf.Lerp(m_fovMaxSpeedLerp, m_linearVel.magnitude / m_maxSprintSpeed, 5f * Time.fixedDeltaTime);

        // Set the target FOV.
        m_playerFovController.SetExtraFov(Mathf.Lerp(-5, 5, 0.5f + m_fovAccelLerp / (1f / m_sprintAccelRate)) + Mathf.Lerp(0f, 5f, m_fovMaxSpeedLerp));
    }

    void FixedUpdate()
    {
        // =====================
        //   Player Disabling.
        // =====================
        if (m_playerDisabling.IsDisabled(PlayerDisabling.DisabledType.Movement) || m_rb.isKinematic) { m_rb.linearVelocity = Vector3.zero; } // This seems like it can be abused.
        if (m_playerDisabling.IsDisabled(PlayerDisabling.DisabledType.Movement) || m_playerDisabling.IsDisabled(PlayerDisabling.DisabledType.Look) || m_rb.isKinematic) return;


        // ===========================
        //   Landing Camera Punting.
        // ===========================
        // TODO: fix issue where camera punts down when going down slopes fast.
        if (!m_lateGrounded && CheckIsGrounded() && m_verticalVel.y < -5f && m_currentSlopeState != SlopeState.SteepSlope)
        {
            m_lateGrounded = CheckIsGrounded(); // ! Terrible decision to update late grounded like this.

            PuntCameraDown(Mathf.Clamp(Mathf.Abs(m_verticalVel.y) - 5f, 1f, 4f));
            m_landAS.Play();
        }



        // ======================
        //   IsGrounded Update.
        // ======================
        if (CheckIsGrounded() != IsGrounded)
        {
            IsGrounded = CheckIsGrounded();
        }



        // =================
        //   Slope Update.
        // =================
        Vector3 groundNormalSample = SampleGroundNormal();

        m_unconfirmedSlopeState = UpdateSlopeState(groundNormalSample);

        if (IsGrounded && groundNormalSample != Vector3.zero)
        {
            m_groundNormalAverage = groundNormalSample;
            m_groundAngle = Vector3.Angle(Vector3.up, m_groundNormalAverage);

            m_currentSlopeState = m_unconfirmedSlopeState;
        }



        // =============================
        //   Reset Jump When Possible.
        // =============================
        ResetJumpWhenGrounded();



        // ================
        //   Add Gravity.
        // ================
        UpdateGravityVel();



        // =====================================
        //   Player Crouching and Uncrouching.
        // =====================================
        HandleCrouching();



        // =============
        //   Movement.
        // =============
        Movement();



        // =================
        //   Edge Step Up.
        // =================
        HandleStepping();
    }


    void OnCollisionEnter(Collision collision)
    {
        // Force is collision.impulse / Time.fixedDeltaTime.
        // Impulse is collision.impulse.

        // Above head hitting.
        if (m_verticalVel.y > 0 && (m_verticalVel.y + collision.impulse.y) < m_verticalVel.y)
        {
            PuntCameraDown(m_verticalVel.y / 2f);

            m_verticalVel.y = m_verticalVel.y + collision.impulse.y;
        }
    }

    void OnCollisionStay(Collision collision)
    {
        // Above head hitting.
        if (m_verticalVel.y > 0 && (m_verticalVel.y + collision.impulse.y) < m_verticalVel.y)
        {
            PuntCameraDown(m_verticalVel.y / 2f);

            m_verticalVel.y = m_verticalVel.y + collision.impulse.y;
        }
    }


    void OnGUI()
    {
        if (!m_debugInfo) return;

        const float k_textSize = 30f;
        GUILayout.Label($"<color=blue><size={Screen.height / k_textSize}>" + m_rb.linearVelocity.magnitude.ToString("F2"));
        GUILayout.Label($"<color=blue><size={Screen.height / k_textSize}>" + "m_linearVel " + m_linearVel.ToString("F2"));
        GUILayout.Label($"<color=blue><size={Screen.height / k_textSize}>" + "m_verticalVel " + m_verticalVel.ToString("F2"));
        GUILayout.Label($"<color=red><size={Screen.height / k_textSize}>" + "m_cameraPuntForce " + m_cameraPuntForce.ToString("F2"));
        GUILayout.Label($"<color=red><size={Screen.height / k_textSize}>" + "m_cameraPunt " + m_cameraPunt.ToString("F2"));
    }

    void OnDrawGizmos()
    {
        var col = GetComponent<CapsuleCollider>();
        var halfHeight = new Vector3(0, Mathf.Max(col.height, col.radius) / 2f, 0);

        Gizmos.DrawWireSphere((transform.position - halfHeight) + ((Vector3.up * col.radius) + (Vector3.down * 0.1f)), col.radius);
    }


    #endregion



    #region Camera

    private void HandleCameraMovement()
    {
        if (m_playerDisabling.CurrentDisabledState == PlayerDisabling.DisabledType.Look || m_playerDisabling.CurrentDisabledState == PlayerDisabling.DisabledType.All)
        {
            return;
        }


        // Sensitivity choice.
        bool useMouseLook = true;
        bool invertYLook = false;
        float xSense = 7f * k_mouseSensitivityMult;
        float ySense = 7f * k_mouseSensitivityMult;

        if (InputManager.Instance != null)
        {
            if (InputManager.Instance.GetCurrentInputDevice() == InputManager.InputDeviceType.Gamepad)
                useMouseLook = false;

            if (useMouseLook)
            {
                invertYLook = SettingsMenu.GetMouseInvertY();

                xSense = SettingsMenu.GetMouseXSens() * k_mouseSensitivityMult;
                ySense = SettingsMenu.GetMouseYSens() * k_mouseSensitivityMult;
            }
            else
            {
                invertYLook = SettingsMenu.GetGamepadInvertY();

                xSense = SettingsMenu.GetGamepadXSens() * k_gamepadSensitivityMult;
                ySense = SettingsMenu.GetGamepadYSens() * k_gamepadSensitivityMult;
            }
        }



        // Camera rotation.
        m_camXRot += m_lookDelta.y * (invertYLook ? xSense : -xSense) * (useMouseLook ? 1f : Time.deltaTime);
        m_camXRot = Mathf.Clamp(m_camXRot, -80, 80);

        // m_moveableCamera.localRotation = Quaternion.Euler(m_camXRot, 0, 0);
        m_cameraRot.x = m_camXRot;
        m_orientation.Rotate(0, m_lookDelta.x * ySense * (useMouseLook ? 1f : Time.deltaTime), 0);


        // Camera height.
        Vector3 camPos = m_cameraTarget.localPosition;
        camPos.y = GetHalfHeight() - (GetHalfHeight() * 0.25f);
        m_cameraTarget.localPosition = camPos;
    }

    /// <summary>
    /// Rotates the camera to the target rotational direction.
    /// <br></br>
    /// </summary>
    /// <param name="dirAndForce">The rotation direction and force.</param>
    public void PuntCamera(Vector3 dirAndForce)
    {
        m_cameraPuntForce += dirAndForce;
    }

    public void PuntCameraDown(float force)
    {
        PuntCamera(Vector3.right * force);
    }

    public void PuntCameraUp(float force)
    {
        PuntCamera(Vector3.left * force);
    }

    public void PuntCameraUpForced(float force)
    {
        float extra = m_cameraPuntForce.x;
        if (extra < 0) extra = 0;

        PuntCamera(Vector3.left * (force + extra));
    }

    public void PuntCameraLeft(float force)
    {
        PuntCamera(Vector3.down * force);
    }

    public void PuntCameraRight(float force)
    {
        PuntCamera(Vector3.up * force);
    }

    public void PuntCameraRollClockWise(float force)
    {
        PuntCamera(Vector3.back * force);
    }

    public void PuntCameraRollCounterClockWise(float force)
    {
        PuntCamera(Vector3.forward * force);
    }


    private void RagdollCamera()
    {
        // this is such a hack

        SphereCollider sphCol = m_moveableCamera.gameObject.AddComponent<SphereCollider>();
        sphCol.radius = 0.3f;

        Rigidbody camRB = m_moveableCamera.gameObject.AddComponent<Rigidbody>();
        camRB.mass = 100f;
        camRB.linearDamping = 1f;
        camRB.angularDamping = 3f;

        camRB.linearVelocity = m_linearVel + m_verticalVel;

        m_moveableCamera.Find("Items").transform.SetParent(transform);
    }

    #endregion



    #region Movement

    private void Movement()
    {
        // ==============================
        //   Frame Changing Variables.
        // ==============================
        float accel = 1 / m_walkAccelRate; // mps^2
        float deAccel = accel; // mps^2

        float targetSpeed = m_maxWalkSpeed;
        float lastAirTarget = m_maxWalkSpeed;




        // =====================
        //   Sprinting Checks.
        // =====================
        // ? Isn't this just input handling?
        // Technically, no. Assigning variables based on states.
        if (m_isSprintKeyDown && IsGrounded && !m_isCrouched && m_stamina > 0 && !m_isWaitingForStamina)
        {
            m_isSprinting = true;

            targetSpeed = m_maxSprintSpeed;
            accel = 1 / m_sprintAccelRate;
            deAccel = accel;
        }
        else
        {
            if (m_isSprinting && !IsGrounded)
            {
                lastAirTarget = m_maxWalkSpeed;
            }

            m_isSprinting = false;
        }



        // ===================
        //   Sliding Boost and.
        // ===================
        if (m_isSprintKeyDown && m_isCrouched && IsGrounded && !m_wasSlideBootApplied && m_stamina >= m_slideBoostStaminaCost)
        {
            m_wasSlideBootApplied = true;

            m_stamina -= m_slideBoostStaminaCost;

            // Very abusable.
            m_linearVel += m_inputWishDirWorld.normalized * m_slideForce;
        }
        else if (!m_isCrouched && IsGrounded)
        {
            m_wasSlideBootApplied = false;
        }



        // ===================
        //   Sliding Checks.
        // ===================
        if (m_isCrouched)
        {
            m_isSliding = m_linearVel.magnitude > targetSpeed;
        }
        else
        {
            m_isSliding = false;
        }



        // ===============
        //   Velocities.
        // ===============
        if (IsGrounded && !m_isJumping && !m_isSliding)
        {
            // ======================
            //   Grounded Movement.
            // ======================
            if (m_currentSlopeState == SlopeState.FlatGround)
            {
                // Level ground movement.
                if (m_linearVel.magnitude > targetSpeed)
                {
                    // Overspeed from target speed.
                    m_linearVel += -m_linearVel * deAccel * Time.fixedDeltaTime;
                }
                else
                {
                    // Normal accel towards target speed.
                    m_linearVel += ((m_inputWishDirWorld.normalized * targetSpeed) - m_linearVel) * (m_inputWishDirWorld.magnitude < 0.1f ? deAccel : accel)
                        * Time.fixedDeltaTime;
                }

            }
            else if (m_currentSlopeState == SlopeState.SlightSlope)
            {
                // ==========================
                //   Slight Slope Movement.
                // ==========================

                // Apply linear vel to slope normal on land if possible.

                if (m_linearVel.magnitude > targetSpeed)
                {
                    // Overspeed from target speed.
                    Vector3 normalChange = -m_linearVel * deAccel * Time.fixedDeltaTime;

                    // normalChange = Vector3.ProjectOnPlane(normalChange, m_groundNormalAverage);

                    if (m_verticalVel.y < 0)
                    {
                        // normalChange += new Vector3(0, -m_verticalVel.y, 0);
                        m_verticalVel += new Vector3(0, -m_verticalVel.y, 0);
                    }

                    m_linearVel += normalChange;

                }
                else
                {
                    // Normal accel towards target speed.
                    Vector3 normalChange = (Vector3.ProjectOnPlane(m_inputWishDirWorld.normalized * targetSpeed, m_groundNormalAverage) - m_linearVel) * (m_inputWishDirWorld.magnitude < 0.1f ? deAccel : accel)
                        * Time.fixedDeltaTime;

                    if (m_verticalVel.y < 0)
                    {
                        // normalChange += new Vector3(0, -m_verticalVel.y, 0);
                        m_verticalVel += new Vector3(0, -m_verticalVel.y, 0);
                    }

                    m_linearVel += normalChange;

                }
            }
            else
            {
                // =========================
                //   Steep Slope Movement.
                // =========================
                Vector3 slope = Vector3.ProjectOnPlane(GetGravityVector(), m_groundNormalAverage).normalized * GetGravityVector().magnitude * Time.fixedDeltaTime;
                Vector3 decayVel = (slope.normalized - m_linearVel.normalized) * GetGravityVector().magnitude * Time.fixedDeltaTime;

                m_linearVel += slope + decayVel;

                m_verticalVel.y = -1;
            }
        }
        else if (IsGrounded && !m_isJumping && m_isSliding)
        {
            // ===========================
            //   Sliding Level Movement.
            // ===========================
            if (m_currentSlopeState == SlopeState.FlatGround)
            {
                // Add friction to the sliding speed.
                m_linearVel += -m_linearVel * m_slideFriction * Time.fixedDeltaTime;

                if (m_inputWishDirWorld.magnitude > 0.1f)
                {
                    m_linearVel += ((m_inputWishDirWorld.normalized * m_linearVel.magnitude) - m_linearVel) * Time.fixedDeltaTime * accel;
                }

            }
            else if (m_currentSlopeState == SlopeState.SlightSlope)
            {
                // ==================================
                //   Sliding Slight Slope Movement.
                // ==================================
                Vector3 slideDir = Vector3.ProjectOnPlane(GetGravityVector(), m_groundNormalAverage);

                m_linearVel += (slideDir + (-m_linearVel * m_slideFriction)) * Time.fixedDeltaTime;

                if (m_inputWishDirWorld.magnitude > 0.1f)
                {
                    m_linearVel += ((m_inputWishDirWorld.normalized * m_linearVel.magnitude) - m_linearVel) * Time.fixedDeltaTime * accel;
                }
            }
            else
            {
                // =========================
                //   Steep Slope Movement.
                // =========================
                Vector3 slideDir = Vector3.ProjectOnPlane(GetGravityVector(), m_groundNormalAverage);

                m_linearVel += slideDir * Time.fixedDeltaTime;
            }
        }
        else if (!IsGrounded || m_isJumping)
        {
            // =================
            //   Air Movement.
            // =================
            accel = 1 / m_airAccelRate;
            deAccel = m_airAccelRate;

            if (m_linearVel.magnitude > lastAirTarget)
            {
                // Overspeed from target speed.
                m_linearVel += -m_linearVel * deAccel * Time.fixedDeltaTime;
            }
            else
            {
                // Normal accel towards target speed.
                m_linearVel += ((m_inputWishDirWorld.normalized * lastAirTarget) - m_linearVel) * (m_inputWishDirWorld.magnitude < 0.1f ? deAccel : accel) * Time.fixedDeltaTime;
            }
        }


        // ============
        //   Jumping.
        // ============
        if (m_isJumpKeyDown && CanPlayerJump())
        {
            m_verticalVel += GetJumpVector(m_verticalVel, m_jumpHeight, GetGravityVector());

            m_isJumping = true;
            m_currentWaitUntilJumpRestAllowed = k_waitBeforeEnableJumpReset;

            PuntCameraUpForced(4f);

            m_jumpAS.Play();
        }
    }



    // TODO: remove this imp.

    /// <summary>
    /// Get a vector velocity to apply from the desired parameters.
    /// </summary>
    /// <param name="currentVel">The current velocity of the player.</param>
    /// <param name="wishDir">The wish direction for the player to go.</param>
    /// <param name="accelRate">How fast to accelerate the player towards the new direction.</param>
    /// <param name="maxSpeed">The maximum / target speed for the player to reach.</param>
    /// <returns>The resulting velocity to apply onto the player.</returns>
    [Obsolete("Old movement implementation, please look at the new movement system used.")]
    private Vector3 GetImmediateChangeVel(Vector3 currentVel, Vector3 wishDir, float accelRate, float maxSpeed)
    {
        wishDir.Normalize();

        accelRate = Mathf.Max(k_minAccelRate, accelRate);

        Vector3 neededChange = (wishDir * maxSpeed) - currentVel;

        float calculatedAccel = maxSpeed / accelRate;

        // Stops over speed.
        if (currentVel.magnitude > maxSpeed) calculatedAccel *= currentVel.magnitude / maxSpeed;

        const float percentToCapNear = 0.05f;

        // reduces the overall needed accel to reach target speed.
        if (neededChange.magnitude < calculatedAccel * percentToCapNear)
        {
            calculatedAccel *= neededChange.magnitude / (calculatedAccel * percentToCapNear);
        }


        return neededChange.normalized * calculatedAccel;
    }


    /// <summary>
    /// Handles crouching and uncrouching the player character when the player demands for it.
    /// </summary>
    private void HandleCrouching()
    {
        if (m_isCrouchKeyDown && !m_isCrouched)
        {
            // Crouching.
            m_isCrouched = true;

            Vector3 newPos = transform.position + (Vector3.up * (m_crouchedHeight - m_defaultHeight) * 0.5f);

            SetHeight(m_crouchedHeight);

            transform.position = newPos;
        }
        else if (!m_isCrouchKeyDown && m_isCrouched)
        {
            //return transform.position - (transform.up * GetHalfHeight());
            const float buffer = 0.01f;

            // Uncrouching. Additional check to see if the player will fit.
            if (!Physics.SphereCast(
                GetWorldFeetPos() + (Vector3.up * (m_defaultRadius + buffer)),
                m_defaultRadius - buffer,
                Vector3.up,
                out _,
                m_defaultHeight - ((m_defaultRadius * 2f) + buffer),
                m_groundLayer,
                QueryTriggerInteraction.Ignore))
            {
                m_isCrouched = false;

                Vector3 newPos = transform.position + (Vector3.up * (m_defaultHeight - m_crouchedHeight) * 0.5f);

                SetHeight();

                transform.position = newPos;

            }
        }
    }

    #endregion

    #region Jumping

    /// <summary>
    /// Get the jump vector based on the parameters.
    /// </summary>
    /// <param name="currentVel">The current velocity (specifically vertical velocity).</param>
    /// <param name="jumpHeight">The desired height for the player to jump to.</param>
    /// <param name="gravityVector">The gravity force being applied to the player.</param>
    /// <returns>The velocity to apply to the player to get the desired jump.</returns>
    private Vector3 GetJumpVector(Vector3 currentVel, float jumpHeight, Vector3 gravityVector)
    {
        // Using grav.mag because grav.y results in -x and dont want to use Mathf.Abs(grav.y) as its not important to single out one grav dir yet.
        // Player jumps one slightly over the ground, thus causing a "jump" but the player does not jump and is forced to wait the jump check cooldown.
        return new Vector3(0, -Mathf.Min(currentVel.y, 0) + (m_rb.mass * Mathf.Sqrt(2f * gravityVector.magnitude * jumpHeight))
            + (gravityVector.y * Time.fixedDeltaTime), 0);
    }


    /// <summary>
    /// Reset's the jumping parameters to allow the player to jump again when touching valid ground.
    /// </summary>
    private void ResetJumpWhenGrounded()
    {
        if (m_lateGrounded && m_currentSlopeState != SlopeState.SteepSlope && m_currentWaitUntilJumpRestAllowed <= 0)
        {
            m_isJumping = false;
        }
        else if (m_rb.linearVelocity.y < 0 && m_currentWaitUntilJumpRestAllowed <= 0)
        {
            m_isJumping = false;
        }
    }

    /// <summary>
    /// Check to see if the player is able to jump.
    /// </summary>
    /// <returns>True if the play can jump this frame.</returns>
    private bool CanPlayerJump()
    {
        if (IsGrounded && !m_isJumping && m_currentSlopeState != SlopeState.SteepSlope)
        {
            return true;
        }
        else
        {
            return false;
        }
    }


    #endregion



    #region Ground and Gravity

    /// <summary>
    /// Updates the gravity velocity this physics frame.
    /// </summary>
    private void UpdateGravityVel()
    {
        if (IsGrounded && m_verticalVel.y < 1)
            m_verticalVel = Vector3.zero;
        else
            m_verticalVel += GetGravityVector() * Time.fixedDeltaTime;
    }

    /// <summary>
    /// Does a sphere check below the player to see if they are standing on valid ground.
    /// </summary>
    /// <returns>True if there is ground below the player.</returns>
    private bool CheckIsGrounded()
    {
        float rad = GetNearRadius();

        // Debug.DrawLine(GetWorldFeetPos(), GetWorldFeetPos() + Vector3.forward, Color.brown);

        return Physics.CheckSphere(GetWorldFeetPos() + (Vector3.up * rad) + (Vector3.down * 0.1f), rad, m_groundLayer);
    }

    /// <summary>
    /// Samples the surface below the player and returns the average of the surfaces combined normal.
    /// </summary>
    /// <returns>The average normal from all surfaces.</returns>
    private Vector3 SampleGroundNormal()
    {
        // ? Possible parameters to be moved.
        // No. Best to keep here for now.
        const float k_range = 1f;
        const int k_groundAverageSampleSize = 9;
        float rad = GetMaxRadius();
        RaycastHit hit;


        Vector3 middlePoint = GetWorldFeetPos() + (Vector3.up * rad);

        Vector3 groundAvg = Vector3.zero;
        int count = 0;

        for (int i = 0; i < k_groundAverageSampleSize; i++)
        {
            if (i <= 0)
            {
                if (Physics.Raycast(middlePoint, Vector3.down, out hit, rad + k_range, m_groundLayer, QueryTriggerInteraction.Ignore))
                {
                    groundAvg += hit.normal;
                    count++;

                    Debug.DrawLine(middlePoint, hit.point, Color.green, 0.1f);
                }
                else
                {
                    Debug.DrawRay(middlePoint, Vector3.down * (rad + k_range), Color.red, 0.1f);
                }

                continue; // Exit this loop early to prevent accidental execution of other code. 
            }


            if (Physics.Raycast((Quaternion.AngleAxis(360f / k_groundAverageSampleSize * (i - 1), Vector3.up) * (Vector3.forward * rad)) + middlePoint,
                Vector3.down, out hit, rad + k_range, m_groundLayer, QueryTriggerInteraction.Ignore))
            {
                groundAvg += hit.normal;
                count++;

                Debug.DrawLine((Quaternion.AngleAxis(360f / k_groundAverageSampleSize * (i - 1), Vector3.up) * (Vector3.forward * rad)) + middlePoint,
                    hit.point, Color.green, 0.1f);
            }
            else
            {
                Debug.DrawRay((Quaternion.AngleAxis(360f / k_groundAverageSampleSize * (i - 1), Vector3.up) * (Vector3.forward * rad)) + middlePoint,
                        Vector3.down * (rad + k_range), Color.red, 0.1f);
            }
        }

        return groundAvg / count;
    }


    /// <summary>
    /// Updates the stored slope state with the normal average of the current surface.
    /// </summary>
    /// <param name="groundNormalAvg">The surface's normal.</param>
    private SlopeState UpdateSlopeState(Vector3 groundNormalAvg)
    {
        float angle = Vector3.Angle(groundNormalAvg.normalized, Vector3.up);

        if (angle > k_slopeToSteepSlopeThreshold)
        {
            return SlopeState.SteepSlope;
        }
        else if (angle > k_floorToSlopeThreshold)
        {
            return SlopeState.SlightSlope;
        }
        else
        {
            return SlopeState.FlatGround;
        }
    }


    #endregion



    #region Stepping
    /// <summary>
    /// Runs the stepping logic when necessary.
    /// </summary>
    private void HandleStepping()
    {
        if (IsGrounded)
        {
            // if (rb.SweepTest(transform.worldToLocalMatrix * dir.normalized, out RaycastHit hitInfo, 1f))
            StepHandle(m_inputWishDirWorld.normalized, m_groundNormalAverage);
        }
    }

    // TODO: Add slope support?
    /// <summary>
    /// Handles stepping up steps and small ledges.
    /// </summary>
    /// <param name="moveDirectionThisFrame">The direction the movement is this frame.</param>
    private void StepHandle(Vector3 moveDirectionThisFrame, Vector3 groundNormal)
    {
        moveDirectionThisFrame.y = 0;

        // Could be simplified with new function.
        Vector3 pointAtFeet = transform.position + (Vector3.up * 0.05f) + (Vector3.down * GetHalfHeight());

        float stepHeight = 0.5f;

        float minStepAllowed = 0.1f;

        float minStepWithRadius = m_col.radius + minStepAllowed;

        int rayCount = 5; // dont go below 2

        float heightIncrement = stepHeight / (float)(rayCount - 1f);

        // print("H: " + heightIncrement);

        bool canStep = false;
        int iteration = 0;

        for (int i = 0; i < rayCount; i++)
        {
            bool rayRes = Physics.Raycast(pointAtFeet + (Vector3.up * (heightIncrement * i)), Vector3.ProjectOnPlane(moveDirectionThisFrame.normalized, m_groundNormalAverage), out RaycastHit hitInfo,
                minStepWithRadius, m_groundLayer, QueryTriggerInteraction.Ignore);

            Debug.DrawLine(pointAtFeet + (Vector3.up * (heightIncrement * i)), (pointAtFeet + (Vector3.up * (heightIncrement * i)))
                + (Vector3.ProjectOnPlane(moveDirectionThisFrame.normalized, m_groundNormalAverage) * minStepWithRadius), Color.blue, 10f);

            // if (rayRes)
            // {
            //     // print(hitInfo.transform.gameObject.name);
            //     Debug.DrawLine(pointAtFeet + (Vector3.up * (heightIncrement * i)), hitInfo.point, Color.red, 10f);
            // }

            if (i == 0 && !rayRes)
            {
                // print("cannot step on air");
                // Stepping into the air.
                break; // we dont need to step.
            }
            else if (i == 0 && rayRes)
            {
                if (Vector3.Angle(hitInfo.normal, Vector3.up) < 80f || Vector3.Angle(hitInfo.normal, Vector3.up) > 100f)
                {
                    // print("failed angle check");
                    // Angle check failed.
                    break;
                }
            }


            if (!rayRes)
            {
                // print("can step");
                // Possible to step.
                canStep = true;
                iteration = i;
                break;
            }
        }

        if (!canStep)
        {
            // print("Cannot step up a wall");
            // Cannot step, max step height reached.
            return;
        }

        // print("able to step");
        // Able to step up.

        transform.position += Vector3.up * (heightIncrement * iteration);
    }

    #endregion



    #region Utility

    /// <summary>
    /// The the half height of the current player's height.
    /// </summary>
    /// <returns></returns>
    private float GetHalfHeight()
    {
        if (m_col.radius >= m_col.height / 2f)
        {
            return m_col.radius;
        }
        else
        {
            return m_col.height / 2f;
        }
    }

    /// <summary>
    /// Gets the full height of the player.
    /// </summary>
    /// <returns>The height of the player.</returns>
    private float GetFullHeight()
    {
        if (m_col.radius * 2f >= m_col.height)
        {
            return m_col.radius * 2f;
        }
        else
        {
            return m_col.height;
        }
    }

    /// <summary>
    /// Gets the position of the bottom of the capsule in world space.
    /// </summary>
    /// <returns>The feet position in the world.</returns>
    private Vector3 GetWorldFeetPos()
    {
        return transform.position - (transform.up * GetHalfHeight());
    }

    /// <summary>
    /// Get the current gravity vector to use in this current state.
    /// </summary>
    /// <returns></returns>
    Vector3 GetGravityVector()
    {
        return Physics.gravity * m_gravityScalar;
    }

    /// <summary>
    /// Get the near maximum of the radius (removes 20% of the radius))
    /// </summary>
    /// <returns>80% of the radius. (rad of 1, will return 0.8)</returns>
    float GetNearRadius()
    {
        return m_col.radius * 0.8f;
    }

    /// <summary>
    /// Get the near maximum of the radius (removes 20% of the radius))
    /// </summary>
    /// <returns>80% of the radius. (rad of 1, will return 0.8)</returns>
    float GetMaxRadius()
    {
        return m_col.radius;
    }

    /// <summary>
    /// Sets the height of the player. Leave blank to reset.
    /// </summary>
    /// <param name="height">The desired height.</param>
    void SetHeight(float height = -1f)
    {
        if (height <= 0)
        {
            m_col.height = m_defaultHeight;
            m_col.radius = m_defaultRadius;
        }
        else if (height >= m_defaultRadius)
        {
            m_col.height = height;
            m_col.radius = m_defaultRadius;
        }
        else
        {
            m_col.height = height;
            m_col.radius = height;
        }
    }

    public float GetStamina()
    {
        return m_stamina;
    }

    public float GetStaminaSprintResetPoint()
    {
        return m_minStaminaBeforeAllowSprintAgain;
    }

    public bool IsWaitingForMinStamina()
    {
        return m_isWaitingForStamina;
    }

    #endregion



    #region Input

    /// <summary>
    /// Updates the variables with the input states.
    /// </summary>
    private void PollInput()
    {
        Vector2 inputVector = m_movementInputAction.ReadValue<Vector2>();
        Vector3 inputInWorld = new Vector3(inputVector.x, 0, inputVector.y);

        m_inputWishDirWorld = m_orientation.transform.TransformDirection(inputInWorld);

        m_isJumpKeyDown = m_jumpInputAction.IsPressed();

        m_isSprintKeyDown = m_sprintInputAction.IsPressed();

        m_isCrouchKeyDown = m_crouchInputAction.IsPressed();

        m_lookDelta = m_lookInputAction.ReadValue<Vector2>();
    }

    #endregion



    #region Stat setting

    /// <summary>
    /// Set the local variables from the player stats.
    /// </summary>
    /// <param name="stats">The stats to read from.</param>
    public void UpdateVariablesWithStats(PlayerStats stats)
    {
        if (stats is null)
        {
            Debug.LogError("No player stats! Using default values!");
            stats = new PlayerStats();
            // return;
        }

        stats.ApplyStats(this);

        // walkSpeed = stats.WalkSpeed;
        // runSpeed = stats.GroundRunSpeedStat.GetCurrentValue();
        // airSpeed = stats.AirSpeed;

        // grAccel = stats.GroundRunSpeedStat.GetCurrentValue() * stats.GroundAccelerationPercentBase;
        // airAccel = stats.AirSpeed * stats.AirAccelerationPercentBase;

        // jumpUpSpeed = stats.JumpForce;
        // // slideBoostForce = stats.SlideBoostForce;
        // // airBoostForce = stats.AirBoostForce;

        // slideBoostForce = stats.GroundRunSpeedStat.GetCurrentValue() * stats.SlideBoostPercentageStat.GetCurrentValue();
        // airBoostForce = stats.AirSpeed * stats.AirBoostPercentageStat.GetCurrentValue();

        // groundFriction = stats.GroundFriction;
        // airFriction = stats.AirFriction;
    }

    #endregion

}
