using UnityEngine;

namespace Nomad.Monsters.Demo
{
    public sealed class BossGuardChime : MonoBehaviour
    {
        private AudioClip clip;

        public static void Play(Vector3 point)
        {
            var effect = new GameObject("Just guard metallic chime").AddComponent<BossGuardChime>();
            effect.transform.position = point;
            const int rate = 22050;
            var samples = new float[(int)(rate * 0.24f)];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)rate;
                float strike = Mathf.Sin(t * 2 * Mathf.PI * 1046) * 0.5f + Mathf.Sin(t * 2 * Mathf.PI * 1568) * 0.25f;
                samples[i] = strike * Mathf.Exp(-t * 18) * Mathf.Min(1, t * 1500);
            }
            effect.clip = AudioClip.Create("Just guard clear metallic accent", samples.Length, 1, rate, false);
            effect.clip.SetData(samples, 0);
            var sound = effect.gameObject.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            sound.spatialBlend = 0.15f;
            sound.PlayOneShot(effect.clip, 0.35f);
            Destroy(effect.gameObject, 0.4f);
        }

        private void OnDestroy() { if (clip != null) Destroy(clip); }
    }
}
