using System.Collections.Generic;
using UnityEngine;
using TheLastSasak.Items.Modifiers;

namespace TheLastSasak.Items.Definitions
{
    public abstract class EquipmentDefinitionSO : ItemDefinitionSO
    {
        [Header("Stat Modifiers")]
        [SerializeField] protected List<StatModifier> statModifiers = new List<StatModifier>();

        public virtual IReadOnlyList<StatModifier> StatModifiers => statModifiers;

        public virtual IEnumerable<StatModifier> GetScopedModifiers()
        {
            if (statModifiers == null) yield break;

            for (int i = 0; i < statModifiers.Count; i++)
            {
                yield return statModifiers[i].WithSource(ItemId);
            }
        }

        protected void SetStatModifiers(List<StatModifier> modifiers)
        {
            statModifiers = modifiers ?? new List<StatModifier>();
        }
    }
}