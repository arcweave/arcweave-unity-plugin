using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Arcweave.FullSerializer;
using Arcweave.Interpreter.INodes;
using UnityEngine;

namespace Arcweave.Project
{
    //Responsible for making the C# project from json (either directly or via web API)
    public class ProjectMaker
    {
        const string SUB_PROJECT_JSON_KEY = "project";
        const string ARCSCRIPT_CODE_JSON_KEY = "ArcscriptImplementations";

        private fsData jarcscript;
        private fsData jproject;
        private fsData jboards;
        private fsData jelements;
        private fsData jbranches;
        private fsData jjumpers;
        private fsData jconditions;
        private fsData jconnections;
        private fsData jcomponents;
        private fsData jattributes;
        private fsData jvariables;
        private fsData jnotes;

        private Dictionary<string, Board> boards;
        private Dictionary<string, INode> nodes;
        private Dictionary<string, Connection> connections;
        private Dictionary<string, Component> components;
        private Dictionary<string, Attribute> attributes;
        private Dictionary<string, Variable> variables;
        private Dictionary<string, Note> notes;
        private readonly HashSet<string> reportedMissing = new HashSet<string>();
        private readonly HashSet<string> missingMediaAssetIds = new HashSet<string>();
        private bool hasMissingMediaOwners;

        public ProjectMaker(string json, ArcweaveProjectAsset projectAsset)
        {
            this.jproject = fsJsonParser.Parse(json);
            if (this.jproject == null || !this.jproject.IsDictionary)
            {
                throw new InvalidDataException("Invalid Arcweave project JSON: root value must be an object.");
            }

            if (this.jproject.AsDictionary.TryGetValue(SUB_PROJECT_JSON_KEY, out var project))
            {
                if (project == null || !project.IsDictionary)
                {
                    throw new InvalidDataException("Invalid Arcweave project JSON: 'project' must be an object.");
                }
                this.jproject = project;
            }

            var boardsData = GetProp(this.jproject, "boards");
            if (boardsData == null || !boardsData.IsDictionary)
            {
                throw new InvalidDataException("Invalid Arcweave project JSON: missing 'boards' object.");
            }

            this.jboards = boardsData;
            this.jelements = GetCollection("elements"); //inode
            this.jbranches = GetCollection("branches"); //inode
            this.jjumpers = GetCollection("jumpers"); //inode
            this.jconditions = GetCollection("conditions"); //inode
            this.jconnections = GetCollection("connections");
            this.jcomponents = GetCollection("components");
            this.jattributes = GetCollection("attributes");
            this.jvariables = GetCollection("variables");
            this.jnotes = GetCollection("notes");

            this.boards = new Dictionary<string, Board>();
            this.nodes = new Dictionary<string, INode>();
            this.connections = new Dictionary<string, Connection>();
            this.components = new Dictionary<string, Component>();
            this.attributes = new Dictionary<string, Attribute>();
            this.variables = new Dictionary<string, Variable>();
            this.notes = new Dictionary<string, Note>();
        }

        public Project MakeProject()
        {
            var name = GetString(GetProp(jproject, "name"));
            var projBoards = new List<Board>();
            var projComponents = new List<Component>();
            var projVariables = new List<Variable>();
            foreach (var key in jboards.AsDictionary.Keys)
            {
                var board = TryMakeBoard(key);
                if (board != null)
                {
                    projBoards.Add(board); //null = folder or missing
                }
            }
            var startElement = FindStartingElement(projBoards);

            // Only nodes on an imported board are initialized, so the story must not lead anywhere else.
            var boardNodes = new HashSet<INode>(projBoards.SelectMany(board => board.Nodes));
            DetachTargetsOutsideBoards(boardNodes);

            foreach (var key in jcomponents.AsDictionary.Keys)
            {
                var component = TryMakeComponent(key);
                if (component != null)
                {
                    projComponents.Add(component); //null = folder or missing
                }
            }
            foreach (var key in jvariables.AsDictionary.Keys)
            {
                var variable = TryMakeVariable(key);
                if (variable != null && variable.Parent == null)
                {
                    projVariables.Add(variable); //null = folder, missing or a scoped variable
                }
            }
            MakeAttributeVariables();
            var result = new Project(name, startElement, projBoards, projComponents, projVariables);
            if (missingMediaAssetIds.Count > 0)
            {
                result.MissingMediaAssetIds = new HashSet<string>(missingMediaAssetIds);
            }
            if (hasMissingMediaOwners)
            {
                result.HasMissingMediaOwners = true;
            }
            return result;
        }

