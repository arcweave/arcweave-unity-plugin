using Arcweave.Interpreter.INodes;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Serialization;

namespace Arcweave.Project
{
    ///<summary>The actual C# arcweave project</summary>
    [System.Serializable]
    public partial class Project : ISerializationCallbackReceiver
    {
        [field: UnityEngine.SerializeField]
        public string name { get; private set; }
        [field: FormerlySerializedAs("<boards>k__BackingField")]
        [field: UnityEngine.SerializeReference]
        public List<Board> Boards { get; private set; }
        [field: UnityEngine.SerializeReference]
        public List<Component> components { get; private set; }
        public List<Component> Components => components;
        ///<summary>Project-level variables only. Use GetAllVariables to include board and component scopes.</summary>
        [field: FormerlySerializedAs("<Variables>k__BackingField")]
        [field: UnityEngine.SerializeReference]
        public List<Variable> GlobalVariables { get; private set; }

        ///<summary>Compatibility alias for GlobalVariables.</summary>
        [System.Obsolete("Use GlobalVariables for globals, or GetAllVariables() for every scope.")]
        public List<Variable> Variables => GlobalVariables;

        [UnityEngine.SerializeField] private string _startingElementId;
        [System.NonSerialized] private Element _startingElement;

        ///<summary>The element the story starts from, or null if the project has none.</summary>
        public Element StartingElement {
            get {
                if ( _startingElement != null || string.IsNullOrEmpty(_startingElementId) ) { return _startingElement; }
                return _startingElement = GetNodeWithID<Element>(_startingElementId);
            }
            set { _startingElementId = value?.Id; _startingElement = value; }
        }

        public Project(string name, Element startingElement, List<Board> boards, List<Component> components, List<Variable> variables) {
            this.name = name;
            this.StartingElement = startingElement;
            this.Boards = boards;
            this.components = components;
            GlobalVariables = variables;
            LinkInputs();
        }

        ///<summary>Sets the Inputs of every element, branch and jumper from the outputs of the elements and branch conditions on the boards.
        /// Inputs are not serialized, so they are linked when the project is made and when it is initialized.
        /// Call it again after changing an element's Outputs or a connection's target from code, so Inputs match them.</summary>
        public void LinkInputs() {
            var inputs = new Dictionary<INode, List<Connection>>();
            var added = new HashSet<Connection>();
            void Add(Connection connection) {
                // Unity deserializes a missing connection as an instance without an id
                if ( connection == null || !connection.isValid || connection.Target == null || !added.Add(connection) ) { return; }
                if ( !inputs.TryGetValue(connection.Target, out var list) ) {
                    inputs[connection.Target] = list = new List<Connection>();
                }
                list.Add(connection);
            }

            if ( Boards == null ) { return; }
            foreach ( var board in Boards ) {
                if ( board?.Nodes == null ) { continue; }
                foreach ( var node in board.Nodes ) {
                    if ( node is Element element && element.Outputs != null ) {
                        foreach ( var output in element.Outputs ) { Add(output); }
                    } else if ( node is Condition condition ) {
                        Add(condition.Output);
                    }
                }
            }

            // Nodes without inputs get an empty list, so they are not linked again each time their Inputs are read
            foreach ( var board in Boards ) {
                if ( board?.Nodes == null ) { continue; }
                foreach ( var node in board.Nodes ) {
                    if ( node != null && !inputs.ContainsKey(node) ) { SetInputs(node, new List<Connection>()); }
                }
            }
            foreach ( var pair in inputs ) {
                SetInputs(pair.Key, pair.Value);
            }
        }

        static void SetInputs(INode node, List<Connection> inputs) {
            if ( node is Element element ) { element.SetInputs(inputs); }
            else if ( node is Branch branch ) { branch.SetInputs(inputs); }
            else if ( node is Jumper jumper ) { jumper.SetInputs(inputs); }
        }

        ///----------------------------------------------------------------------------------------------

        ///<summary>Should be called once before using the project.</summary>
        public void Initialize() {
            ResetVariablesToDefaultValues();
            ResetVisits();
            LinkInputs();

            foreach ( var board in Boards ) {
                board.InitializeInProject(this);
                foreach ( var node in board.Nodes ) {
                    node.InitializeInProject(this);
                }
            }

            foreach (var component in components)
            {
                component.InitializeInProject(this);
            }
        }

