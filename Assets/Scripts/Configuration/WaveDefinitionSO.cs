using System;
using System.Collections.Generic;
using GardenFight.Core;
using GardenFight.Data;
using UnityEngine;

namespace GardenFight.Configuration
{
    [CreateAssetMenu(menuName = "Garden Fight/Wave", fileName = "wave")]
    public sealed class WaveDefinitionSO : ScriptableObject
    {
        public WaveDefinition data = new();
    }
}