        // Connections and jumpers can lead to nodes that exist but are not on an imported board, eg. when an export leaves out some boards.
        private void DetachTargetsOutsideBoards(HashSet<INode> boardNodes)
        {
            // Traverse connections reachable from imported boards rather than trusting connection.Source.
            var checkedConnections = new HashSet<Connection>();
            foreach (var element in boardNodes.OfType<Element>())
            {
                foreach (var connection in element.Outputs)
                {
                    ValidateBoardConnection(connection, boardNodes, checkedConnections);
                }
            }
            foreach (var condition in boardNodes.OfType<Condition>())
            {
                ValidateBoardConnection(condition.Output, boardNodes, checkedConnections);
            }
            foreach (var jumper in boardNodes.OfType<Jumper>())
            {
                if (jumper.Target != null && !boardNodes.Contains(jumper.Target))
                {
                    Debug.LogWarning($"Arcweave import: jumper '{jumper.Id}' leads to '{jumper.Target.Id}', which is not on any imported board, so it leads nowhere.");
                    jumper.Set(jumper.Id, jumper.Pos, null);
                }
            }
        }

        private void ValidateBoardConnection(Connection connection, HashSet<INode> boardNodes, HashSet<Connection> checkedConnections)
        {
            if (connection == null || !checkedConnections.Add(connection))
            {
                return;
            }

            var source = connection.Source;
            if (source != null && !boardNodes.Contains(source))
            {
                // An off-board source is never initialized, so clear it so Connection.Project can fall back to Target.
                source = null;
                connection.Set(connection.RawLabel, null, connection.Target);
            }

            if (connection.Target == null)
            {
                Debug.LogWarning($"Arcweave import: connection '{connection.Id}' has no target, so it leads nowhere.");
            }
            else if (!boardNodes.Contains(connection.Target))
            {
                Debug.LogWarning($"Arcweave import: connection '{connection.Id}' leads to '{connection.Target.Id}', which is not on any imported board, so it leads nowhere.");
                connection.Set(connection.RawLabel, source, null);
            }
        }

        //A project can have no starting element, or one that was deleted. Its StartingElement is null then, instead of failing the import.
        //It is looked up on the imported boards, since only their nodes are initialized, eg. an export of some boards can leave out the starting element's board.
        Element FindStartingElement(List<Board> projBoards)
        {
            var id = GetString(GetProp(jproject, "startingElement"));
            if (string.IsNullOrEmpty(id))
            {
                Debug.LogWarning("Arcweave import: the project has no starting element. Set one in Arcweave to play it.");
                return null;
            }
            if (!jelements.AsDictionary.TryGetValue(id, out var jelement) || jelement == null || !jelement.IsDictionary)
            {
                Debug.LogWarning($"Arcweave import: the project's starting element '{id}' was not found in the project. Set one in Arcweave to play it.");
                return null;
            }
            var element = projBoards.Select(board => board.ElementWithID(id)).FirstOrDefault(found => found != null);
            if (element == null)
            {
                Debug.LogWarning($"Arcweave import: the project's starting element '{id}' is not on any imported board. Set one in Arcweave to play it.");
            }
            return element;
        }

        ///----------------------------------------------------------------------------------------------

