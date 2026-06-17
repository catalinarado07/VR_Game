using UnityEngine;

public class WolfFootIK : MonoBehaviour
{
    private Animator _animator;
    public LayerMask terrainLayer; // Selectează layer-ul terenului tău în Inspector

    void Start() => _animator = GetComponent<Animator>();

    void OnAnimatorIK(int layerIndex)
    {
        if (_animator)
        {
            // Ajustăm piciorul drept (exemplu pentru un lup)
            AdjustFoot(AvatarIKGoal.RightFoot);
            AdjustFoot(AvatarIKGoal.LeftFoot);
        }
    }

    void AdjustFoot(AvatarIKGoal foot)
    {
        RaycastHit hit;
        Vector3 footPos = _animator.GetIKPosition(foot);

        // Tragem o rază de sus în jos de la nivelul șoldului
        if (Physics.Raycast(footPos + Vector3.up, Vector3.down, out hit, 2f, terrainLayer))
        {
            _animator.SetIKPositionWeight(foot, 1f);
            _animator.SetIKPosition(foot, hit.point + Vector3.up * 0.05f); // 0.05f este offset-ul tălpii
        }
    }
}