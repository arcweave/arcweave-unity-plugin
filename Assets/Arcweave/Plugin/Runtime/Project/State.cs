using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arcweave.Project
{
    [Serializable]
    internal class State
    {
        [Serializable]
        internal struct VariableState
        {
            public string id;
            public string value;
            public string type;
        };

        [SerializeField] private VariableState[] variables;

        public State() {}

        public State(IEnumerable<Variable> variables)
        {
            SetState(variables);
        }
        
        /// <summary>Builds the state from the values that variables[i] had when values[i] was captured.</summary>
        internal State(IReadOnlyList<Variable> variables, IReadOnlyList<object> values)
        {
            SetState(variables, values);
        }

        public void SetState(IEnumerable<Variable> vars)
        {
            var variableList = new List<Variable>(vars);
            var values = new List<object>(variableList.Count);
            foreach (var variable in variableList)
            {
                values.Add(variable.Value);
            }
            SetState(variableList, values);
        }

        private void SetState(IReadOnlyList<Variable> vars, IReadOnlyList<object> values)
        {
            variables = new VariableState[vars.Count];
            for (int i = 0; i < vars.Count; i++)
            {
                var variable = vars[i];
                var value = values[i];
                variables[i].id = variable.Id;
                try
                {
                    variables[i].value = FormatValue(value);
                }
                catch (Exception e)
                {
                    Debug.Log("Error serializing variable " + variable.Name + ": " + e.Message);
                }
                variables[i].type = GetSavedType(variable, value).FullName;
            }
        }

        ///<summary>
        /// Returns the type LoadVariables must parse the saved text as. It is the type of the value, which can differ from
        /// the variable's declared type, eg. 2.5 in an integer variable. Loading converts it to the declared type if it can.
        ///</summary>
        private static Type GetSavedType(Variable variable, object value)
        {
            return value switch
            {
                string => typeof(string),
                int => typeof(int),
                // LoadVariables has no float type. Game code can set one, eg. SetVariable("n", 2.5f).
                double or float => typeof(double),
                bool => typeof(bool),
                _ => variable.Type,
            };
        }

        ///<summary>Returns the text a variable value is saved as.</summary>
        internal static string FormatValue(object value)
        {
            // "G17" round-trips every double; the default "G" format keeps only 15 digits on Unity's runtimes.
            return value switch
            {
                double d => d.ToString("G17", System.Globalization.CultureInfo.InvariantCulture),
                IFormattable formattable => formattable.ToString(null, System.Globalization.CultureInfo.InvariantCulture),
                _ => value.ToString(),
            };
        }

        public string ToJson()
        {
            return JsonUtility.ToJson(this);
        }

        public static State FromJson(string json)
        {
            var state = JsonUtility.FromJson<State>(json);
            return state;
        }

        public VariableState[] GetVariables()
        {
            return variables;
        }
    }
}
