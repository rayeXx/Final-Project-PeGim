using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace QuarantineBreach
{
    /// <summary>
    /// Detects nearby IInteractable objects and triggers interaction with F (PRD 12.2 & 12.3).
    /// </summary>
    public class PlayerInteraction : MonoBehaviour
    {
        [SerializeField] private float interactRadius = 0.90f;
        [SerializeField] private float maxHorizontalDistance = 0.68f;
        [SerializeField] private float maxVerticalDistance = 1.20f;

        private readonly List<IInteractable> _nearby = new List<IInteractable>();
        private PlayerHealth _health;
        private PlayerStealth _stealth;
        private IInteractable _currentTarget;

        private void Awake()
        {
            _health = GetComponent<PlayerHealth>();
            _stealth = GetComponent<PlayerStealth>();
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                HUDController.Instance?.SetInteractionPrompt(null);
                return;
            }

            if (_health != null && _health.IsDead)
            {
                HUDController.Instance?.SetInteractionPrompt(null);
                return;
            }

            if (_stealth != null && _stealth.IsHiding && _stealth.CurrentSpot != null)
            {
                string keyLabel = KeyBindingManager.GetShortLabel(GameAction.Interact);
                HUDController.Instance?.SetInteractionPrompt($"Press {keyLabel} to Exit Hide");
                if (KeyBindingManager.WasPressedThisFrame(GameAction.Interact))
                {
                    _stealth.ExitHide();
                }
                return;
            }

            RefreshNearestInteractable();

            if (_currentTarget != null)
            {
                string keyLabel = KeyBindingManager.GetShortLabel(GameAction.Interact);
                string rawPrompt = _currentTarget.GetInteractionPrompt(this);
                string formattedPrompt = rawPrompt != null ? rawPrompt.Replace("Press F ", $"Press {keyLabel} ") : null;
                HUDController.Instance?.SetInteractionPrompt(formattedPrompt);
                if (KeyBindingManager.WasPressedThisFrame(GameAction.Interact))
                {
                    _currentTarget.Interact(this);
                }
            }
            else
            {
                HUDController.Instance?.SetInteractionPrompt(null);
            }
        }

        private void RefreshNearestInteractable()
        {
            _nearby.Clear();
            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, interactRadius);
            float bestDist = float.MaxValue;
            IInteractable best = null;

            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i] == null) continue;
                IInteractable interactable = hits[i].GetComponent<IInteractable>();
                if (interactable == null) interactable = hits[i].GetComponentInParent<IInteractable>();
                if (interactable == null || !interactable.CanInteract(this)) continue;

                MonoBehaviour targetBehaviour = interactable as MonoBehaviour;
                Vector2 targetPos = targetBehaviour != null
                    ? (Vector2)targetBehaviour.transform.position
                    : (Vector2)hits[i].transform.position;

                float dx = Mathf.Abs(targetPos.x - transform.position.x);
                float dy = Mathf.Abs(targetPos.y - transform.position.y);
                if (dx > maxHorizontalDistance || dy > maxVerticalDistance) continue;

                float dist = Vector2.SqrMagnitude(targetPos - (Vector2)transform.position);
                if (dist < bestDist)
                {
                    bestDist = dist;
                    best = interactable;
                }
            }

            _currentTarget = best;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, interactRadius);
        }
    }
}
