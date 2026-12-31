using QuarantineBreach;
using UnityEngine;

public class OneWayPlatform : MonoBehaviour
{
    PlayerController playerControls;
    PlatformEffector2D platformEffector;

    private void Awake()
    {
        platformEffector = GetComponent<PlatformEffector2D>();
    }

    private void Update()
    {
        if (playerControls == null || platformEffector == null)
            return;

        if (playerControls.fallThrough)
        {
            Rigidbody2D rb = playerControls.GetComponent<Rigidbody2D>();
            if (rb != null)
                rb.WakeUp();

            platformEffector.rotationalOffset = 180;
            playerControls = null;
            CancelInvoke(nameof(ResetPlatform));
            Invoke(nameof(ResetPlatform), 0.4f);
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.collider.CompareTag("Player"))
            playerControls = collision.gameObject.GetComponent<PlayerController>();
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.collider.CompareTag("Player"))
            playerControls = null;
    }

    private void ResetPlatform()
    {
        if (platformEffector != null)
            platformEffector.rotationalOffset = 0;
    }
}