using System;
using System.Collections.Generic;
using UnityEngine;

namespace BrainSystem.Input.RuleBased
{
    [Serializable]
    public class ThenAction
    {
        public string actionName;
        public List<ActionParameterValue> parameters = new();
    }

    [Serializable]
    public class ActionParameterValue
    {
        public string paramName;
        public string value;
    }
}