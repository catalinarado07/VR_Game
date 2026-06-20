using UnityEngine;

public class WolfPlatformAligner : MonoBehaviour
{
    [Header("Layer-ul Terenului")]
    public LayerMask terrainLayer;

    [Header("Platformele din ierarhia lupului")]
    public Transform frontLeftPlatform;
    public Transform frontRightPlatform;
    public Transform backLeftPlatform;
    public Transform backRightPlatform;

    [Header("Setări Înclinare Corp (Unghi Perfect)")]
    public float bodyOffset = 0.1f;       // Cât de sus stă corpul față de sol 
    public float zOffsetFrontBack = 0.6f;  // Distanța între razele din față și spate (potrivește lungimea lupului)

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

        // Tragem raze din fața și din spatele lupului pentru a calcula panta exactă
        Vector3 frontPoint = transform.position + transform.forward * zOffsetFrontBack + Vector3.up * 2f;
        Vector3 backPoint = transform.position - transform.forward * zOffsetFrontBack + Vector3.up * 2f;

        bool groundFront = Physics.Raycast(frontPoint, Vector3.down, out hitFront, 5f, terrainLayer);
        bool groundBack = Physics.Raycast(backPoint, Vector3.down, out hitBack, 5f, terrainLayer);

        if (groundFront && groundBack)
        {
            // 1. Poziționăm înălțimea corpului exact pe media dintre cele două puncte lovite
            Vector3 targetPosition = transform.position;
            targetPosition.y = ((hitFront.point.y + hitBack.point.y) / 2f) + bodyOffset;
            transform.position = targetPosition;

            // 2. Calculăm vectorul direcției pantei dintre punctul din spate și cel din față
            Vector3 slopeDirection = (hitFront.point - hitBack.point).normalized;

            // Calculăm media normalelor solului pentru a ști cum se înclină stânga/dreapta
            Vector3 surfaceNormal = (hitFront.normal + hitBack.normal).normalized;

            // Forțăm rotația, ca lupul să aibă EXACT unghiul pantei în acel cadru
            transform.rotation = Quaternion.LookRotation(slopeDirection, surfaceNormal);
        }

        // 3. Lipim și platformele de picioare pe sol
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

            // Rotește laba piciorului după panta locală
            platform.rotation = Quaternion.FromToRotation(transform.up, footHit.normal) * transform.rotation;
        }
    }
}