using UnityEngine;

public class WolfFootIK : MonoBehaviour
{
    private Animator _animator;
    public LayerMask terrainLayer; // Selectează layer-ul terenului tău în Inspector

    [Header("Setări Aliniere Pantă")]
    public float rotationSpeed = 10f; // Cât de repede se adaptează la un teren nou
    public float raycastDistance = 2f;
    public float bodyOffset = 0.1f; // Ajustează înălțimea corpului dacă intră prea mult în teren

    void Start() => _animator = GetComponent<Animator>();

    void Update()
    {
        AlignBodyWithTerrain();
    }

    void AlignBodyWithTerrain()
    {
        RaycastHit hit;
        // Tragem o rază din centrul lupului (puțin mai de sus) în jos
        Vector3 origin = transform.position + Vector3.up * 1f;

        if (Physics.Raycast(origin, Vector3.down, out hit, raycastDistance + 1f, terrainLayer))
        {
            // Ajustăm înălțimea de bază pe teren
            Vector3 targetPosition = transform.position;
            targetPosition.y = hit.point.y + bodyOffset;
            transform.position = targetPosition;

            // Calculăm rotația pe pantă folosind normala suprafeței (hit.normal)
            Vector3 forward = transform.forward;
            // Proiectăm vectorul înainte al lupului pe planul pantei pentru a nu pierde direcția de mers
            Vector3 projectedForward = Vector3.ProjectOnPlane(forward, hit.normal);

            Quaternion targetRotation = Quaternion.LookRotation(projectedForward, hit.normal);

            // Rotim lin corpul ca să nu aibă mișcări bruște pe dâmburi
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * rotationSpeed);
        }
    }

    void OnAnimatorIK(int layerIndex)
    {
        if (_animator)
        {
            AdjustFoot(AvatarIKGoal.RightFoot);
            AdjustFoot(AvatarIKGoal.LeftFoot);
        }
    }

    void AdjustFoot(AvatarIKGoal foot)
    {
        RaycastHit hit;
        Vector3 footPos = _animator.GetIKPosition(foot);

        // Tragem o rază de la poziția actuală a piciorului (puțin mai de sus, raportat la axa globală)
        if (Physics.Raycast(footPos + Vector3.up * 0.5f, Vector3.down, out hit, 1.5f, terrainLayer))
        {
            _animator.SetIKPositionWeight(foot, 1f);

            // Aliniem poziția piciorului pe teren
            _animator.SetIKPosition(foot, hit.point + Vector3.up * 0.05f);

            // OPȚIONAL: Rotim și laba piciorului să fie paralelă cu panta
            _animator.SetIKRotationWeight(foot, 1f);
            Quaternion footRotation = Quaternion.LookRotation(_animator.GetIKRotation(foot) * Vector3.forward, hit.normal);
            _animator.SetIKRotation(foot, footRotation);
        }
    }
}