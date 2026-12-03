using UnityEngine;

namespace QuarantineBreach
{
    /// <summary>
    /// Distinguishes Head vs Body hitboxes for Headshot bonus damage (PRD 6.2 & 8.4).
    /// </summary>
    public class EnemyHitZone : MonoBehaviour
    {
        [SerializeField] private bool isHead = false;
        [SerializeField] private EnemyBase ownerEnemy;

        public bool IsHead => isHead;
        public EnemyBase OwnerEnemy
        {
            get
            {
                if (ownerEnemy == null) ownerEnemy = GetComponentInParent<EnemyBase>();
                return ownerEnemy;
            }
        }

        public void Configure(EnemyBase owner, bool head)
        {
            ownerEnemy = owner;
            isHead = head;
        }
    }
}
