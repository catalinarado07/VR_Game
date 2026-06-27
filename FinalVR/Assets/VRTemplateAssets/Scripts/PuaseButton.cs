using UnityEngine;
using UnityEngine.InputSystem;

public class VRPause : MonoBehaviour
{
    [SerializeField] private InputActionReference pauseAction; // butonul B sau meniu
    [SerializeField] private MenuManager menuManager;

    private void OnEnable()
    {
        if (pauseAction != null)
            pauseAction.action.performed += OnPause;
    }

    private void OnDisable()
    {
        if (pauseAction != null)
            pauseAction.action.performed -= OnPause;
    }

    private void OnPause(InputAction.CallbackContext context)
    {
        menuManager.ShowMenu();
    }
}