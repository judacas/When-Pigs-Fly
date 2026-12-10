using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
	public float maxSpeed = 12f;

	public float speedUp = 0.1f;

	public float slowDown = 0.1f;

	[SerializeField]
	private Vector3 finalVelocity;

	[SerializeField]
	private Vector2 currentVel;

	[SerializeField]
	private Vector2 inputVel;

	[SerializeField]
	private Vector2 targetVel;

	[SerializeField]
	private Vector2 oldInput;

	[SerializeField]
	private Vector2 lastChange;

	[SerializeField]
	private Vector2 speedInterpolaters;

	private bool isFlying;

	private bool interactPressed;

	private InputAction movement;

	private InputAction interact;

	private void Start()
	{
		lastChange = new Vector2(Time.time, Time.time);
		oldInput = Vector2.zero;
		movement = new InputAction("PlayerMovement", InputActionType.Value, "<Gamepad>/leftStick");
		movement.AddCompositeBinding("Dpad").With("Up", "<Keyboard>/w").With("Up", "<Keyboard>/upArrow")
			.With("Down", "<Keyboard>/s")
			.With("Down", "<Keyboard>/downArrow")
			.With("Left", "<Keyboard>/a")
			.With("Left", "<Keyboard>/leftArrow")
			.With("Right", "<Keyboard>/d")
			.With("Right", "<Keyboard>/rightArrow");
		interact = new InputAction("Playerinteract", InputActionType.Value, "<Gamepad>/a");
		interact.AddBinding("<Keyboard>/space");
		interact.AddBinding("<Keyboard>/e");
		interact.AddBinding("<Mouse>/leftButton");
		movement.Enable();
		interact.Enable();
	}

	private void FixedUpdate()
	{
		oldInput = inputVel;
		inputVel = movement.ReadValue<Vector2>();
		if (inputVel.x != oldInput.x)
		{
			lastChange.x = Time.time;
		}
		if (inputVel.y != oldInput.y)
		{
			lastChange.y = Time.time;
		}
		interactPressed = Mathf.Approximately(interact.ReadValue<float>(), 1f);
		currentVel = new Vector2(finalVelocity.x, finalVelocity.z);
		speedInterpolaters.x = ((inputVel.x == 0f) ? ((Time.time - lastChange.x) / slowDown) : ((Time.time - lastChange.x) / speedUp));
		targetVel.x = Mathf.Lerp(0f, inputVel.x * maxSpeed * Time.deltaTime, speedInterpolaters.x);
		targetVel.y = Mathf.Lerp(0f, maxSpeed, speedInterpolaters.y);
		finalVelocity = new Vector3(targetVel.x, 0f, targetVel.y);
		base.transform.position += finalVelocity;
	}
}
