using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace QuarantineBreach
{
    /// <summary>
    /// Physical loot pouch dropped by defeated zombies, requiring the player to press F to loot.
    /// </summary>
    public class CorpseLootDrop : MonoBehaviour, IInteractable
    {
        [SerializeField] private string dropId = "";
        [SerializeField] private int scrapAmount = 6;
        [SerializeField] private int pistolAmmoAmount = 0;
        [SerializeField] private int rifleAmmoAmount = 0;
        [SerializeField] private int medkitAmount = 0;

        private bool _collected;
        private Vector3 _targetGroundPos;
        private float _popTimer;
        private Vector3 _startPos;

        public void Initialize(string id, int scrap, int pistolAmmo, int rifleAmmo, int medkits, Sprite dropSprite, Material litMat)
        {
            dropId = id;
            scrapAmount = scrap;
            pistolAmmoAmount = pistolAmmo;
            rifleAmmoAmount = rifleAmmo;
            medkitAmount = medkits;

            _startPos = transform.position;
            _targetGroundPos = FindFloorPosition(transform.position);
            _popTimer = 0f;

            SpriteRenderer sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = dropSprite != null ? dropSprite : CreateFallbackLootSprite();
            sr.sortingOrder = 6;
            if (litMat != null) sr.sharedMaterial = litMat;

            // Subtle warm indicator glow so players notice dropped loot in dark scenes
            GameObject glowGo = new GameObject("LootGlow2D");
            glowGo.transform.SetParent(transform);
            glowGo.transform.localPosition = Vector3.zero;
            Light2D glow = glowGo.AddComponent<Light2D>();
            glow.lightType = Light2D.LightType.Point;
            glow.color = new Color(1f, 0.82f, 0.35f, 1f);
            glow.intensity = 0.65f;
            glow.pointLightInnerRadius = 0.1f;
            glow.pointLightOuterRadius = 1.35f;

            CircleCollider2D col = gameObject.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.7f;
        }

        private void Update()
        {
            if (_collected) return;

            if (_popTimer < 0.32f)
            {
                _popTimer += Time.deltaTime;
                float t = Mathf.Clamp01(_popTimer / 0.32f);
                float arc = Mathf.Sin(t * Mathf.PI) * 0.45f;
                Vector3 pos = Vector3.Lerp(_startPos, _targetGroundPos, t);
                pos.y += arc;
                transform.position = pos;
            }
            else
            {
                // Subtle idle pulse on ground
                transform.position = _targetGroundPos + new Vector3(0f, Mathf.Sin(Time.time * 3f) * 0.03f, 0f);
            }
        }

        public bool CanInteract(PlayerInteraction player) => !_collected;

        public string GetInteractionPrompt(PlayerInteraction player)
        {
            string summary = "";
            if (scrapAmount > 0) summary += $"+{scrapAmount} Scrap";
            if (pistolAmmoAmount > 0) summary += (summary.Length > 0 ? ", " : "") + $"+{pistolAmmoAmount} Pistol";
            if (rifleAmmoAmount > 0) summary += (summary.Length > 0 ? ", " : "") + $"+{rifleAmmoAmount} Rifle";
            if (medkitAmount > 0) summary += (summary.Length > 0 ? ", " : "") + $"+{medkitAmount} Medkit";
            return $"Press F to Loot ({summary})";
        }

        public void Interact(PlayerInteraction player)
        {
            if (_collected) return;

            PlayerInventory inv = player.GetComponent<PlayerInventory>();
            if (inv == null) return;

            string gained = "";
            if (scrapAmount > 0)
            {
                inv.AddScrap(scrapAmount);
                gained += $"+{scrapAmount} Scrap ";
            }
            if (pistolAmmoAmount > 0)
            {
                inv.AddAmmo(WeaponType.Pistol, pistolAmmoAmount);
                gained += $"+{pistolAmmoAmount} Pistol Ammo ";
            }
            if (rifleAmmoAmount > 0)
            {
                inv.AddAmmo(WeaponType.AssaultRifle, rifleAmmoAmount);
                gained += $"+{rifleAmmoAmount} Rifle Ammo ";
            }
            if (medkitAmount > 0 && inv.AddMedkit(medkitAmount))
            {
                gained += $"+{medkitAmount} Medkit ";
            }

            _collected = true;
            GameManager.Instance?.RegisterCollectedItem(dropId);
            AudioManager.Instance?.PlayPickup();
            HUDController.Instance?.ShowToast($"Looted: {gained.Trim()}");
            Destroy(gameObject);
        }

        private static Vector3 FindFloorPosition(Vector3 origin)
        {
            int groundMask = LayerMask.GetMask("Ground");
            RaycastHit2D hit = groundMask != 0
                ? Physics2D.Raycast(origin, Vector2.down, 4f, groundMask)
                : Physics2D.Raycast(origin + Vector3.down * 0.3f, Vector2.down, 4f);

            if (hit.collider != null && !hit.collider.isTrigger)
            {
                return new Vector3(origin.x, hit.point.y + 0.22f, 0f);
            }
            return new Vector3(origin.x, origin.y - 0.5f, 0f);
        }

        private static Sprite _cachedSprite;
        private static Sprite CreateFallbackLootSprite()
        {
            if (_cachedSprite != null) return _cachedSprite;
            Texture2D tex = new Texture2D(14, 12, TextureFormat.RGBA32, false);
            for (int y = 0; y < 12; y++)
            {
                for (int x = 0; x < 14; x++)
                {
                    if (x == 0 || x == 13 || y == 0 || y == 11)
                        tex.SetPixel(x, y, new Color(0.15f, 0.12f, 0.08f, 1f));
                    else if (y >= 7 && y <= 8 && x >= 4 && x <= 9)
                        tex.SetPixel(x, y, new Color(0.95f, 0.8f, 0.25f, 1f));
                    else
                        tex.SetPixel(x, y, new Color(0.45f, 0.35f, 0.2f, 1f));
                }
            }
            tex.Apply();
            tex.filterMode = FilterMode.Point;
            _cachedSprite = Sprite.Create(tex, new Rect(0, 0, 14, 12), new Vector2(0.5f, 0.5f), 32f);
            return _cachedSprite;
        }
    }
}
