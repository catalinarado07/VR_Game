using UnityEngine;

public class BearPlatformAligner : MonoBehaviour
{
    [Header("Layer-ul Terenului")]
    public LayerMask terrainLayer;

    [Header("Platformele din ierarhia ursului")]
    public Transform frontLeftPlatform;
    public Transform frontRightPlatform;
    public Transform backLeftPlatform;
    public Transform backRightPlatform;

    [Header("Setări Înclinare Corp")]
    public float bodyOffset = 0.1f;
    public float zOffsetFrontBack = 0.8f; // Potrivește lungimea ursului (mai mare decât lupul)

    [Header("Setări Picioare")]
    public float footOffset = 0.02f;
    public float footRayDistance = 3f;

    void LateUpdate()
    {
        AlignBodyToExactSlope();
    }

    void AlignBodyToExactSlope()
    {
        RaycastHit hitFront;
        RaycastHit hitBack;

        Vector3 frontPoint = transform.position + transform.forward * zOffsetFrontBack + Vector3.up * 2f;
        Vector3 backPoint = transform.position - transform.forward * zOffsetFrontBack + Vector3.up * 2f;

        bool groundFront = Physics.Raycast(frontPoint, Vector3.down, out hitFront, 5f, terrainLayer);
        bool groundBack = Physics.Raycast(backPoint, Vector3.down, out hitBack, 5f, terrainLayer);

        if (groundFront && groundBack)
        {
            // Înălțimea corpului = media dintre cele două puncte
            Vector3 targetPosition = transform.position;
            targetPosition.y = ((hitFront.point.y + hitBack.point.y) / 2f) + bodyOffset;
            transform.position = targetPosition;

            // Rotație după panta exactă a terenului
            Vector3 slopeDirection = (hitFront.point - hitBack.point).normalized;
            Vector3 surfaceNormal = (hitFront.normal + hitBack.normal).normalized;
            transform.rotation = Quaternion.LookRotation(slopeDirection, surfaceNormal);
        }

        // Lipim platformele de picioare pe sol
        PositionSinglePlatform(frontLeftPlatform);
        PositionSinglePlatform(frontRightPlatform);
        PositionSinglePlatform(backLeftPlatform);
        PositionSinglePlatform(backRightPlatform);
    }

    void PositionSinglePlatform(Transform platform)
    {
        if (platform == null) return;

        RaycastHit footHit;
        Vector3 rayOrigin = platform.position + Vector3.up * 1.5f;

        if (Physics.Raycast(rayOrigin, Vector3.down, out footHit, footRayDistance, terrainLayer))
        {
            Vector3 newPosition = platform.position;
            newPosition.y = footHit.point.y + footOffset;
            platform.position = newPosition;

            platform.rotation = Quaternion.FromToRotation(transform.up, footHit.normal) * transform.rotation;
        }
    }
}