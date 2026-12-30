namespace ZombieDoomsday.Audio
{
    using System.Collections;
    using UnityEngine;

    /// <summary>Posts a Wwise event after a delay on the audio host (e.g. pump after a shotgun shot).</summary>
    internal sealed class AudioDelayRunner : MonoBehaviour
    {
        public void PostAfter(float delaySeconds, string wwiseEvent, GameObject target)
        {
            if (target == null || string.IsNullOrEmpty(wwiseEvent))
            {
                return;
            }

            StartCoroutine(PostAfterRoutine(delaySeconds, wwiseEvent, target));
        }

        private static IEnumerator PostAfterRoutine(float delaySeconds, string wwiseEvent, GameObject target)
        {
            if (delaySeconds > 0f)
            {
                yield return new WaitForSeconds(delaySeconds);
            }

            if (target != null && AkSoundEngine.IsInitialized())
            {
                AkSoundEngine.PostEvent(wwiseEvent, target);
            }
        }
    }
}
