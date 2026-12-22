using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace Game.ScriptableObjects.EnemyData
{
    [CreateAssetMenu(fileName = "Enemy Data", menuName = "Enemy Data/Basic Enemy")]
    public class BasicEnemyData : ScriptableObject
    {
        public string enemyName;
        public int baseLevel = 1;
        public int maxHP = 100;
    }
}

