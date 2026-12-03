using UnityEngine;
using UnityEngine.UI;

namespace QuarantineBreach
{
    /// <summary>
    /// Controls Main Menu: Continue, New Game (3 slots + overwrite confirm), Load (3 slots), Credits, and Exit confirm (PRD 13.1).
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [Header("Primary Buttons")]
        [SerializeField] private Button continueButton;
        [SerializeField] private Text continueStatusText;

        [Header("Sub Panels")]
        [SerializeField] private GameObject slotSelectPanel;
        [SerializeField] private Text slotPanelTitle;
        [SerializeField] private Text[] slotInfoTexts;
        [SerializeField] private Button[] slotButtons;
        [SerializeField] private GameObject overwriteConfirmPanel;
        [SerializeField] private Text overwriteConfirmText;
        [SerializeField] private KeyBindingOptionsUI optionsUI;
        [SerializeField] private GameObject creditsPanel;
        [SerializeField] private GameObject exitConfirmPanel;

        private bool _isNewGameMode;
        private int _pendingOverwriteSlot = -1;

        private void Awake()
        {
            EnsureGameManagerExists();
        }

        private void Start()
        {
            RefreshContinueButton();
            CloseAllSubPanels();
        }

        public void BindUI(
            Button contBtn,
            Text contStatus,
            GameObject slotPanel,
            Text slotTitle,
            Text[] slotTexts,
            Button[] slotBtns,
            GameObject overwritePanel,
            Text overwriteTxt,
            KeyBindingOptionsUI optsUI,
            GameObject credits,
            GameObject exitPanel)
        {
            continueButton = contBtn;
            continueStatusText = contStatus;
            slotSelectPanel = slotPanel;
            slotPanelTitle = slotTitle;
            slotInfoTexts = slotTexts;
            slotButtons = slotBtns;
            overwriteConfirmPanel = overwritePanel;
            overwriteConfirmText = overwriteTxt;
            optionsUI = optsUI;
            creditsPanel = credits;
            exitConfirmPanel = exitPanel;
        }

        private static void EnsureGameManagerExists()
        {
            if (GameManager.Instance == null)
            {
                GameObject gm = new GameObject("GameManager");
                gm.AddComponent<GameManager>();
            }
        }

        private void RefreshContinueButton()
        {
            bool hasSave = SaveSystem.HasAnyValidSave();
            if (continueButton != null) continueButton.interactable = hasSave;
            if (continueStatusText != null)
            {
                if (hasSave)
                {
                    int slot = SaveSystem.GetLastValidSlot();
                    SaveData data = SaveSystem.LoadSlot(slot);
                    continueStatusText.text = data != null
                        ? $"Continue (Slot {slot}: {data.chapter} - {data.checkpointID})"
                        : "Continue";
                }
                else
                {
                    continueStatusText.text = "Continue (No Save Data)";
                }
            }
        }

        public void OnClickContinue()
        {
            AudioManager.Instance?.PlayUIClick();
            EnsureGameManagerExists();
            GameManager.Instance.ContinueLastGame();
        }

        public void OnClickNewGame()
        {
            AudioManager.Instance?.PlayUIClick();
            _isNewGameMode = true;
            OpenSlotPanel("SELECT SAVE SLOT — NEW GAME");
        }

        public void OnClickLoad()
        {
            AudioManager.Instance?.PlayUIClick();
            _isNewGameMode = false;
            OpenSlotPanel("LOAD GAME — SELECT SLOT");
        }

        public void OnClickOptions()
        {
            AudioManager.Instance?.PlayUIClick();
            CloseAllSubPanels();
            if (optionsUI != null) optionsUI.Open();
        }

        public void OnClickCredits()
        {
            AudioManager.Instance?.PlayUIClick();
            CloseAllSubPanels();
            if (creditsPanel != null) creditsPanel.SetActive(true);
        }

        public void OnClickExit()
        {
            AudioManager.Instance?.PlayUIClick();
            CloseAllSubPanels();
            if (exitConfirmPanel != null) exitConfirmPanel.SetActive(true);
        }

        public void OnConfirmExitYes()
        {
            AudioManager.Instance?.PlayUIClick();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void CloseAllSubPanels()
        {
            if (slotSelectPanel != null) slotSelectPanel.SetActive(false);
            if (overwriteConfirmPanel != null) overwriteConfirmPanel.SetActive(false);
            if (optionsUI != null) optionsUI.Close();
            if (creditsPanel != null) creditsPanel.SetActive(false);
            if (exitConfirmPanel != null) exitConfirmPanel.SetActive(false);
        }

        private void OpenSlotPanel(string title)
        {
            CloseAllSubPanels();
            if (slotSelectPanel != null) slotSelectPanel.SetActive(true);
            if (slotPanelTitle != null) slotPanelTitle.text = title;

            for (int i = 0; i < SaveSystem.MaxSlots; i++)
            {
                int slotNum = i + 1;
                SaveData data = SaveSystem.LoadSlot(slotNum);
                bool valid = data != null && data.isValid;

                if (slotInfoTexts != null && i < slotInfoTexts.Length && slotInfoTexts[i] != null)
                {
                    if (valid)
                    {
                        int mins = Mathf.FloorToInt(data.playTimeSeconds / 60f);
                        int secs = Mathf.FloorToInt(data.playTimeSeconds % 60f);
                        slotInfoTexts[i].text = $"SLOT {slotNum}  |  {data.chapter} — {data.checkpointID}  |  {mins:00}:{secs:00}  ({data.lastSavedTimestamp})";
                    }
                    else
                    {
                        slotInfoTexts[i].text = $"SLOT {slotNum}  |  Empty Slot";
                    }
                }

                if (slotButtons != null && i < slotButtons.Length && slotButtons[i] != null)
                {
                    slotButtons[i].interactable = _isNewGameMode || valid;
                }
            }
        }

        public void OnSelectSlot(int slotNumber)
        {
            AudioManager.Instance?.PlayUIClick();
            EnsureGameManagerExists();

            if (_isNewGameMode)
            {
                if (SaveSystem.SlotExists(slotNumber))
                {
                    _pendingOverwriteSlot = slotNumber;
                    if (overwriteConfirmPanel != null) overwriteConfirmPanel.SetActive(true);
                    if (overwriteConfirmText != null)
                    {
                        overwriteConfirmText.text = $"Slot {slotNumber} already has save data.\nOverwrite and start New Game?";
                    }
                }
                else
                {
                    GameManager.Instance.StartNewGame(slotNumber);
                }
            }
            else
            {
                GameManager.Instance.LoadGameFromSlot(slotNumber);
            }
        }

        public void OnConfirmOverwriteYes()
        {
            AudioManager.Instance?.PlayUIClick();
            if (_pendingOverwriteSlot >= 1)
            {
                GameManager.Instance.StartNewGame(_pendingOverwriteSlot);
            }
        }

        public void OnConfirmOverwriteNo()
        {
            AudioManager.Instance?.PlayUIClick();
            _pendingOverwriteSlot = -1;
            if (overwriteConfirmPanel != null) overwriteConfirmPanel.SetActive(false);
        }
    }
}
