using GardenFight.Data;
using UnityEngine;

namespace GardenFight.Configuration
{
    /// <summary>Un nuisible configurable dans l'inspecteur. Généré/mis à jour par l'importateur : ne pas recopier les chiffres à la main (ils seraient écrasés au prochain import).</summary>
    [CreateAssetMenu(menuName = "Garden Fight/Enemy", fileName = "enemy")]
    public sealed class EnemyDefinitionSO : ScriptableObject
    {
        public EnemyDefinition data = new();
    }
}