        //...
        Board TryMakeBoard(string id)
        {
            if (!Exists(jboards, id, "board"))
            {
                return null;
            }
            if (IsFolder(jboards, id))
            {
                return null;
            }

            var name = GetString(GetProp(jboards, id, "name"));
            var boardNodes = new List<INode>();
            foreach (var key in GetList(jboards, id, "elements"))
            {
                AddIfNotNull(boardNodes, TryMakeElement(GetId(key)));
            }
            foreach (var key in GetList(jboards, id, "branches"))
            {
                AddIfNotNull(boardNodes, TryMakeBranch(GetId(key)));
            }
            foreach (var key in GetList(jboards, id, "jumpers"))
            {
                AddIfNotNull(boardNodes, TryMakeJumper(GetId(key)));
            }

            foreach (var branch in boardNodes.OfType<Branch>().ToArray())
            {
                foreach (var condition in branch.Conditions)
                {
                    boardNodes.Add(condition);
                }
            }

            var boardNotes = new List<Note>();
            foreach (var key in GetList(jboards, id, "notes"))
            {
                AddIfNotNull(boardNotes, TryMakeNote(GetId(key)));
            }

            var boardAttributes = new List<Attribute>();
            foreach (var attributeid in GetList(jboards, id, "attributes"))
            {
                AddIfNotNull(boardAttributes, TryMakeAttribute(GetId(attributeid)));
            }

            var customId = GetString(GetProp(jboards, id, "customId"));
            var board = boards[id] = new Board(id, name, customId, boardNodes, boardNotes);
            foreach (var attribute in boardAttributes)
            {
                board.AddAttribute(attribute);
            }
            return board;
        }

        //..
        Note TryMakeNote(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }
            if (!notes.TryGetValue(id, out var note))
            {
                if (!Exists(jnotes, id, "note"))
                {
                    return null;
                }
                notes[id] = note = new Note();
                var pos = GetPos(GetProp(jnotes, id, "x"), GetProp(jnotes, id, "y"));
                var content = GetString(GetProp(jnotes, id, "content"));
                var theme = GetString(GetProp(jnotes, id, "theme"));
                note.Set(id, pos, content, theme);
            }
            return note;
        }

        //...
        Element TryMakeElement(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }
            if (TryGetCachedNode<Element>(id, "element", out var cached))
            {
                return cached;
            }
            if (!Exists(jelements, id, "element"))
            {
                return null;
            }

            var element = new Element();
            nodes[id] = element;
            var pos = GetPos(GetProp(jelements, id, "x"), GetProp(jelements, id, "y"));
            var title = GetString(GetProp(jelements, id, "title"));
            var content = GetString(GetProp(jelements, id, "content"));
            var theme = GetString(GetProp(jelements, id, "theme"));
            var outputs = new List<Connection>();
            foreach (var connectionid in GetList(jelements, id, "outputs"))
            {
                AddIfNotNull(outputs, TryMakeConnection(GetId(connectionid)));
            }

            var components = new List<Component>();
            foreach (var componentid in GetList(jelements, id, "components"))
            {
                AddIfNotNull(components, TryMakeComponent(GetId(componentid))); //null = folder or missing
            }

            var attributes = new List<Attribute>();
            foreach (var attributeid in GetList(jelements, id, "attributes"))
            {
                AddIfNotNull(attributes, TryMakeAttribute(GetId(attributeid)));
            }

            var cover = MakeCover(jelements, id);
            AudioAsset[] audioAssets = MakeAudioAssets(jelements, id);

