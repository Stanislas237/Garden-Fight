using GardenFight.Data;
using UnityEngine;

namespace GardenFight.Configuration
{
    [CreateAssetMenu(menuName = "Garden Fight/Defense", fileName = "defense")]
    public sealed class DefenseDefinitionSO : ScriptableObject
    {
        public DefenseDefinition data = new();
    }
}
