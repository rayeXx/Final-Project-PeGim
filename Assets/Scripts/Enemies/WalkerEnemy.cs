using UnityEngine;

namespace QuarantineBreach
{
    /// <summary>
    /// Standard slow-moving zombie (PRD 8.1).
    /// </summary>
    public class WalkerEnemy : EnemyBase
    {
        protected override void Awake()
        {
            maxHealth = 60f;
            patrolSpeed = 1.25f;
            chaseSpeed = 2.2f;
            attackDamage = 15f;
            attackRange = 1.3f;
            attackCooldown = 1.2f;
            bodyDamageMultiplier = 1f;
            scrapDropAmount = 6;
            base.Awake();
        }
    }
}
