using UnityEngine;

namespace QuarantineBreach
{
    /// <summary>
    /// Environmental hazard such as barbed wire or deep pit (PRD 5.5).
    /// </summary>
    public class EnvironmentalHazard : MonoBehaviour
    {
        [SerializeField] private float damagePerTick = 12f;
        [SerializeField] private float tickInterval = 0.7f;
        [SerializeField] private bool instantKill = false;

        private float _nextTickTime;

        private void OnTriggerStay2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;

            PlayerHealth health = other.GetComponent<PlayerHealth>();
            if (health == null || health.IsDead) return;

            if (instantKill)
            {
                health.TakeDamage(9999f);
                return;
            }

            if (Time.time >= _nextTickTime)
            {
                _nextTickTime = Time.time + tickInterval;
                health.TakeDamage(damagePerTick);
            }
        }
    }
}
