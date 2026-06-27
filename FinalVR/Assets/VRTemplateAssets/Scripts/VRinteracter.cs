using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class VRMenuInteractor : MonoBehaviour
{
    [SerializeField] private Transform rightHandController;
    [SerializeField] private InputActionReference triggerAction;
    [SerializeField] private float rayDistance = 10f;

    private void OnEnable()
    {
        if (triggerAction != null)
            triggerAction.action.performed += OnTriggerPressed;
    }

    private void OnDisable()
    {
        if (triggerAction != null)
            triggerAction.action.performed -= OnTriggerPressed;
    }

    private void OnTriggerPressed(InputAction.CallbackContext context)
    {
        if (rightHandController == null) return;

        Ray ray = new Ray(rightHandController.position, rightHandController.forward);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, rayDistance))
        {
            Button button = hit.collider.GetComponent<Button>();
            if (button != null)
                button.onClick.Invoke();
        }
    }
}