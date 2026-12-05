using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BRATANDRONIKLIB
{
    public sealed class BRATBattleBasicAttackEffects : MonoBehaviour
    {
        [System.Serializable]
        private struct Cue
        {
            public string unitId;
            public BRATViewTestAttack profile;
            public int frameOffset;
        }

        [SerializeField] private Transform battleActors;
        [SerializeField] private Cue[] cues;
        private readonly List<GameObject> effects = new List<GameObject>();

        private void OnEnable()
        {
            SkillExecutor.BasicAttackVideoStarted += OnBasicAttackVideoStarted;
            SkillExecutor.AssassinUltimateHit += OnAssassinUltimateHit;
        }

        private void OnDisable()
        {
            SkillExecutor.BasicAttackVideoStarted -= OnBasicAttackVideoStarted;
            SkillExecutor.AssassinUltimateHit -= OnAssassinUltimateHit;
            StopAllCoroutines();
            foreach (var root in effects)
            {
                if (root == null) continue;
                root.SetActive(false);
                Destroy(root);
            }
            effects.Clear();
        }

        private void OnBasicAttackVideoStarted(RObj unit, UiLoopVideo video)
        {
            if (battleActors == null || unit.main == null || !unit.main.transform.IsChildOf(battleActors) ||
                !video.HasAnimation("attack")) return;

            foreach (var cue in cues)
            {
                if (cue.unitId != unit.dbID || cue.profile == null) continue;
                StartCoroutine(Play(unit, video, cue));
                break;
            }
        }

        private void OnAssassinUltimateHit(RObj attacker, RObj target, int index)
        {
            if (battleActors == null || attacker.main == null || !attacker.main.transform.IsChildOf(battleActors) ||
                target.main == null) return;

            foreach (var cue in cues)
            {
                if (cue.unitId != attacker.dbID || cue.profile == null) continue;
                var root = CreateEffectRoot("Assassin Ultimate FX");
                cue.profile.SpawnBattleImpact(attacker, target, index, root.transform);
                StartCoroutine(Release(root));
                break;
            }
        }

        private IEnumerator Play(RObj unit, UiLoopVideo video, Cue cue)
        {
            var root = CreateEffectRoot("Basic Attack FX - " + unit.dbID);
            yield return cue.profile.PlayBattleAttackEffects(unit, video, cue.frameOffset, root.transform);
            yield return Release(root);
        }

        private GameObject CreateEffectRoot(string name)
        {
            var root = new GameObject(name);
            root.transform.SetParent(battleActors, true);
            effects.Add(root);
            return root;
        }

        private IEnumerator Release(GameObject root)
        {
            yield return new WaitForSecondsRealtime(2.5f);
            effects.Remove(root);
            if (root != null) Destroy(root);
        }
    }
}
