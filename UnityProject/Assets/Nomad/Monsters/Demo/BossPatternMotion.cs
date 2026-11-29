using System.Collections.Generic;
using UnityEngine;

namespace Nomad.Monsters.Demo
{
    [DefaultExecutionOrder(370)]
    public sealed class BossPatternMotion : MonoBehaviour
    {
        private DragonBossCombat boss;
        private Transform[] bones;
        private readonly Dictionary<Transform, Quaternion> originals = new();
        private readonly Dictionary<Transform, Quaternion> applied = new();
        private float weight;

        public void Configure(DragonBossCombat owner)
        {
            boss = owner;
            bones = System.Array.FindAll(GetComponentsInChildren<Transform>(), bone => bone.name.Contains("wing_upper") || bone.name == "tail1" || bone.name == "jaw_lower");
        }

        private void Update() => Restore();

        private void Restore()
        {
            foreach (var pair in applied)
                if (pair.Key != null && Quaternion.Angle(pair.Key.localRotation, pair.Value) < 0.05f)
                    pair.Key.localRotation = originals[pair.Key];
            originals.Clear();
            applied.Clear();
        }

        private void LateUpdate()
        {
            if (boss == null) return;
            bool attacking = boss.Phase == DragonPhase.Windup || boss.Phase == DragonPhase.Active;
            if (!boss.Introduced || boss.Phase == DragonPhase.Dead || boss.Phase == DragonPhase.Stunned || boss.EnrageTransitioning) { weight = 0; return; }
            weight = Mathf.MoveTowards(weight, attacking ? 1 : 0, Time.deltaTime * 5);
            if (weight <= 0) return;
            bool release = boss.Phase != DragonPhase.Windup;
            float preparation = Mathf.SmoothStep(0, 1, boss.ActionProgress);
            foreach (Transform bone in bones)
            {
                originals[bone] = bone.localRotation;
                if (bone.name.Contains("wing_upper"))
                {
                    float side = bone.name.EndsWith(".L") ? -1 : 1;
                    float spread = boss.Pattern == DragonPattern.Charge ? -18 : boss.Pattern == DragonPattern.Circle ? (release ? -12 : 24) : 12;
                    if (!release) spread *= preparation;
                    float beat = release ? Mathf.Sin(boss.ActionProgress * Mathf.PI * 2) * 4 : 0;
                    bone.rotation = Quaternion.AngleAxis((spread + beat) * side * weight, transform.forward) * bone.rotation;
                }
                else if (bone.name == "jaw_lower")
                {
                    float open = boss.Pattern == DragonPattern.Breath ? (release ? 18 : Mathf.Lerp(2, 10, preparation)) : release ? 10 : 4 * preparation;
                    bone.rotation = Quaternion.AngleAxis(open * weight, transform.right) * bone.rotation;
                }
                else bone.rotation = Quaternion.AngleAxis(Mathf.Sin(Time.time * 3.2f) * 6 * weight, transform.up) * bone.rotation;
                applied[bone] = bone.localRotation;
            }
        }

        private void OnDisable() { Restore(); weight = 0; }
    }
}