        ///----------------------------------------------------------------------------------------------



        ///----------------------------------------------------------------------------------------------

        ///<summary>Enumerates the image covers that use an Arcweave asset, of elements, their components and project components.</summary>
        internal IEnumerable<Cover> GetAssetCovers() {
            var elements = Boards.SelectMany(board => board.Nodes.OfType<Element>()).ToList();
            return elements.Select(element => element.cover)
                .Concat(elements.SelectMany(element => element.Components ?? new List<Component>()).Select(component => component.cover))
                .Concat((Components ?? new List<Component>()).Select(component => component.cover))
                .Where(cover => cover != null && cover.type == Cover.Type.Image && !string.IsNullOrEmpty(cover.assetId) && !string.IsNullOrEmpty(cover.filePath));
        }

        ///<summary>Enumerates the audio assets of elements that use an Arcweave asset.</summary>
        internal IEnumerable<AudioAsset> GetAssetAudio() {
            return Boards.SelectMany(board => board.Nodes.OfType<Element>())
                .SelectMany(element => element.AudioAssets ?? new AudioAsset[0])
                .Where(audioAsset => audioAsset != null && !string.IsNullOrEmpty(audioAsset.asset) && !string.IsNullOrEmpty(audioAsset.name));
        }

        ///----------------------------------------------------------------------------------------------

        ///<summary>Returns the Board with id.</summary>
        public Board BoardWithID(string id) => Boards.FirstOrDefault(x => x.Id == id);
        ///<summary>Returns the Board with name.</summary>
        public Board BoardWithName(string name) => Boards.FirstOrDefault(x => x.Name == name);
        ///<summary>Returns the Element with id.</summary>
        public Element ElementWithId(string id) => GetNodeWithID<Element>(id);

        ///<summary>Returns the INode of type T with id.</summary>
        public T GetNodeWithID<T>(string id) where T : INode {
            T result = default(T);
            foreach ( var board in Boards ) {
                result = board.NodeWithID<T>(id);
                if ( result != null ) { return result; }
            }
            return result;
        }

        ///----------------------------------------------------------------------------------------------

        ///<summary>Returns a variable by name. Provide a board or component CustomId in <paramref name="scope"/> to search scoped variables; otherwise only global variables are searched.</summary>
        public Variable GetVariable(string name, string scope = null)
        {
            if (scope == null)
            {
                return GlobalVariables.FirstOrDefault(variable => variable.Name == name);
            }
            var container = Boards.Cast<IHasVariables>()
                .Concat(Components)
                .FirstOrDefault(candidate => candidate.CustomId == scope);
            return container?.Variables.FirstOrDefault(variable => variable.Name == name);
        }

        ///<summary>Enumerates every global, board-scoped, and component-scoped variable.</summary>
        public IEnumerable<Variable> GetAllVariables()
        {
            EnsureVariableIndex(compareVariables: true);
            return allVariablesReadOnly;
        }

        /// <summary>
        /// Sets the value of a global variable by its name.
        /// </summary>
        /// <param name="name">The name of the variable to set (e.g., "health").</param>
        /// <param name="value">The new value to assign to the variable.</param>
        /// <returns>True if the variable was found and updated successfully; otherwise, false.</returns>
        public bool SetVariable(string name, object value) 
        {
            var variable = GetVariable(name);
            if (variable == null)
            {
                Debug.LogError($"Global variable with name '{name}' not found.");
                return false;
            }
            variable.Value = variable.ToDeclaredType(value);
            return true;
        }

        /// <summary>
        /// Sets the value of a board- or component-scoped variable by its name and owner CustomId.
        /// </summary>
        /// <param name="name">The variable name inside the owner scope.</param>
        /// <param name="scope">The board or component CustomId used as the variable scope.</param>
        /// <param name="value">The new value to assign to the variable.</param>
        /// <returns>True if the scoped variable was found and updated successfully; otherwise, false.</returns>
        public bool SetVariable(string name, string scope, object value)
        {
            var variable = GetVariable(name, scope);
            if (variable == null)
            {
                Debug.LogError($"Variable with name '{name}' in scope '{scope}' not found.");
                return false;
            }

            variable.Value = variable.ToDeclaredType(value);
            return true;
        }