            element.Set(id, pos, outputs, title, content, components, attributes, cover, theme, audioAssets);
            return element;
        }

        //...
        Jumper TryMakeJumper(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }
            if (TryGetCachedNode<Jumper>(id, "jumper", out var cached))
            {
                return cached;
            }
            if (!Exists(jjumpers, id, "jumper"))
            {
                return null;
            }

            var jumper = new Jumper();
            nodes[id] = jumper;
            var pos = GetPos(GetProp(jjumpers, id, "x"), GetProp(jjumpers, id, "y"));
            var elementId = GetString(GetProp(jjumpers, id, "elementId"));
            var target = TryMakeElement(elementId);
            jumper.Set(id, pos, target);
            return jumper;
        }

        //...
        Branch TryMakeBranch(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }
            if (TryGetCachedNode<Branch>(id, "branch", out var cached))
            {
                return cached;
            }
            if (!Exists(jbranches, id, "branch"))
            {
                return null;
            }

            var branch = new Branch();
            nodes[id] = branch;
            var pos = GetPos(GetProp(jbranches, id, "x"), GetProp(jbranches, id, "y"));
            var conditions = new List<Condition>();
            var ifConditionid = GetString(GetProp(jbranches, id, "conditions.ifCondition"));
            if (string.IsNullOrEmpty(ifConditionid))
            {
                Debug.LogWarning($"Arcweave import: branch '{id}' has no if condition.");
            }
            AddIfNotNull(conditions, TryMakeCondition(ifConditionid));

            foreach (var elseIfid in GetList(jbranches, id, "conditions.elseIfConditions"))
            {
                AddIfNotNull(conditions, TryMakeCondition(GetId(elseIfid)));
            }

            var elseid = GetString(GetProp(jbranches, id, "conditions.elseCondition"));
            AddIfNotNull(conditions, TryMakeCondition(elseid));
            var theme = GetString(GetProp(jbranches, id, "theme"));
            branch.Set(id, pos, conditions, theme);
            return branch;
        }

        //...
        Condition TryMakeCondition(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }
            if (TryGetCachedNode<Condition>(id, "condition", out var cached))
            {
                return cached;
            }
            if (!Exists(jconditions, id, "condition"))
            {
                return null;
            }

            var condition = new Condition();
            nodes[id] = condition;
            var outputid = GetString(GetProp(jconditions, id, "output"));
            var script = GetString(GetProp(jconditions, id, "script"));
            var output = TryMakeConnection(outputid);
            condition.Set(id, output, script);
            return condition;
        }

        //...
        Connection TryMakeConnection(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }
            if (!connections.TryGetValue(id, out var connection))
            {
                if (!Exists(jconnections, id, "connection"))
                {
                    return null;
                }
                connections[id] = connection = new Connection(id);
                var label = GetString(GetProp(jconnections, id, "label"));
                var sourceid = GetString(GetProp(jconnections, id, "sourceid"));
                var targetid = GetString(GetProp(jconnections, id, "targetid"));
                var sourceType = GetString(GetProp(jconnections, id, "sourceType"));
                var targetType = GetString(GetProp(jconnections, id, "targetType"));
                var source = TryMakeNodeByType(sourceType, sourceid);
                var target = TryMakeNodeByType(targetType, targetid);
                connection.Set(label, source, target);
            }
            return connection;
        }

        private INode TryMakeNodeByType(string nodeType, string id)
        {
            switch (nodeType)
            {
                case "elements":
                    return TryMakeElement(id);
                case "branches":
                    return TryMakeBranch(id);
                case "jumpers":
                    return TryMakeJumper(id);
                case "conditions":
                    return TryMakeCondition(id);
                default:
                    return null;
            }
        }

        //...
        Component TryMakeComponent(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }
            if (!components.TryGetValue(id, out var component))
            {
                if (!Exists(jcomponents, id, "component"))
                {
                    return null;
                }
                if (IsFolder(jcomponents, id))
                {
                    return null;
                }

                components[id] = component = new Component();
                var name = GetString(GetProp(jcomponents, id, "name"));
                var customId = GetString(GetProp(jcomponents, id, "customId"));
                var attributes = new List<Attribute>();
                foreach (var attributeid in GetList(jcomponents, id, "attributes"))
                {
                    AddIfNotNull(attributes, TryMakeAttribute(GetId(attributeid)));
                }
                var cover = MakeCover(jcomponents, id);
                component.Set(id, customId, name, attributes, cover);
            }
            return component;
        }

        //...
        Attribute TryMakeAttribute(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }
            if (!attributes.TryGetValue(id, out var attribute))
            {
                if (!Exists(jattributes, id, "attribute"))
                {
                    return null;
                }
                attributes[id] = attribute = new Attribute();
                var name = GetString(GetProp(jattributes, id, "name"));
                var customId = GetString(GetProp(jattributes, id, "customId"));
                var containerType = ParseContainerType(GetString(GetProp(jattributes, id, "cType")));
                var containerId = GetString(GetProp(jattributes, id, "cId"));
                ResolveAttributeValue(id, name, out var type, out var data);
                attribute.Set(id, customId, name, type, data, containerType, containerId);
            }
            return attribute;
        }

        private static IAttribute.ContainerType ParseContainerType(string containerType)
        {
            switch (containerType)
            {
                case "elements":
                    return IAttribute.ContainerType.Element;
                case "components":
                    return IAttribute.ContainerType.Component;
                case "boards":
                    return IAttribute.ContainerType.Board;
                default:
                    return IAttribute.ContainerType.Undefined;
            }
        }

        private void ResolveAttributeValue(string id, string name, out IAttribute.DataType type, out object data)
        {
            type = IAttribute.DataType.Undefined;
            data = null;

            var jtype = GetString(GetProp(jattributes, id, "value.type"));
            var jdata = GetProp(jattributes, id, "value.data");
            switch (jtype)
            {
                case "string":
                    var isPlain = GetBool(GetProp(jattributes, id, "value.plain"), false, $"plain flag of attribute '{name ?? id}'");
                    type = isPlain ? IAttribute.DataType.StringPlainText : IAttribute.DataType.StringRichText;
                    data = GetString(jdata) ?? (isPlain ? string.Empty : null);
                    break;
                case "component-list":
                    type = IAttribute.DataType.ComponentList;
                    var componentList = new List<Component>();
                    foreach (var componentid in GetList(jattributes, id, "value.data"))
                    {
                        AddIfNotNull(componentList, TryMakeComponent(GetId(componentid))); //null = folder or missing
                    }
                    data = componentList;
                    break;
                case "boolean":
                    type = IAttribute.DataType.Boolean;
                    data = ResolveScalarAttributeValue(name ?? id, jdata, false, (d, desc) => GetBool(d, false, desc));
                    break;
                case "integer":
                    type = IAttribute.DataType.Integer;
                    data = ResolveScalarAttributeValue(name ?? id, jdata, 0, (d, desc) => GetInt(d, 0, desc));
                    break;
                case "float":
                    type = IAttribute.DataType.Float;
                    data = ResolveScalarAttributeValue(name ?? id, jdata, 0d, (d, desc) => GetDouble(d, 0d, desc));
                    break;
            }
        }

        private static T ResolveScalarAttributeValue<T>(string label, fsData jdata, T defaultValue, System.Func<fsData, string, T> reader)
        {
            if (jdata == null)
            {
                Debug.LogWarning($"Arcweave import: attribute '{label}' has no value, so it uses the default value of its type.");
                return defaultValue;
            }
            return reader(jdata, $"value of attribute '{label}'");
        }

        //...
        Variable TryMakeVariable(string id)
        {
            if (!Exists(jvariables, id, "variable"))
            {
                return null;
            }
            if (IsFolder(jvariables, id))
            {
                return null;
            }
            if (variables.TryGetValue(id, out var existingVariable))
            {
                return existingVariable;
            }

            var name = GetString(GetProp(jvariables, id, "name"));
            var type = GetString(GetProp(jvariables, id, "type"));
            var jvalue = GetProp(jvariables, id, "value");
            var cType = GetString(GetProp(jvariables, id, "cType"));

            if (!TryResolveVariableValue(id, name, type, jvalue, out var value))
            {
                return null;
            }

            if (cType == "boards")
            {
                return TryMakeScopedVariable(id, name, value, boards, "board");
            }
            if (cType == "components")
            {
                return TryMakeScopedVariable(id, name, value, components, "component");
            }
            return variables[id] = new Variable(id, name, value);
        }

        private Variable TryMakeScopedVariable<T>(string id, string name, object value, Dictionary<string, T> containers, string containerKind) where T : IHasVariables
        {
            var containerId = GetString(GetProp(jvariables, id, "cId"));
            if (containerId != null && containers.TryGetValue(containerId, out var container))
            {
                var variable = new Variable(id, name, value, container);
                container.AddVariable(variable);
                variables[id] = variable;
                return variable;
            }

            Debug.LogWarning($"Variable '{name}' is supposed to be attached to {containerKind} with id '{containerId}', but no such {containerKind} was found.");
            return null;
        }

        private bool TryResolveVariableValue(string id, string name, string type, fsData jvalue, out object value)
        {
            var label = string.IsNullOrEmpty(name) ? id : name;
            switch (type)
            {
                case "integer":
                    value = ResolveVariableTypedValue(label, jvalue, 0, (d, desc) => GetInt(d, 0, desc));
                    return true;
                case "float":
                    value = ResolveVariableTypedValue(label, jvalue, 0d, (d, desc) => GetDouble(d, 0d, desc));
                    return true;
                case "string":
                    value = ResolveVariableTypedValue(label, jvalue, string.Empty, GetVariableString);
                    return true;
                case "boolean":
                    value = ResolveVariableTypedValue(label, jvalue, false, (d, desc) => GetBool(d, false, desc));
                    return true;
                default:
                    Debug.LogWarning($"Arcweave import: variable '{label}' has unsupported or missing type '{type}', so it is skipped.");
                    value = null;
                    return false;
            }
        }

        private static T ResolveVariableTypedValue<T>(string label, fsData jvalue, T defaultValue, System.Func<fsData, string, T> reader)
        {
            if (jvalue == null)
            {
                Debug.LogWarning($"Arcweave import: variable '{label}' has no value, so it starts with the default value of its type.");
                return defaultValue;
            }
            return reader(jvalue, $"value of variable '{label}'");
        }

        private static string GetVariableString(fsData value, string description)
        {
            if (value.IsString)
            {
                return value.AsString;
            }
            Debug.LogWarning($"Ignoring the {description}, which is not a string: {value}");
            return string.Empty;
        }

        void MakeAttributeVariables()
        {
            foreach (var board in boards.Values)
            {
                MakeAttributeVariables(board, board.Id, IAttribute.ContainerType.Board);
            }
            foreach (var component in components.Values)
            {
                MakeAttributeVariables(component, component.Id, IAttribute.ContainerType.Component);
            }
        }

        void MakeAttributeVariables(IHasVariables container, string containerId, IAttribute.ContainerType containerType)
        {
            if (string.IsNullOrEmpty(container.CustomId))
            {
                return;
            }

            var containerAttributes = container is Board board ? board.Attributes : ((Component)container).Attributes;
            foreach (var attribute in containerAttributes)
            {
                if (!IsVariableAttribute(attribute, containerId, containerType))
                {
                    continue;
                }
                if (variables.ContainsKey(attribute.Id))
                {
                    continue;
                }

                var variable = new Variable(attribute.Id, attribute.CustomId, attribute.data, container);
                variables[attribute.Id] = variable;
                container.AddVariable(variable);
            }
        }

        bool IsVariableAttribute(Attribute attribute, string containerId, IAttribute.ContainerType containerType)
        {
            if (attribute == null || string.IsNullOrEmpty(attribute.CustomId))
            {
                return false;
            }
            if (attribute.containerType != containerType || attribute.containerId != containerId)
            {
                return false;
            }

            return attribute.Type == IAttribute.DataType.Boolean
                || attribute.Type == IAttribute.DataType.Integer
                || attribute.Type == IAttribute.DataType.Float
                || attribute.Type == IAttribute.DataType.StringPlainText;
        }

        ///----------------------------------------------------------------------------------------------

        //...
        Cover MakeCover(fsData source, string id)
        {
            var file = GetString(GetProp(source, id, "assets.cover.file"));
            if (!string.IsNullOrEmpty(file))
            {
                return new Cover(Cover.Type.Image, file);
            }

            var assetId = GetString(GetProp(source, id, "assets.cover.id"));
            if (!string.IsNullOrEmpty(assetId))
            {
                var assetName = GetString(GetProp(jproject, "assets." + assetId + ".name"));
                if (!string.IsNullOrEmpty(assetName))
                {
                    return new Cover(Cover.Type.Image, assetName, assetId);
                }
                missingMediaAssetIds.Add(assetId);
                WarnMissing("asset", assetId, $"Arcweave import: asset '{assetId}' was not found in the project's assets, so references to it are skipped.");
            }

            var url = GetString(GetProp(source, id, "assets.cover.url"));
            if (!string.IsNullOrEmpty(url))
            {
                return new Cover(Cover.Type.Youtube, url);
            }

            return null;
        }

        // Audio asset can be more than one per element
        AudioAsset[] MakeAudioAssets(fsData source, string id)
        {
            // Check if "assets.audio" exists and is a list (array)
            var audioProp = GetProp(source, id, "assets.audio");
            if (audioProp == null || audioProp.Type != fsDataType.Array)
            {
                return null;
            }

            var audioList = audioProp.AsList;
            var audioAssets = new List<AudioAsset>(audioList.Count);
            foreach (var entry in audioList)
            {
                if (entry == null || !entry.IsDictionary)
                {
                    continue;
                }
                audioAssets.Add(MakeAudioAsset(entry));
            }
            return audioAssets.ToArray();
        }

        private AudioAsset MakeAudioAsset(fsData audioEntry)
        {
            var audioId = GetString(GetProp(audioEntry, "id"));
            var mode = GetString(GetProp(audioEntry, "mode"));
            var asset = GetString(GetProp(audioEntry, "asset"));
            var delay = GetFloat(GetProp(audioEntry, "delay"), 0f, $"delay of audio {audioId}");

            if (string.IsNullOrEmpty(asset))
            {
                Debug.LogWarning($"Audio asset with id {audioId} is missing the 'asset' field, which is required to retrieve the other info");
                return new AudioAsset(audioId, mode, asset, delay, null, 1f);
            }
            // Name and volume are stored in "assets" so we look for them using the "asset" value, which is the id of the audio asset
            var name = GetString(GetProp(jproject, "assets." + asset + ".name"));
            if (string.IsNullOrEmpty(name))
            {
                missingMediaAssetIds.Add(asset);
                WarnMissing("asset", asset, $"Arcweave import: asset '{asset}' was not found in the project's assets, so references to it are skipped.");
            }
            var volume = GetFloat(GetProp(jproject, "assets." + asset + ".volume"), 1f, $"volume of audio asset {asset}");
            return new AudioAsset(audioId, mode, asset, delay, name, volume);
        }

        ///-------------------------------------------------- Helper functions ----------------------------------------

        //...
        fsData GetProp(fsData source, string id, string propertyPath) => GetProp(source, id + '.' + propertyPath);

        //missing and null properties are both returned as null
        fsData GetProp(fsData source, string propertyPath)
        {
            var result = source[propertyPath];
            return result == null || result.IsNull ? null : result;
        }

        //missing, null or non-array properties are treated as empty lists, since exports may omit empty arrays
        List<fsData> GetList(fsData source, string id, string propertyPath)
        {
            var result = GetProp(source, id, propertyPath);
            return result != null && result.IsList ? result.AsList : new List<fsData>();
        }

        //a top level collection of the project, eg. "elements", treated as empty when missing
        fsData GetCollection(string key)
        {
            var result = GetProp(jproject, key);
            return result != null && result.IsDictionary ? result : new fsData(new Dictionary<string, fsData>());
        }

        //the id of a list entry, or null when the entry is not an id
        static string GetId(fsData entry) => GetString(entry);

        static string GetString(fsData value) => value != null && value.IsString ? value.AsString : null;

        private bool TryGetCachedNode<T>(string id, string expectedKind, out T typedNode) where T : class, INode
        {
            typedNode = null;
            if (!nodes.TryGetValue(id, out var existing))
            {
                return false;
            }
            if (existing is T matched)
            {
                typedNode = matched;
                return true;
            }
            WarnMissing(expectedKind, id, $"Arcweave import: '{id}' is not a {expectedKind}, so this reference is skipped.");
            return true;
        }

        //an id can point to an item that is not in the project, eg. an element of a board that was left out of the export
        bool Exists(fsData source, string id, string kind)
        {
            var entry = GetProp(source, id);
            if (entry != null && entry.IsDictionary)
            {
                return true;
            }
            if (kind == "board" || kind == "element" || kind == "component")
            {
                hasMissingMediaOwners = true;
            }
            WarnMissing(kind, id, $"Arcweave import: {kind} '{id}' was not found in the project, so it is skipped.");
            return false;
        }

        private void WarnMissing(string kind, string id, string message)
        {
            // An item can be referenced many times, eg. by every jumper to an element of a board that was left out.
            if (reportedMissing.Add(kind + ' ' + id))
            {
                Debug.LogWarning(message);
            }
        }

        static void AddIfNotNull<T>(List<T> list, T item) where T : class
        {
            if (item != null)
            {
                list.Add(item);
            }
        }

        private bool IsFolder(fsData source, string id)
        {
            if (HasChildren(source, id))
            {
                return true;
            }
            var root = GetProp(source, id, "root");
            return root != null && root.IsBool && root.AsBool;
        }

        //...
        bool HasChildren(fsData source, string id) => HasProperty(source, id, "children", out _);

        //...
        bool HasProperty(fsData source, string id, string propertyPath, out fsData result)
        {
            result = GetProp(source, id, propertyPath);
            return result != null;
        }

        //missing coordinates default to 0
        Vector2Int GetPos(fsData x, fsData y) => new Vector2Int(GetCoordinate(x), GetCoordinate(y));

        static int GetCoordinate(fsData value)
        {
            if (value == null)
            {
                return 0;
            }
            if (value.Type == fsDataType.Int64)
            {
                return (int)value.AsInt64;
            }
            if (value.Type == fsDataType.Double)
            {
                return (int)value.AsDouble;
            }
            if (value.Type == fsDataType.String &&
                double.TryParse(value.AsString, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) &&
                !double.IsNaN(parsed) && !double.IsInfinity(parsed))
            {
                return (int)parsed;
            }
            Debug.LogWarning($"Ignoring coordinate that is not a number: {value}");
            return 0;
        }

        private static int GetInt(fsData value, int fallback, string description)
        {
            if (value == null || value.IsNull)
            {
                return fallback;
            }
            if (value.Type == fsDataType.Int64 && value.AsInt64 >= int.MinValue && value.AsInt64 <= int.MaxValue)
            {
                return (int)value.AsInt64;
            }
            if (value.Type == fsDataType.Double &&
                !double.IsNaN(value.AsDouble) &&
                !double.IsInfinity(value.AsDouble) &&
                System.Math.Truncate(value.AsDouble) == value.AsDouble &&
                value.AsDouble >= int.MinValue &&
                value.AsDouble <= int.MaxValue)
            {
                return (int)value.AsDouble;
            }
            if (value.Type == fsDataType.String &&
                int.TryParse(value.AsString, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
            {
                return parsed;
            }
            Debug.LogWarning($"Ignoring the {description}, which is not an integer: {value}");
            return fallback;
        }

        private static double GetDouble(fsData value, double fallback, string description)
        {
            if (value == null || value.IsNull)
            {
                return fallback;
            }
            if (value.Type == fsDataType.Double)
            {
                return value.AsDouble;
            }
            if (value.Type == fsDataType.Int64)
            {
                return value.AsInt64;
            }
            if (value.Type == fsDataType.String &&
                double.TryParse(value.AsString, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) &&
                !double.IsNaN(parsed) && !double.IsInfinity(parsed))
            {
                return parsed;
            }
            Debug.LogWarning($"Ignoring the {description}, which is not a number: {value}");
            return fallback;
        }

        private static bool GetBool(fsData value, bool fallback, string description)
        {
            if (value == null || value.IsNull)
            {
                return fallback;
            }
            if (value.IsBool)
            {
                return value.AsBool;
            }
            if (value.IsString && bool.TryParse(value.AsString, out var parsed))
            {
                return parsed;
            }
            Debug.LogWarning($"Ignoring the {description}, which is not a boolean: {value}");
            return fallback;
        }

        //exports may write numbers as strings (eg. "delay": "1200"), so those are parsed too.
        //missing or null values use the fallback, and values that are not numbers are reported and use it too.
        float GetFloat(fsData value, float fallback, string description)
        {
            if (value == null || value.IsNull)
            {
                return fallback;
            }
            if (value.Type == fsDataType.Double)
            {
                return (float)value.AsDouble;
            }
            if (value.Type == fsDataType.Int64)
            {
                return value.AsInt64;
            }
            if (value.Type == fsDataType.String &&
                float.TryParse(value.AsString, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) &&
                !float.IsNaN(parsed) && !float.IsInfinity(parsed))
            {
                return parsed;
            }
            Debug.LogWarning($"Ignoring the {description}, which is not a number: {value}");
            return fallback;
        }
    }
}
