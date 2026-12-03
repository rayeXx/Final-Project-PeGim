using UnityEngine;

namespace QuarantineBreach
{
    /// <summary>
    /// Readable paper note resting on a table/desk that opens DocumentNoteUI to reveal codes or key hints.
    /// </summary>
    public class DocumentInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string documentId = "doc_note";
        [SerializeField] private string noteTitle = "FIELD LOG";
        [TextArea(3, 8)]
        [SerializeField] private string noteBody = "";
        [SerializeField] private string hintHighlight = "";
        [SerializeField] private string objectiveOnRead = "";

        private bool _hasReadOnce;

        public void Configure(string id, string title, string body, string hint = "", string newObjective = "")
        {
            documentId = id;
            noteTitle = title;
            noteBody = body;
            hintHighlight = hint;
            objectiveOnRead = newObjective;
        }

        public bool CanInteract(PlayerInteraction player) => true;

        public string GetInteractionPrompt(PlayerInteraction player)
        {
            string key = KeyBindingManager.GetKeyLabel(GameAction.Interact);
            return $"Press {key} to Read Note";
        }

        public void Interact(PlayerInteraction player)
        {
            if (!_hasReadOnce)
            {
                _hasReadOnce = true;
                GameManager.Instance?.RegisterCollectedItem(documentId);
            }

            string objToApply = !string.IsNullOrEmpty(objectiveOnRead) ? objectiveOnRead : "";
            DocumentNoteUI.Instance?.OpenNote(noteTitle, noteBody, hintHighlight, objToApply);
        }
    }
}
