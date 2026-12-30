namespace ZombieDoomsday.Audio
{
    using System.Collections;
    using UnityEngine;

    /// <summary>Posts a Wwise event after a delay on the audio host (e.g. pump after a shotgun shot).</summary>
    internal sealed class AudioDelayRunner : MonoBehaviour
    {
        public void PostAfter(float delaySeconds, string wwiseEvent, GameObject target)
        {
            PostAfter(delaySeconds, wwiseEvent, target, null, 1f);
        }

        public void PostAfter(float delaySeconds, string wwiseEvent, GameObject target, string rtpcName, float rtpcValue)
        {
            if (target == null || string.IsNullOrEmpty(wwiseEvent))
            {
                return;
            }

            StartCoroutine(PostAfterRoutine(delaySeconds, wwiseEvent, target, rtpcName, rtpcValue));
        }

        private static IEnumerator PostAfterRoutine(
            float delaySeconds, string wwiseEvent, GameObject target, string rtpcName, float rtpcValue)
        {
            if (delaySeconds > 0f)
            {
                yield return new WaitForSeconds(delaySeconds);
            }

            if (target != null && AkSoundEngine.IsInitialized())
            {
                if (!string.IsNullOrEmpty(rtpcName))
                {
                    AkSoundEngine.SetRTPCValue(rtpcName, rtpcValue, target);
                }

                AkSoundEngine.PostEvent(wwiseEvent, target);
            }
        }
    }
}
