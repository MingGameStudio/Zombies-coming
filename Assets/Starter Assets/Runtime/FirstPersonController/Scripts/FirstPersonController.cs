using UnityEngine;
using Unity.Cinemachine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace StarterAssets
{
	[RequireComponent(typeof(CharacterController))]
#if ENABLE_INPUT_SYSTEM
	[RequireComponent(typeof(PlayerInput))]
#endif
	public class FirstPersonController : MonoBehaviour
	{
		[Header("Player")]
		[Tooltip("Move speed of the character in m/s")]
		public float MoveSpeed = 4.0f;
		[Tooltip("Sprint speed of the character in m/s")]
		public float SprintSpeed = 6.0f;
		[Tooltip("Rotation speed of the character")]
		public float RotationSpeed = 1.0f;
		[Tooltip("Acceleration and deceleration")]
		public float SpeedChangeRate = 10.0f;

		[Space(10)]
		[Tooltip("The height the player can jump")]
		public float JumpHeight = 1.2f;
		[Tooltip("The character uses its own gravity value. The engine default is -9.81f")]
		public float Gravity = -15.0f;

		[Space(10)]
		[Tooltip("Time required to pass before being able to jump again. Set to 0f to instantly jump again")]
		public float JumpTimeout = 0.1f;
		[Tooltip("Time required to pass before entering the fall state. Useful for walking down stairs")]
		public float FallTimeout = 0.15f;

		[Header("Player Grounded")]
		[Tooltip("If the character is grounded or not. Not part of the CharacterController built in grounded check")]
		public bool Grounded = true;
		[Tooltip("Useful for rough ground")]
		public float GroundedOffset = -0.14f;
		[Tooltip("The radius of the grounded check. Should match the radius of the CharacterController")]
		public float GroundedRadius = 0.5f;
		[Tooltip("What layers the character uses as ground")]
		public LayerMask GroundLayers;

		[Header("Cinemachine")]
		[Tooltip("The follow target set in the Cinemachine Virtual Camera that the camera will follow")]
		public GameObject CinemachineCameraTarget;
		[Tooltip("How far in degrees can you move the camera up")]
		public float TopClamp = 90.0f;
		[Tooltip("How far in degrees can you move the camera down")]
		public float BottomClamp = -90.0f;

		[Header("Aiming")]
		[Tooltip("Field of view while aiming")]
		[Min(1.0f)]
		public float AimFieldOfView = 25.0f;
		[Tooltip("Speed of the field-of-view transition")]
		[Min(0.01f)]
		public float AimFieldOfViewChangeSpeed = 12.0f;

		[Header("Shooting Audio")]
		[Tooltip("Sound played when the left mouse button is clicked")]
		public AudioClip ShootingSound;

		[Header("Shooting VFX")]
		[Tooltip("Particle effect prefab instantiated on every shot")]
		public GameObject ShootingVfxPrefab;
		[Tooltip("Position and rotation for the effect, such as an empty object at the gun muzzle. Defaults to the player transform when unassigned.")]
		public Transform ShootingVfxSpawnPoint;
		[Min(0.01f)]
		[Tooltip("Seconds before the spawned effect is destroyed. Set long enough for all particles to finish.")]
		public float ShootingVfxLifetime = 2.0f;

		[Header("Impact VFX")]
		[Tooltip("Particle effect prefab instantiated when a shot hits an object tagged Target. Its local forward (+Z) axis faces away from the surface.")]
		public GameObject ImpactVfxPrefab;
		[Min(0.01f)]
		[Tooltip("Seconds before the impact effect is destroyed. Set long enough for all particles to finish.")]
		public float ImpactVfxLifetime = 2.0f;

		// cinemachine
		private float _cinemachineTargetPitch;

		// player
		private float _speed;
		private float _rotationVelocity;
		private float _verticalVelocity;
		private float _terminalVelocity = 53.0f;

		// timeout deltatime
		private float _jumpTimeoutDelta;
		private float _fallTimeoutDelta;

	
#if ENABLE_INPUT_SYSTEM
		private PlayerInput _playerInput;
#endif
		private CharacterController _controller;
		private StarterAssetsInputs _input;
		private GameObject _mainCamera;
		private AudioSource _shootingAudioSource;
		private CameraRecoil _cameraRecoil;
		private CinemachineCamera _cinemachineCamera;
		private GameState _gameState;
		private float _defaultFieldOfView;

		private GunRecoil _gunRecoil;

		private const float _threshold = 0.01f;

		private bool IsCurrentDeviceMouse
		{
			get
			{
				#if ENABLE_INPUT_SYSTEM
				return _playerInput.currentControlScheme == "KeyboardMouse";
				#else
				return false;
				#endif
			}
		}

		private void Awake()
		{
			_shootingAudioSource = GetComponent<AudioSource>();
			if (_shootingAudioSource == null)
			{
				_shootingAudioSource = gameObject.AddComponent<AudioSource>();
				_shootingAudioSource.playOnAwake = false;
			}

			// get a reference to our main camera
			if (_mainCamera == null)
			{
				_mainCamera = GameObject.FindGameObjectWithTag("MainCamera");
			}
		}

		private void Start()
		{
			_controller = GetComponent<CharacterController>();
			_input = GetComponent<StarterAssetsInputs>();
			if (_mainCamera != null)
			{
				_gunRecoil = _mainCamera.GetComponentInChildren<GunRecoil>();
			}
			_cinemachineCamera = FindFirstObjectByType<CinemachineCamera>();
			if (_cinemachineCamera != null)
			{
				_defaultFieldOfView = _cinemachineCamera.Lens.FieldOfView;
			}
			_gameState = FindFirstObjectByType<GameState>();
			if (CinemachineCameraTarget != null)
			{
				_cameraRecoil = CinemachineCameraTarget.GetComponentInChildren<CameraRecoil>();
			}

#if ENABLE_INPUT_SYSTEM
			_playerInput = GetComponent<PlayerInput>();
#else
			Debug.LogError( "Starter Assets package is missing dependencies. Please use Tools/Starter Assets/Reinstall Dependencies to fix it");
#endif

			// reset our timeouts on start
			_jumpTimeoutDelta = JumpTimeout;
			_fallTimeoutDelta = FallTimeout;
		}

		private void Update()
		{
			#if ENABLE_INPUT_SYSTEM
			bool isAiming = Mouse.current != null && Mouse.current.rightButton.isPressed;
			#else
			bool isAiming = Input.GetMouseButton(1);
			#endif
			if (_gameState != null)
			{
				_gameState.isAiming = isAiming;
			}
			UpdateAimFieldOfView(isAiming);

			#if ENABLE_INPUT_SYSTEM
			if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
			#else
			if (Input.GetMouseButtonDown(0))
			#endif
			{
				LockCursor();
				Shoot();
				if (ShootingSound != null)
				{
					_shootingAudioSource.PlayOneShot(ShootingSound);
				}
			}

			if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
			{
				_gameState?.StartReload();
			}

			JumpAndGravity();
			GroundedCheck();
			Move();
		}

		private void UpdateAimFieldOfView(bool isAiming)
		{
			if (_cinemachineCamera == null) return;

			var lens = _cinemachineCamera.Lens;
			float targetFieldOfView = isAiming
				? Mathf.Min(AimFieldOfView, _defaultFieldOfView)
				: _defaultFieldOfView;
			lens.FieldOfView = Mathf.Lerp(lens.FieldOfView, targetFieldOfView, Time.deltaTime * AimFieldOfViewChangeSpeed);
			_cinemachineCamera.Lens = lens;
		}

		private void Shoot()
		{
			if (_gameState == null || _gameState.IsReloading || _gameState.bulletsNumber <= 0)
			{
				return;
			}
			_gameState.bulletsNumber--;

			PlayShootingVfx();
			if (_gunRecoil != null)
			{
				_gunRecoil.Recoil();
			}

			if (_cameraRecoil != null)
			{
				_cameraRecoil.Recoil();
			}

			if (_mainCamera == null)
			{
				_mainCamera = GameObject.FindGameObjectWithTag("MainCamera");
			}

			if (_mainCamera == null || !_mainCamera.TryGetComponent(out Camera camera)) return;

			Ray ray = camera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
			if (Physics.Raycast(ray, out RaycastHit hit) && hit.collider.CompareTag("Target"))
			{
				PlayImpactVfx(hit);
				Destroy(hit.collider.gameObject);
			}

			//_cameraRecoil?.Fire();
			//_gunRecoil?.Fire();
		}

		private void PlayImpactVfx(RaycastHit hit)
		{
			if (ImpactVfxPrefab == null) return;

			// Keep the effect independent of the target so destroying it does not remove the particles.
			GameObject effect = Instantiate(ImpactVfxPrefab, hit.point, Quaternion.FromToRotation(Vector3.forward, hit.normal));
			effect.SetActive(true);

			foreach (ParticleSystem particles in effect.GetComponentsInChildren<ParticleSystem>())
			{
				particles.Play(false);
			}

			Destroy(effect, Mathf.Max(0.01f, ImpactVfxLifetime));
		}

		private void PlayShootingVfx()
		{
			if (ShootingVfxPrefab == null) return;

			Transform spawnPoint = ShootingVfxSpawnPoint != null ? ShootingVfxSpawnPoint : transform;
			GameObject effect = Instantiate(ShootingVfxPrefab, spawnPoint.position, spawnPoint.rotation);
			effect.SetActive(true);

			// Explicitly play each system, including prefabs with Play On Awake disabled.
			foreach (ParticleSystem particles in effect.GetComponentsInChildren<ParticleSystem>())
			{
				particles.Play(false);
			}

			Destroy(effect, Mathf.Max(0.01f, ShootingVfxLifetime));
		}

		private void LockCursor()
		{
			Cursor.lockState = CursorLockMode.Locked;
			Cursor.visible = false;
			if (_input != null)
			{
				_input.cursorLocked = true;
			}
		}

		private void LateUpdate()
		{
			CameraRotation();
		}

		private void GroundedCheck()
		{
			// set sphere position, with offset
			Vector3 spherePosition = new Vector3(transform.position.x, transform.position.y - GroundedOffset, transform.position.z);
			Grounded = Physics.CheckSphere(spherePosition, GroundedRadius, GroundLayers, QueryTriggerInteraction.Ignore);
		}

		private void CameraRotation()
		{
			// Preserve small mouse movements while keeping the threshold for other devices.
			if (IsCurrentDeviceMouse || _input.look.sqrMagnitude >= _threshold)
			{
				//Don't multiply mouse input by Time.deltaTime
				float deltaTimeMultiplier = IsCurrentDeviceMouse ? 1.0f : Time.deltaTime;
				
				_cinemachineTargetPitch += _input.look.y * RotationSpeed * deltaTimeMultiplier;
				_rotationVelocity = _input.look.x * RotationSpeed * deltaTimeMultiplier;

				// clamp our pitch rotation
				_cinemachineTargetPitch = ClampAngle(_cinemachineTargetPitch, BottomClamp, TopClamp);

				// Preserve recoil when this controller overwrites the camera target's rotation.
				float recoilOffset = _cameraRecoil != null ? _cameraRecoil.GetRecoilOffset(CinemachineCameraTarget.transform) : 0f;
				CinemachineCameraTarget.transform.localRotation = Quaternion.Euler(_cinemachineTargetPitch - recoilOffset, 0.0f, 0.0f);

				// rotate the player left and right
				transform.Rotate(Vector3.up * _rotationVelocity);
			}
		}

		private void Move()
		{
			// set target speed based on move speed, sprint speed and if sprint is pressed
			float targetSpeed = _input.sprint ? SprintSpeed : MoveSpeed;

			// a simplistic acceleration and deceleration designed to be easy to remove, replace, or iterate upon

			// note: Vector2's == operator uses approximation so is not floating point error prone, and is cheaper than magnitude
			// if there is no input, set the target speed to 0
			if (_input.move == Vector2.zero) targetSpeed = 0.0f;

			// a reference to the players current horizontal velocity
			float currentHorizontalSpeed = new Vector3(_controller.velocity.x, 0.0f, _controller.velocity.z).magnitude;

			float speedOffset = 0.1f;
			float inputMagnitude = _input.analogMovement ? _input.move.magnitude : 1f;

			// accelerate or decelerate to target speed
			if (currentHorizontalSpeed < targetSpeed - speedOffset || currentHorizontalSpeed > targetSpeed + speedOffset)
			{
				// creates curved result rather than a linear one giving a more organic speed change
				// note T in Lerp is clamped, so we don't need to clamp our speed
				_speed = Mathf.Lerp(currentHorizontalSpeed, targetSpeed * inputMagnitude, Time.deltaTime * SpeedChangeRate);

				// round speed to 3 decimal places
				_speed = Mathf.Round(_speed * 1000f) / 1000f;
			}
			else
			{
				_speed = targetSpeed;
			}

			// normalise input direction
			Vector3 inputDirection = new Vector3(_input.move.x, 0.0f, _input.move.y).normalized;

			// note: Vector2's != operator uses approximation so is not floating point error prone, and is cheaper than magnitude
			// if there is a move input rotate player when the player is moving
			if (_input.move != Vector2.zero)
			{
				// move
				inputDirection = transform.right * _input.move.x + transform.forward * _input.move.y;
			}

			// move the player
			_controller.Move(inputDirection.normalized * (_speed * Time.deltaTime) + new Vector3(0.0f, _verticalVelocity, 0.0f) * Time.deltaTime);
		}

		private void JumpAndGravity()
		{
			if (Grounded)
			{
				// reset the fall timeout timer
				_fallTimeoutDelta = FallTimeout;

				// stop our velocity dropping infinitely when grounded
				if (_verticalVelocity < 0.0f)
				{
					_verticalVelocity = -2f;
				}

				// Jump
				if (_input.jump && _jumpTimeoutDelta <= 0.0f)
				{
					// the square root of H * -2 * G = how much velocity needed to reach desired height
					_verticalVelocity = Mathf.Sqrt(JumpHeight * -2f * Gravity);
				}

				// jump timeout
				if (_jumpTimeoutDelta >= 0.0f)
				{
					_jumpTimeoutDelta -= Time.deltaTime;
				}
			}
			else
			{
				// reset the jump timeout timer
				_jumpTimeoutDelta = JumpTimeout;

				// fall timeout
				if (_fallTimeoutDelta >= 0.0f)
				{
					_fallTimeoutDelta -= Time.deltaTime;
				}

				// if we are not grounded, do not jump
				_input.jump = false;
			}

			// apply gravity over time if under terminal (multiply by delta time twice to linearly speed up over time)
			if (_verticalVelocity < _terminalVelocity)
			{
				_verticalVelocity += Gravity * Time.deltaTime;
			}
		}

		private static float ClampAngle(float lfAngle, float lfMin, float lfMax)
		{
			if (lfAngle < -360f) lfAngle += 360f;
			if (lfAngle > 360f) lfAngle -= 360f;
			return Mathf.Clamp(lfAngle, lfMin, lfMax);
		}

		private void OnDrawGizmosSelected()
		{
			Color transparentGreen = new Color(0.0f, 1.0f, 0.0f, 0.35f);
			Color transparentRed = new Color(1.0f, 0.0f, 0.0f, 0.35f);

			if (Grounded) Gizmos.color = transparentGreen;
			else Gizmos.color = transparentRed;

			// when selected, draw a gizmo in the position of, and matching radius of, the grounded collider
			Gizmos.DrawSphere(new Vector3(transform.position.x, transform.position.y - GroundedOffset, transform.position.z), GroundedRadius);
		}
	}
}
