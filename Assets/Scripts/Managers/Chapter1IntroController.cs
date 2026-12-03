using System.Collections;
using UnityEngine;

namespace QuarantineBreach
{
    /// <summary>
    /// Short opening sequence where Arya emerges from the quarantine perimeter forest onto the main road.
    /// Runs only when starting near the forest spawn so checkpoint restores mid-level are unaffected.
    /// </summary>
    public class Chapter1IntroController : MonoBehaviour
    {
        [SerializeField] private float forestExitTargetX = -20.2f;
        [SerializeField] private float walkInputSpeed = 0.88f;
        [SerializeField] private float maxDuration = 3.0f;

        private void Start()
        {
            StartCoroutine(PlayForestIntroIfAtStart());
        }

        private IEnumerator PlayForestIntroIfAtStart()
        {
            // Wait one frame so GameManager checkpoint restoration completes first
            yield return null;

            GameObject playerGo = GameObject.FindGameObjectWithTag("Player");
            if (playerGo == null) yield break;

            if (playerGo.transform.position.x > forestExitTargetX - 1.5f)
            {
                yield break;
            }

            PlayerController controller = playerGo.GetComponent<PlayerController>();
            if (controller == null) yield break;

            HUDController.Instance?.ShowToast("OUTSKIRTS PERIMETER — ENTERING QUARANTINE ZONE", 2.4f);
            controller.SetCutsceneMove(true, walkInputSpeed);

            float elapsed = 0f;
            while (playerGo.transform.position.x < forestExitTargetX && elapsed < maxDuration)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }

            controller.SetCutsceneMove(false, 0f);
        }
    }
}
