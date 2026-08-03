using UnityEngine;

public class SkillEffects : MonoBehaviour
{
    [SerializeField] private BallLauncher ballLauncher;
    [SerializeField] private MonsterSpawner monsterSpawner;

    // 선택한 스킬의 액티브 볼과 패시브 효과를 실제 시스템에 적용하는 함수
    public void Apply(SkillData skill, int previousLevel, int nextLevel)
    {
        if (skill == null)
        {
            return;
        }

        ApplyKnownSkill(skill, previousLevel, nextLevel);
    }

    // 액티브 볼과 주요 패시브처럼 코드로 고정된 스킬 효과를 적용하는 함수
    private void ApplyKnownSkill(SkillData skill, int previousLevel, int nextLevel)
    {
        if (skill.SkillType == SkillType.Active)
        {
            if (ballLauncher != null)
            {
                bool isNewActiveSkill = previousLevel <= 0;
                ballLauncher.SetSkillBall(skill.ActiveBallType, nextLevel, isNewActiveSkill);
            }

            return;
        }

        if (skill.PassiveEffectType == PassiveEffectType.LastMatch)
        {
            if (monsterSpawner != null)
            {
                monsterSpawner.SetLastMatchLevel(nextLevel);
            }

            return;
        }

        if (ballLauncher != null)
        {
            ballLauncher.SetPassive(skill.PassiveEffectType, nextLevel);
        }
    }
}