        ///----------------------------------------------------------------------------------------------

        /// <summary>
        /// Sets the value of a variable by Arcweave variable id.
        /// This is used internally when Arcscript applies state changes and when saved state is restored.
        /// The value is converted to the variable's declared type, eg. 5 to 5.0 for a float variable.
        /// </summary>
        public bool SetVariableById(string id, object value)
        {
            var variable = FindVariableById(id);

            if (variable == null)
            {
                Debug.LogError($"Variable with ID '{id}' not found.");
                return false;
            }
            variable.Value = variable.ToDeclaredType(value);
            return true;
        }

#region Variable index
        // Every variable of the project, in GetAllVariables order, and the same variables by id.
        // Built on first use and rebuilt when it no longer matches the variable lists, so variables added,
        // removed or renamed later, eg. with GlobalVariables.Add or AddVariable, are found too.
        // Not covered, as it is unlikely: after a variable is replaced in its list without the list changing size,
        // SetVariableById still finds the old variable by its id until the next GetAllVariables() call.
        [System.NonSerialized] private List<Variable> allVariables;
        [System.NonSerialized] private IReadOnlyList<Variable> allVariablesReadOnly;
        [System.NonSerialized] private Dictionary<string, Variable> variablesById;
        // The variable lists the index was built from, with their sizes then, to tell when it is out of date.
        [System.NonSerialized] private List<List<Variable>> indexedLists;
        [System.NonSerialized] private List<int> indexedCounts;

        ///<summary>Returns the variable with the Arcweave id, or null.</summary>
        private Variable FindVariableById(string id)
        {
            if (id == null)
            {
                return null;
            }

            // Only the lists and their sizes are compared here: O(boards + components) per lookup instead of O(V).
            var rebuilt = EnsureVariableIndex(compareVariables: false);
            // A variable renamed through its Id setter is still stored under its old id.
            if (variablesById.TryGetValue(id, out var variable) && variable.Id == id)
            {
                return variable;
            }
            if (rebuilt)
            {
                return null;
            }

            // A variable may have been renamed, or added in place of another, without any list changing size.
            RebuildVariableIndex();
            return variablesById.TryGetValue(id, out variable) ? variable : null;
        }

        ///<summary>Rebuilds the index if it no longer matches the variable lists, and returns true if it did.</summary>
        ///<param name="compareVariables">Also compare every variable, not only the lists and their sizes.</param>
        private bool EnsureVariableIndex(bool compareVariables)
        {
            if (IsVariableIndexCurrent(compareVariables))
            {
                return false;
            }
            RebuildVariableIndex();
            return true;
        }

        private bool IsVariableIndexCurrent(bool compareVariables)
        {
            if (variablesById == null)
            {
                return false;
            }
            var listPosition = 0;
            var variablePosition = 0;
            if (!MatchesIndexedList(GlobalVariables, compareVariables, ref listPosition, ref variablePosition))
            {
                return false;
            }
            if (Boards != null)
            {
                foreach (var board in Boards)
                {
                    if (!MatchesIndexedList(board?.Variables, compareVariables, ref listPosition, ref variablePosition))
                    {
                        return false;
                    }
                }
            }
            if (Components != null)
            {
                foreach (var component in Components)
                {
                    if (!MatchesIndexedList(component?.Variables, compareVariables, ref listPosition, ref variablePosition))
                    {
                        return false;
                    }
                }
            }
            return listPosition == indexedLists.Count;
        }

        ///<summary>
        /// Checks whether a variable list is still the one stored in the index at the same position, with the same size.
        ///</summary>
        ///<param name="list">The variable list to check.</param>
        ///<param name="compareVariables">Also compare the list's variables with the indexed ones.</param>
        ///<param name="listPosition">Position of the list among the indexed lists; moved to the next list.</param>
        ///<param name="variablePosition">Position of the list's first variable in allVariables; moved past the list.</param>
        private bool MatchesIndexedList(List<Variable> list, bool compareVariables, ref int listPosition, ref int variablePosition)
        {
            var count = list?.Count ?? 0;
            if (listPosition >= indexedLists.Count || indexedLists[listPosition] != list || indexedCounts[listPosition] != count)
            {
                return false;
            }
            if (compareVariables && !MatchesIndexedVariables(list, variablePosition))
            {
                return false;
            }
            listPosition++;
            variablePosition += count;
            return true;
        }

