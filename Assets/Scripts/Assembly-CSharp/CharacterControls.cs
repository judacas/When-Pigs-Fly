using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

public class CharacterControls : IInputActionCollection, IEnumerable<InputAction>, IEnumerable, IDisposable
{
	public struct BasicActions
	{
		private CharacterControls m_Wrapper;

		public InputAction Move => m_Wrapper.m_Basic_Move;

		public bool enabled => Get().enabled;

		public BasicActions(CharacterControls wrapper)
		{
			m_Wrapper = wrapper;
		}

		public InputActionMap Get()
		{
			return m_Wrapper.m_Basic;
		}

		public void Enable()
		{
			Get().Enable();
		}

		public void Disable()
		{
			Get().Disable();
		}

		public static implicit operator InputActionMap(BasicActions set)
		{
			return set.Get();
		}

		public void SetCallbacks(IBasicActions instance)
		{
			if (m_Wrapper.m_BasicActionsCallbackInterface != null)
			{
				Move.started -= m_Wrapper.m_BasicActionsCallbackInterface.OnMove;
				Move.performed -= m_Wrapper.m_BasicActionsCallbackInterface.OnMove;
				Move.canceled -= m_Wrapper.m_BasicActionsCallbackInterface.OnMove;
			}
			m_Wrapper.m_BasicActionsCallbackInterface = instance;
			if (instance != null)
			{
				Move.started += instance.OnMove;
				Move.performed += instance.OnMove;
				Move.canceled += instance.OnMove;
			}
		}
	}

	public struct NewactionmapActions
	{
		private CharacterControls m_Wrapper;

		public InputAction Newaction => m_Wrapper.m_Newactionmap_Newaction;

		public bool enabled => Get().enabled;

		public NewactionmapActions(CharacterControls wrapper)
		{
			m_Wrapper = wrapper;
		}

		public InputActionMap Get()
		{
			return m_Wrapper.m_Newactionmap;
		}

		public void Enable()
		{
			Get().Enable();
		}

		public void Disable()
		{
			Get().Disable();
		}

		public static implicit operator InputActionMap(NewactionmapActions set)
		{
			return set.Get();
		}

		public void SetCallbacks(INewactionmapActions instance)
		{
			if (m_Wrapper.m_NewactionmapActionsCallbackInterface != null)
			{
				Newaction.started -= m_Wrapper.m_NewactionmapActionsCallbackInterface.OnNewaction;
				Newaction.performed -= m_Wrapper.m_NewactionmapActionsCallbackInterface.OnNewaction;
				Newaction.canceled -= m_Wrapper.m_NewactionmapActionsCallbackInterface.OnNewaction;
			}
			m_Wrapper.m_NewactionmapActionsCallbackInterface = instance;
			if (instance != null)
			{
				Newaction.started += instance.OnNewaction;
				Newaction.performed += instance.OnNewaction;
				Newaction.canceled += instance.OnNewaction;
			}
		}
	}

	public interface IBasicActions
	{
		void OnMove(InputAction.CallbackContext context);
	}

	public interface INewactionmapActions
	{
		void OnNewaction(InputAction.CallbackContext context);
	}

	private readonly InputActionMap m_Basic;

	private IBasicActions m_BasicActionsCallbackInterface;

	private readonly InputAction m_Basic_Move;

	private readonly InputActionMap m_Newactionmap;

	private INewactionmapActions m_NewactionmapActionsCallbackInterface;

	private readonly InputAction m_Newactionmap_Newaction;

	public InputActionAsset asset { get; }

	public InputBinding? bindingMask
	{
		get
		{
			return asset.bindingMask;
		}
		set
		{
			asset.bindingMask = value;
		}
	}

	public ReadOnlyArray<InputDevice>? devices
	{
		get
		{
			return asset.devices;
		}
		set
		{
			asset.devices = value;
		}
	}

	public ReadOnlyArray<InputControlScheme> controlSchemes => asset.controlSchemes;

	public BasicActions Basic => new BasicActions(this);

	public NewactionmapActions Newactionmap => new NewactionmapActions(this);

