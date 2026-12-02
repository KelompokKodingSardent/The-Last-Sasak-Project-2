using UnityEngine;

namespace TheLastSasak.Data
{
    [CreateAssetMenu(fileName = "LVL-", menuName = "The Last Sasak/Data/Level Config")]
    public class LevelConfigSO : ScriptableObject
    {
        public int levelNumber = 1;
        public string id;
        public string levelName;
        public string biomeName;
        [TextArea(2, 3)] public string coreLesson;
        public float baseEnemyHP = 50f;
        public float baseEnemyDamage = 8f;
        public float recommendedPlayerHP = 100f;
        public float recommendedPlayerDEF = 5f;
        public float recommendedPlayerDPS = 15f;
        public float targetNormalTTK = 3.3f;

        public float RecommendedDamageReduction =>
            Combat.CombatCalculator.GetDamageReduction(recommendedPlayerDEF);
    }
}
