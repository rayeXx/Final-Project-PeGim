using UnityEngine;

namespace QuarantineBreach
{
    /// <summary>
    /// Handles Arya's stealth hiding state inside HidingSpots (PRD 6.6).
    /// </summary>
    public class PlayerStealth : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer bodyRenderer;
        [SerializeField] private Collider2D[] bodyColliders;

        public bool IsHiding { get; private set; }
        public bool WasSpottedEntering { get; private set; }
        public HidingSpot CurrentSpot { get; private set; }

        private PlayerCombat _combat;
        private SpriteRenderer[] _allRenderers;
        private Color[] _originalColors;

        private void Awake()
        {
            _combat = GetComponent<PlayerCombat>();
            _allRenderers = GetComponentsInChildren<SpriteRenderer>(true);
            _originalColors = new Color[_allRenderers.Length];
            for (int i = 0; i < _allRenderers.Length; i++)
            {
                _originalColors[i] = _allRenderers[i] != null ? _allRenderers[i].color : Color.white;
            }
            if (bodyColliders == null || bodyColliders.Length == 0)
            {
                bodyColliders = GetComponentsInChildren<Collider2D>();
            }
        }

        public void EnterHide(HidingSpot spot)
        {
            if (IsHiding || spot == null) return;

            // Check if any active enemy currently has line of sight on Arya as he hides
            WasSpottedEntering = CheckIfSeenByAnyEnemy();

            IsHiding = true;
            CurrentSpot = spot;

            for (int i = 0; i < _allRenderers.Length; i++)
            {
                if (_allRenderers[i] != null)
                {
                    Color c = _originalColors[i];
                    _allRenderers[i].color = new Color(c.r, c.g, c.b, 0.25f);
                }
            }

            if (_combat != null)
            {
                _combat.SetFlashlightSuppressed(true);
            }

            AudioManager.Instance?.PlayDoor();
            HUDController.Instance?.ShowToast(WasSpottedEntering
                ? "Hiding (Spotted entering!)"
                : "Hidden from nearby infected");
        }

        public void ExitHide()
        {
            if (!IsHiding) return;

            IsHiding = false;
            WasSpottedEntering = false;
            CurrentSpot = null;

            for (int i = 0; i < _allRenderers.Length; i++)
            {
                if (_allRenderers[i] != null)
                {
                    _allRenderers[i].color = _originalColors[i];
                }
            }

            if (_combat != null)
            {
                _combat.SetFlashlightSuppressed(false);
            }

            AudioManager.Instance?.PlayDoor();
        }

        private bool CheckIfSeenByAnyEnemy()
        {
            EnemyBase[] enemies = FindObjectsByType<EnemyBase>(FindObjectsSortMode.None);
            for (int i = 0; i < enemies.Length; i++)
            {
                if (enemies[i] != null && enemies[i].CanCurrentlySeePlayer())
                {
                    return true;
                }
            }
            return false;
        }
    }
}
