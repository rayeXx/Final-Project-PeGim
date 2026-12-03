using UnityEngine;
using UnityEngine.UI;

namespace QuarantineBreach
{
    /// <summary>
    /// Full-screen aged paper document viewer displaying clues, key locations, codes, and story logs.
    /// </summary>
    public class DocumentNoteUI : MonoBehaviour
    {
        public static DocumentNoteUI Instance { get; private set; }

        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Text titleText;
        [SerializeField] private Text bodyText;
        [SerializeField] private Text hintText;
        [SerializeField] private Text footerHintText;

        public bool IsOpen => panelRoot != null && panelRoot.activeSelf;

        private int _openedFrame;
        private string _pendingObjective;

        private void Awake()
        {
            Instance = this;
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        public void BindUI(GameObject root, Text title, Text body, Text hint, Text footerHint)
        {
            panelRoot = root;
            titleText = title;
            bodyText = body;
            hintText = hint;
            footerHintText = footerHint;
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        public void OpenNote(string title, string body, string hint = "", string objectiveOnRead = "")
        {
            if (panelRoot == null) return;

            if (titleText != null) titleText.text = string.IsNullOrEmpty(title) ? "FIELD NOTE" : title;
            if (bodyText != null) bodyText.text = body;

            if (hintText != null)
            {
                bool hasHint = !string.IsNullOrEmpty(hint);
                hintText.gameObject.SetActive(hasHint);
                hintText.text = hint;
            }

            if (footerHintText != null)
            {
                string interactKey = KeyBindingManager.GetKeyLabel(GameAction.Interact);
                footerHintText.text = $"Press [{interactKey}] or [Esc] to put paper down";
            }

            _pendingObjective = objectiveOnRead;
            _openedFrame = Time.frameCount;

            panelRoot.SetActive(true);
            GameManager.Instance?.SetState(GameState.DocumentUI);
            AudioManager.Instance?.PlayPaperRustle();
        }

        public void CloseNote()
        {
            if (!IsOpen) return;

            if (panelRoot != null) panelRoot.SetActive(false);
            AudioManager.Instance?.PlayPaperRustle();
            GameManager.Instance?.SetState(GameState.Playing);

            if (!string.IsNullOrEmpty(_pendingObjective))
            {
                GameManager.Instance?.SetObjective(_pendingObjective);
                _pendingObjective = "";
            }
        }

        private void Update()
        {
            if (!IsOpen || Time.frameCount <= _openedFrame) return;

            if (KeyBindingManager.WasPressedThisFrame(GameAction.Interact))
            {
                CloseNote();
            }
        }
    }
}
