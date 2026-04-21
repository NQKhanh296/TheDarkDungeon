using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Assets.Scripts.Buffs
{
    [System.Serializable]
    public class BuffDefinition
    {
        public BuffType type;
        public string displayName;
        [TextArea] public string description;
        public float value;
    }
}