        private bool MatchesIndexedVariables(List<Variable> list, int firstPosition)
        {
            if (list == null)
            {
                return true;
            }
            for (var i = 0; i < list.Count; i++)
            {
                if (allVariables[firstPosition + i] != list[i])
                {
                    return false;
                }
            }
            return true;
        }

        private void RebuildVariableIndex()
        {
            // New instances instead of Clear(), so a caller still enumerating the old list is not broken.
            allVariables = new List<Variable>();
            allVariablesReadOnly = allVariables.AsReadOnly();
            variablesById = new Dictionary<string, Variable>();
            indexedLists = new List<List<Variable>>();
            indexedCounts = new List<int>();

            IndexVariableList(GlobalVariables);
            if (Boards != null)
            {
                foreach (var board in Boards)
                {
                    IndexVariableList(board?.Variables);
                }
            }
            if (Components != null)
            {
                foreach (var component in Components)
                {
                    IndexVariableList(component?.Variables);
                }
            }
        }

        private void IndexVariableList(List<Variable> list)
        {
            indexedLists.Add(list);
            indexedCounts.Add(list?.Count ?? 0);
            if (list == null)
            {
                return;
            }
            foreach (var variable in list)
            {
                allVariables.Add(variable);
                // The first variable with an id wins, as the previous linear search did.
                if (variable?.Id != null)
                {
                    variablesById.TryAdd(variable.Id, variable);
                }
            }
        }

        private void InvalidateVariableIndex()
        {
            variablesById = null;
        }

        // Unity can deserialize into this instance and fill the same lists with new Variable instances.
        void ISerializationCallbackReceiver.OnBeforeSerialize() { }
        void ISerializationCallbackReceiver.OnAfterDeserialize() => InvalidateVariableIndex();
#endregion Variable index

        ///----------------------------------------------------------------------------------------------

        ///<summary>Reset all global, board-scoped, and component-scoped variables to their default values.</summary>
        public void ResetVariablesToDefaultValues()
        {
            foreach (var variable in GetAllVariables())
            {
                variable.ResetToDefaultValue();
            }
        }

        ///<summary>Returns a string containing the saved state of all global and scoped variables.</summary>
        public string SaveVariables()
        {
            var state = new State(GetAllVariables());
            return state.ToJson();
        }

        ///<summary>Loads a previously saved string made with SaveVariables.</summary>
        public void LoadVariables(string save)
        {
            State.VariableState[] variableStates = State.FromJson(save).GetVariables();
            foreach (var variableState in variableStates)
            {
                var type = System.Type.GetType(variableState.type);
                object value = null;
                if (type == typeof(string)) { value = variableState.value; }
                if ( type == typeof(int) ) { value = int.Parse(variableState.value, System.Globalization.CultureInfo.InvariantCulture); }
                if ( type == typeof(double) ) { value = double.Parse(variableState.value, System.Globalization.CultureInfo.InvariantCulture); }
                if ( type == typeof(bool) ) { value = bool.Parse(variableState.value); }

                SetVariableById(variableState.id, value);
            }
        }


#region Visits
        ///<summary>Returns the number of visits of an element with id.</summary>
        public int Visits(string id) { return ElementWithId(id).Visits; }

        ///<summary>Reset the number of visits to 0 for all elements.</summary>
        public void ResetVisits()
        {
            if (Boards == null)
            {
                Debug.LogWarning("Boards list is null. Cannot reset visits.");
                return;
            }

            foreach (var board in Boards)
            {
                foreach (var element in board.Nodes.OfType<Element>())
                {
                    element.Visits = 0;
                }
            }
        }

        public string SaveVisits()
        {
            var visitDictionary = new Dictionary<string, int>();
            CollectVisits(visitDictionary);

            ArcweaveVisitsState visitsState = new ArcweaveVisitsState(visitDictionary);
            return visitsState.ToJson();
        }

