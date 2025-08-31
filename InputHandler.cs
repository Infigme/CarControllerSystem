using UnityEngine;
using UnityEngine.InputSystem;

public class InputHandler : MonoBehaviour
{
    private PlayerInput m_playerInput;
    [HideInInspector]public InputAction drive, reverse, turn, drift;

    private void Awake()
    {
        m_playerInput = GetComponent<PlayerInput>();

        drive = m_playerInput.actions.FindAction("drive");
        reverse = m_playerInput.actions.FindAction("reverse");
        turn = m_playerInput.actions.FindAction("turn");
        drift = m_playerInput.actions.FindAction("drift");

    }//awake
}//class
