using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.InputSystem;

public class PlayerAttack : MonoBehaviour
{
    [Header("Setări Atac")]
    [SerializeField] private float attackRange = 5f;
    [SerializeField] private float attackDamage = 25f;

    [Header("VR - XR Interaction Toolkit")]
    [SerializeField] private Transform rightHandController;
    [SerializeField] private InputActionReference triggerAction; // RightHand/Activate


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
        TryAttack();
    }

    private void TryAttack()
    {
        if (rightHandController == null) return;

        Ray ray = new Ray(rightHandController.position, rightHandController.forward);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, attackRange))
        {
            BearAI bear = hit.collider.GetComponent<BearAI>();
            if (bear != null)
            {
                bear.TakeDamage(attackDamage);
                Debug.Log($"[PlayerAttack] Ai lovit ursul! Damage: {attackDamage}");
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (rightHandController == null) return;
        Gizmos.color = Color.red;
        Gizmos.DrawRay(rightHandController.position, rightHandController.forward * attackRange);
    }
}