using UnityEngine;

public class UIManager : MonoBehaviour
{
    // Această linie va crea slotul "Menu Panel" în Inspector
    [SerializeField] private GameObject menuPanel;
    private bool _isMenuOpen = false;

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            ToggleMenu();
        }
    }

    public void ToggleMenu()
    {
        _isMenuOpen = !_isMenuOpen;

        // Verifică dacă am setat panoul în Inspector înainte de a-l activa
        if (menuPanel != null)
        {
            menuPanel.SetActive(_isMenuOpen);
        }

        Time.timeScale = _isMenuOpen ? 0f : 1f;
        Cursor.visible = _isMenuOpen;
        Cursor.lockState = _isMenuOpen ? CursorLockMode.None : CursorLockMode.Locked;
    }
}