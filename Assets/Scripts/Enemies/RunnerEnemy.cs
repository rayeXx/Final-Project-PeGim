using UnityEngine;

namespace QuarantineBreach
{
    /// <summary>
    /// Fast, aggressive zombie that pressures the player during reloads (PRD 8.1).
    /// </summary>
    public class RunnerEnemy : EnemyBase
    {
        protected override void Awake()
        {
            maxHealth = 45f;
            patrolSpeed = 1.8f;
            chaseSpeed = 4.5f;
            attackDamage = 12f;
            attackRange = 1.25f;
            attackCooldown = 0.8f;
            visionRange = 9.5f;
            bodyDamageMultiplier = 1f;
            scrapDropAmount = 8;
            base.Awake();
        }
    }
}