        ///<summary>Adds the visit count of every visited element (count above 0) to the dictionary.</summary>
        private void CollectVisits(Dictionary<string, int> visitDictionary)
        {
            foreach (var board in Boards)
            {
                foreach (var element in board.Nodes.OfType<Element>())
                {
                    if (element.Visits > 0 && element.Id != null)
                    {
                        visitDictionary[element.Id] = element.Visits;
                    }
                }
            }
        }

        public void LoadVisits(string visitsSave)
        {
            // Clear all visits first, even when the snapshot is empty: elements with 0 visits are not
            // saved, so any count made after the checkpoint must not survive the load.
            ResetVisits();

            ArcweaveVisitsState visits = ArcweaveVisitsState.FromJson(visitsSave);
            ArcweaveVisitsState.VisitsState[] visitStates = visits?.GetVisits();

            if (visitStates == null || visitStates.Length == 0)
            {
                if (Debug.isDebugBuild)
                {
                    Debug.Log("[Project] No visit data to restore");
                }
                return;
            }

            if (Debug.isDebugBuild)
            {
                Debug.Log($"[Project] Loading {visitStates.Length} visit counts");
            }

            foreach (var visitState in visitStates)
            {
                var element = ElementWithId(visitState.elementId);
                if (element != null)
                {
                    element.Visits = visitState.nVisit;
                }
                else
                {
                    Debug.LogWarning($"[Project] Could not find element with ID '{visitState.elementId}' to restore visits");
                }
            }
        }
#endregion Visits

#region Snapshots

        ///<summary>
        /// Captures the current variable values and visit counts into the snapshot.
        /// The snapshot is cleared first, so the same instance can be reused. Turn it into save strings with
        /// SaveVariables(snapshot) and SaveVisits(snapshot) only when a save is actually made.
        ///</summary>
        public void CaptureState(StateSnapshot snapshot)
        {
            snapshot.Clear();
            foreach (var variable in GetAllVariables())
            {
                // Variable values are strings, ints, doubles or bools, which never change in place,
                // so keeping the reference is enough.
                snapshot.variables.Add(variable);
                snapshot.values.Add(variable.Value);
            }
            CollectVisits(snapshot.visits);
            snapshot.project = this;
        }

        ///<summary>
        /// Puts back the variable values and visit counts captured in the snapshot, by direct assignment and
        /// without serializing them. Elements that had no visits when the snapshot was captured go back to 0.
        ///</summary>
        internal void RestoreState(StateSnapshot snapshot)
        {
            EnsureSnapshotOfThisProject(snapshot);
            for (var i = 0; i < snapshot.variables.Count; i++)
            {
                snapshot.variables[i].Value = snapshot.values[i];
            }
            RestoreVisits(snapshot.visits);
        }

        private void RestoreVisits(Dictionary<string, int> visits)
        {
            if (Boards == null)
            {
                return;
            }
            foreach (var board in Boards)
            {
                foreach (var element in board.Nodes.OfType<Element>())
                {
                    var count = 0;
                    if (element.Id != null)
                    {
                        visits.TryGetValue(element.Id, out count);
                    }
                    element.Visits = count;
                }
            }
        }

        ///<summary>Same as SaveVariables(), but with the values held by a snapshot captured from this project.</summary>
        public string SaveVariables(StateSnapshot snapshot)
        {
            EnsureSnapshotOfThisProject(snapshot);
            return new State(snapshot.variables, snapshot.values).ToJson();
        }

        ///<summary>Same as SaveVisits(), but with the visit counts held by a snapshot captured from this project.</summary>
        public string SaveVisits(StateSnapshot snapshot)
        {
            EnsureSnapshotOfThisProject(snapshot);
            return new ArcweaveVisitsState(snapshot.visits).ToJson();
        }

        private void EnsureSnapshotOfThisProject(StateSnapshot snapshot)
        {
            if (snapshot == null || snapshot.project != this)
            {
                throw new System.ArgumentException("The snapshot was not captured from this project.", nameof(snapshot));
            }
        }
#endregion Snapshots

    }// end of class

}// end of namespace