	public CharacterControls()
	{
		asset = InputActionAsset.FromJson("{\n    \"name\": \"CharacterControls\",\n    \"maps\": [\n        {\n            \"name\": \"Basic\",\n            \"id\": \"27915539-3252-4ae7-b887-db7c871993d5\",\n            \"actions\": [\n                {\n                    \"name\": \"Move\",\n                    \"type\": \"Value\",\n                    \"id\": \"8f8c55d4-27c6-4e68-9ce0-7ec7dcf718dd\",\n                    \"expectedControlType\": \"Vector2\",\n                    \"processors\": \"\",\n                    \"interactions\": \"\"\n                }\n            ],\n            \"bindings\": [\n                {\n                    \"name\": \"Keyboard\",\n                    \"id\": \"07ca363e-184b-40a4-adc4-6cba9f551f4f\",\n                    \"path\": \"2DVector\",\n                    \"interactions\": \"\",\n                    \"processors\": \"\",\n                    \"groups\": \"\",\n                    \"action\": \"Move\",\n                    \"isComposite\": true,\n                    \"isPartOfComposite\": false\n                },\n                {\n                    \"name\": \"up\",\n                    \"id\": \"064fae0a-f550-4a71-8643-3444e33c27f3\",\n                    \"path\": \"<Keyboard>/w\",\n                    \"interactions\": \"\",\n                    \"processors\": \"\",\n                    \"groups\": \"\",\n                    \"action\": \"Move\",\n                    \"isComposite\": false,\n                    \"isPartOfComposite\": true\n                },\n                {\n                    \"name\": \"down\",\n                    \"id\": \"c0c1123c-75de-4fb8-84a8-d011f751620a\",\n                    \"path\": \"<Keyboard>/s\",\n                    \"interactions\": \"\",\n                    \"processors\": \"\",\n                    \"groups\": \"\",\n                    \"action\": \"Move\",\n                    \"isComposite\": false,\n                    \"isPartOfComposite\": true\n                },\n                {\n                    \"name\": \"left\",\n                    \"id\": \"e143a34b-a79a-49af-9ac9-93b12112a32c\",\n                    \"path\": \"<Keyboard>/a\",\n                    \"interactions\": \"\",\n                    \"processors\": \"\",\n                    \"groups\": \"\",\n                    \"action\": \"Move\",\n                    \"isComposite\": false,\n                    \"isPartOfComposite\": true\n                },\n                {\n                    \"name\": \"right\",\n                    \"id\": \"e47f843b-a6f8-4398-80e5-cf41a563b1f1\",\n                    \"path\": \"<Keyboard>/d\",\n                    \"interactions\": \"\",\n                    \"processors\": \"\",\n                    \"groups\": \"\",\n                    \"action\": \"Move\",\n                    \"isComposite\": false,\n                    \"isPartOfComposite\": true\n                },\n                {\n                    \"name\": \"\",\n                    \"id\": \"0d2d3a98-d116-4d0f-a170-1f3ea559aa43\",\n                    \"path\": \"<Gamepad>/leftStick\",\n                    \"interactions\": \"\",\n                    \"processors\": \"\",\n                    \"groups\": \"\",\n                    \"action\": \"Move\",\n                    \"isComposite\": false,\n                    \"isPartOfComposite\": false\n                }\n            ]\n        },\n        {\n            \"name\": \"New action map\",\n            \"id\": \"1cd1e3a0-b4e9-46a1-9da2-738a303b4295\",\n            \"actions\": [\n                {\n                    \"name\": \"New action\",\n                    \"type\": \"Button\",\n                    \"id\": \"dbe4baa8-a059-4f45-8d5c-28c472c08e61\",\n                    \"expectedControlType\": \"Button\",\n                    \"processors\": \"\",\n                    \"interactions\": \"\"\n                }\n            ],\n            \"bindings\": [\n                {\n                    \"name\": \"\",\n                    \"id\": \"db10d8a1-ed31-4329-8719-a24c78150657\",\n                    \"path\": \"\",\n                    \"interactions\": \"\",\n                    \"processors\": \"\",\n                    \"groups\": \"\",\n                    \"action\": \"New action\",\n                    \"isComposite\": false,\n                    \"isPartOfComposite\": false\n                },\n                {\n                    \"name\": \"\",\n                    \"id\": \"3c7c09e3-762c-4e54-97c5-384b8df2c29e\",\n                    \"path\": \"<Mouse>/leftButton\",\n                    \"interactions\": \"\",\n                    \"processors\": \"\",\n                    \"groups\": \"\",\n                    \"action\": \"New action\",\n                    \"isComposite\": false,\n                    \"isPartOfComposite\": false\n                }\n            ]\n        }\n    ],\n    \"controlSchemes\": []\n}");
		m_Basic = asset.FindActionMap("Basic", throwIfNotFound: true);
		m_Basic_Move = m_Basic.FindAction("Move", throwIfNotFound: true);
		m_Newactionmap = asset.FindActionMap("New action map", throwIfNotFound: true);
		m_Newactionmap_Newaction = m_Newactionmap.FindAction("New action", throwIfNotFound: true);
	}

	public void Dispose()
	{
		UnityEngine.Object.Destroy(asset);
	}

	public bool Contains(InputAction action)
	{
		return asset.Contains(action);
	}

	public IEnumerator<InputAction> GetEnumerator()
	{
		return asset.GetEnumerator();
	}

	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	public void Enable()
	{
		asset.Enable();
	}

	public void Disable()
	{
		asset.Disable();
	}
}
