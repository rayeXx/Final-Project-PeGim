using UnityEngine;

namespace QuarantineBreach
{
    /// <summary>
    /// Heavy armored zombie resistant to body shots; vulnerable to Headshots and Shotgun (PRD 6.2 & 8.1).
    /// </summary>
    public class BruteEnemy : EnemyBase
    {
        protected override void Awake()
        {
            maxHealth = 180f;
            patrolSpeed = 0.9f;
            chaseSpeed = 1.75f;
            attackDamage = 30f;
            attackRange = 1.65f;
            attackCooldown = 1.6f;
            bodyDamageMultiplier = 0.5f;
            scrapDropAmount = 20;
            base.Awake();
        }
    }
}
