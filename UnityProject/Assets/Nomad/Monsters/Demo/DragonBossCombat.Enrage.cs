using Nomad.Combat;
using UnityEngine;

namespace Nomad.Monsters.Demo
{
    public sealed partial class DragonBossCombat
    {
        public void BeginEnrage()
        {
            CancelEffects();
            ClearBackground();
            pendingVolleyHits.Clear();
            parrySignal.Clear();
            pendingSlamCounter = false;
            queuedPattern = null;
            tactics.Stop();
            Pause();
            Phase = DragonPhase.Enraging;
            status.text = "";
            SetMotion(null, 1);
        }

        public void FinishEnrage()
        {
            if (health.IsDead) return;
            BattlePhase = enrage.TargetPhase;
            BackgroundNextAt = Time.time + BackgroundSpacing;
            nextCloseMeteor = Time.time + CloseMeteorInterval;
            nextLava = Time.time + LavaInterval;
            nextCharge = Mathf.Max(nextCharge, Time.time + 5);
            Recover();
        }
    }
}
