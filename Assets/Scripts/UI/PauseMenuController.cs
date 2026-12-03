using UnityEngine;
using UnityEngine.InputSystem;

namespace QuarantineBreach
{
    /// <summary>
    /// Handles Escape Pause Menu with Resume, Restart from Checkpoint, Controls, and Main Menu confirmation (PRD 13.2).
    /// </summary>
    public class PauseMenuController : MonoBehaviour
    {
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject controlsPanel;
        [SerializeField] private KeyBindingOptionsUI keyBindingUI;
        [SerializeField] private GameObject confirmMainMenuPanel;

        private bool _isPaused;

        private void Awake()
        {
            if (pausePanel != null) pausePanel.SetActive(false);
            if (controlsPanel != null) controlsPanel.SetActive(false);
            if (confirmMainMenuPanel != null) confirmMainMenuPanel.SetActive(false);
        }

        public void BindPanels(GameObject pause, GameObject controls, KeyBindingOptionsUI optionsUI, GameObject confirmMain)
        {
            pausePanel = pause;
            controlsPanel = controls;
            keyBindingUI = optionsUI;
            confirmMainMenuPanel = confirmMain;
            if (pausePanel != null) pausePanel.SetActive(false);
            if (controlsPanel != null) controlsPanel.SetActive(false);
            if (confirmMainMenuPanel != null) confirmMainMenuPanel.SetActive(false);
        }

        private void Update()
        {
            if (!KeyBindingManager.WasPressedThisFrame(GameAction.Pause)) return;

            if (DocumentNoteUI.Instance != null && DocumentNoteUI.Instance.IsOpen)
            {
                DocumentNoteUI.Instance.CloseNote();
                return;
            }

            if (SafehouseUI.Instance != null && SafehouseUI.Instance.IsOpen)
            {
                SafehouseUI.Instance.Close();
                return;
            }

            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Dead) return;

            if (_isPaused) Resume();
            else Pause();
        }

        public void Pause()
        {
            _isPaused = true;
            if (pausePanel != null) pausePanel.SetActive(true);
            if (controlsPanel != null) controlsPanel.SetActive(false);
            if (keyBindingUI != null) keyBindingUI.Close();
            if (confirmMainMenuPanel != null) confirmMainMenuPanel.SetActive(false);
            GameManager.Instance?.SetState(GameState.Paused);
        }

        public void Resume()
        {
            _isPaused = false;
            if (pausePanel != null) pausePanel.SetActive(false);
            if (controlsPanel != null) controlsPanel.SetActive(false);
            if (keyBindingUI != null) keyBindingUI.Close();
            if (confirmMainMenuPanel != null) confirmMainMenuPanel.SetActive(false);
            GameManager.Instance?.SetState(GameState.Playing);
        }

        public void RestartFromCheckpoint()
        {
            AudioManager.Instance?.PlayUIClick();
            _isPaused = false;
            GameManager.Instance?.RestartFromCheckpoint();
        }

        public void ToggleControls(bool show)
        {
            AudioManager.Instance?.PlayUIClick();
            if (keyBindingUI != null)
            {
                if (show) keyBindingUI.Open();
                else keyBindingUI.Close();
            }
            else if (controlsPanel != null)
            {
                controlsPanel.SetActive(show);
            }
        }

        public void CloseControls()
        {
            ToggleControls(false);
        }

        public void AskReturnMainMenu()
        {
            AudioManager.Instance?.PlayUIClick();
            if (confirmMainMenuPanel != null) confirmMainMenuPanel.SetActive(true);
        }

        public void CancelReturnMainMenu()
        {
            AudioManager.Instance?.PlayUIClick();
            if (confirmMainMenuPanel != null) confirmMainMenuPanel.SetActive(false);
        }

        public void ConfirmReturnMainMenu()
        {
            AudioManager.Instance?.PlayUIClick();
            _isPaused = false;
            GameManager.Instance?.ReturnToMainMenu();
        }
    }
}
