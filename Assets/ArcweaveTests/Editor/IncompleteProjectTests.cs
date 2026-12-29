using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Arcweave.Interpreter.INodes;
using Arcweave.Project;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Arcweave.Tests
{
    ///<summary>Imports projects with null values and ids of items that are not in the project, eg. when an export leaves out some boards.
    /// Checks that they are skipped with a warning instead of failing the import or the story later.</summary>
    public class IncompleteProjectTests
    {
        private readonly List<string> warnings = new List<string>();

        [SetUp]
        public void CollectWarnings()
        {
            warnings.Clear();
            Application.logMessageReceived += OnLogMessage;
        }

        [TearDown]
        public void StopCollectingWarnings()
        {
            Application.logMessageReceived -= OnLogMessage;
        }

        private void OnLogMessage(string message, string stackTrace, LogType type)
        {
            if (type == LogType.Warning)
            {
                warnings.Add(message);
            }
        }

        [Test]
        public void NullValuesAreTreatedAsMissing()
        {
            var project = Import(@"{
                ""name"": ""Null Values Test"",
                ""startingElement"": ""start"",
                ""boards"": {
                    ""main"": { ""name"": ""Main"", ""children"": null, ""elements"": [""start""], ""attributes"": [""title""] },
                    ""folder"": { ""name"": ""Empty Folder"", ""children"": [] },
                    ""root-folder"": { ""root"": true, ""children"": null },
                    ""missing-board"": null
                },
                ""elements"": { ""start"": { ""title"": ""Start"", ""components"": [""hero"", ""villain""], ""outputs"": [null],
                    ""assets"": { ""cover"": { ""file"": null, ""id"": null, ""url"": null }, ""audio"": null } } },
                ""components"": {
                    ""hero"": { ""name"": ""Hero"", ""children"": null, ""assets"": { ""cover"": { ""id"": ""portrait"" } } },
                    ""villain"": { ""name"": ""Villain"", ""assets"": { ""cover"": { ""id"": ""nameless"" } } },
                    ""group"": { ""name"": ""Empty Folder"", ""children"": [] },
                    ""root-components"": { ""root"": true, ""children"": null }
                },
                ""attributes"": { ""title"": { ""name"": ""Title"", ""cType"": ""boards"", ""cId"": ""main"", ""value"": { ""type"": ""string"", ""plain"": null, ""data"": null } } },
                ""variables"": {
                    ""root-vars"": { ""root"": true, ""children"": null },
                    ""coins"": { ""name"": ""coins"", ""type"": ""integer"", ""value"": null },
                    ""ratio"": { ""name"": ""ratio"", ""type"": ""float"", ""value"": null },
                    ""label"": { ""name"": ""label"", ""type"": ""string"", ""value"": null },
                    ""flag"": { ""name"": ""flag"", ""type"": ""boolean"", ""value"": null },
                    ""typeless"": { ""name"": ""typeless"", ""type"": null, ""value"": null },
                    ""scalar"": 42,
                    ""missing-variable"": null
                },
                ""assets"": {
                    ""portrait"": { ""name"": ""Portrait.png"", ""type"": ""image"", ""volume"": null },
                    ""nameless"": { ""name"": null, ""type"": ""image"" }
                }
            }");

            // 'children: null' is not a folder, while 'children: []' and 'root: true' are folders.
            var board = project.Boards.Single();
            var start = board.NodeWithID<Element>("start");
            var hero = project.Components.Single(component => component.Name == "Hero");
            var villain = project.Components.Single(component => component.Name == "Villain");
            Assert.That(project.Components, Is.EquivalentTo(new[] { hero, villain }));
            Assert.That(start.Components, Is.EqualTo(new[] { hero, villain }));

            // Missing coordinates default to 0.
            Assert.That(start.Pos, Is.EqualTo(Vector2Int.zero));
            Assert.That(start.Outputs, Is.Empty);
            Assert.That(start.cover, Is.Null);
            Assert.That(start.AudioAssets, Is.Null);
            Assert.That(hero.cover.filePath, Is.EqualTo("Portrait.png"));
            Assert.That(villain.cover, Is.Null);
            Assert.That(board.Attributes.Single().Type, Is.EqualTo(IAttribute.DataType.StringRichText));

            Assert.That(project.GetVariable("coins").Value, Is.EqualTo(0));
            Assert.That(project.GetVariable("ratio").Value, Is.EqualTo(0d));
            Assert.That(project.GetVariable("label").Value, Is.EqualTo(string.Empty));
            Assert.That(project.GetVariable("flag").Value, Is.EqualTo(false));
            Assert.That(project.GetVariable("typeless"), Is.Null);
            Assert.That(warnings, Has.Some.Contains("variable 'coins' has no value"));
            Assert.That(warnings, Has.Some.Contains("variable 'typeless' has unsupported or missing type"));
            Assert.That(warnings, Has.Some.Contains("variable 'scalar' was not found"));
            Assert.That(warnings, Has.Some.Contains("variable 'missing-variable' was not found"));
            Assert.That(warnings, Has.Some.Contains("board 'missing-board' was not found"));
            Assert.That(warnings, Has.Some.Contains("asset 'nameless'"));
        }

        [Test]
        public void MissingIdsAreSkippedWithAWarning()
        {
            var project = Import(@"{
                ""name"": ""Missing Ids Test"",
                ""startingElement"": ""start"",
                ""boards"": { ""main"": { ""name"": ""Main"", ""elements"": [""start"", ""end"", ""ghost-element""], ""branches"": [""branch""],
                    ""jumpers"": [""jumper"", ""ghost-jumper""], ""notes"": [""ghost-note""], ""attributes"": [""ghost-board-attribute""] } },
                ""elements"": {
                    ""start"": { ""x"": 0, ""y"": 0, ""title"": ""Start"", ""outputs"": [""to-end"", ""to-branch"", ""to-jumper"", ""to-nowhere"", ""ghost-connection""],
                        ""components"": [""ghost-component""], ""attributes"": [""ghost-attribute""], ""assets"": { ""cover"": { ""id"": ""ghost-asset"" } } },
                    ""end"": { ""x"": 200, ""y"": 0, ""title"": ""End"", ""assets"": { ""cover"": { ""id"": ""ghost-asset"" } } }
                },
                ""branches"": { ""branch"": { ""x"": 100, ""y"": 0, ""conditions"": { ""ifCondition"": ""ghost-condition"", ""elseIfConditions"": [""ghost-else-if""], ""elseCondition"": ""else"" } } },
                ""jumpers"": { ""jumper"": { ""x"": 100, ""y"": 100, ""elementId"": ""ghost-target"" } },
                ""conditions"": { ""else"": { ""output"": ""else-to-end"", ""script"": null } },
                ""connections"": {
                    ""to-end"": { ""sourceid"": ""start"", ""sourceType"": ""elements"", ""targetid"": ""end"", ""targetType"": ""elements"" },
                    ""to-branch"": { ""sourceid"": ""start"", ""sourceType"": ""elements"", ""targetid"": ""branch"", ""targetType"": ""branches"" },
                    ""to-jumper"": { ""sourceid"": ""start"", ""sourceType"": ""elements"", ""targetid"": ""jumper"", ""targetType"": ""jumpers"" },
                    ""to-nowhere"": { ""sourceid"": ""start"", ""sourceType"": ""elements"", ""targetid"": ""ghost-target"", ""targetType"": ""elements"" },
                    ""else-to-end"": { ""sourceid"": ""else"", ""sourceType"": ""conditions"", ""targetid"": ""end"", ""targetType"": ""elements"" }
                }
            }");

            var board = project.Boards.Single();
            var start = board.NodeWithID<Element>("start");
            var end = board.NodeWithID<Element>("end");
            var branch = board.NodeWithID<Branch>("branch");
            var jumper = board.NodeWithID<Jumper>("jumper");
            Assert.That(board.Nodes, Has.None.Null);
            Assert.That(board.Nodes, Is.EquivalentTo(new INode[] { start, end, branch, jumper, branch.Conditions.Single() }));
            Assert.That(board.Notes, Is.Empty);
            Assert.That(board.Attributes, Is.Empty);

            Assert.That(start.Outputs.Select(output => output.Id), Is.EqualTo(new[] { "to-end", "to-branch", "to-jumper", "to-nowhere" }));
            Assert.That(start.Components, Is.Empty);
            Assert.That(start.Attributes, Is.Empty);
            Assert.That(start.cover, Is.Null);
            Assert.That(branch.Conditions.Single().Id, Is.EqualTo("else"));
            Assert.That(jumper.Target, Is.Null);

            foreach (var warning in new[]
            {
                "element 'ghost-element'", "jumper 'ghost-jumper'", "note 'ghost-note'", "attribute 'ghost-board-attribute'",
                "connection 'ghost-connection'", "component 'ghost-component'", "attribute 'ghost-attribute'",
                "condition 'ghost-condition'", "condition 'ghost-else-if'", "element 'ghost-target'",
                "connection 'to-nowhere' has no target", "asset 'ghost-asset'"
            })
            {
                Assert.That(warnings, Has.Some.Contains(warning));
            }
            // 'ghost-target' and 'ghost-asset' are referenced twice, but reported once each.
            Assert.That(warnings.Count(warning => warning.Contains("element 'ghost-target'")), Is.EqualTo(1));
            Assert.That(warnings.Count(warning => warning.Contains("asset 'ghost-asset'")), Is.EqualTo(1));

            // Only the paths that lead to an element are options: directly and through the branch's else condition.
            project.Initialize();
            var options = start.GetOptions();
            Assert.That(options.Paths.Select(path => path.TargetElement), Is.EqualTo(new[] { end, end }));
        }

        [Test]
        public void TargetsThatAreNotOnAnImportedBoardLeadNowhere()
        {
            // 'elsewhere' is in the project, but its board was left out of the export.
            var project = Import(@"{
                ""name"": ""Left Out Board Test"",
                ""startingElement"": ""start"",
                ""boards"": { ""main"": { ""name"": ""Main"", ""elements"": [""start""], ""jumpers"": [""jumper""] } },
                ""elements"": {
                    ""start"": { ""x"": 0, ""y"": 0, ""title"": ""Start"", ""outputs"": [""to-elsewhere"", ""to-jumper"", ""mismatched-source""] },
                    ""elsewhere"": { ""x"": 0, ""y"": 0, ""title"": ""Elsewhere"", ""outputs"": [""elsewhere-to-nowhere""] }
                },
                ""jumpers"": { ""jumper"": { ""x"": 100, ""y"": 0, ""elementId"": ""elsewhere"" } },
                ""connections"": {
                    ""to-elsewhere"": { ""sourceid"": ""start"", ""sourceType"": ""elements"", ""targetid"": ""elsewhere"", ""targetType"": ""elements"" },
                    ""to-jumper"": { ""sourceid"": ""start"", ""sourceType"": ""elements"", ""targetid"": ""jumper"", ""targetType"": ""jumpers"" },
                    ""mismatched-source"": { ""sourceid"": ""elsewhere"", ""sourceType"": ""elements"", ""targetid"": ""elsewhere"", ""targetType"": ""elements"" },
                    ""elsewhere-to-nowhere"": { ""sourceid"": ""elsewhere"", ""sourceType"": ""elements"", ""targetid"": ""ghost"", ""targetType"": ""elements"" }
                }
            }");

            var board = project.Boards.Single();
            var start = board.NodeWithID<Element>("start");
            Assert.That(start.Outputs.Single(output => output.Id == "to-elsewhere").Target, Is.Null);
            Assert.That(start.Outputs.Single(output => output.Id == "mismatched-source").Target, Is.Null);
            Assert.That(board.NodeWithID<Jumper>("jumper").Target, Is.Null);
            Assert.That(warnings, Has.Some.Contains("connection 'to-elsewhere' leads to 'elsewhere', which is not on any imported board"));
            Assert.That(warnings, Has.Some.Contains("connection 'mismatched-source' leads to 'elsewhere', which is not on any imported board"));
            Assert.That(warnings, Has.Some.Contains("jumper 'jumper' leads to 'elsewhere', which is not on any imported board"));
            // Connections that can't be reached are not reported.
            Assert.That(warnings, Has.None.Contains("connection 'elsewhere-to-nowhere'"));

            project.Initialize();
            Assert.That(start.GetOptions().hasPaths, Is.False);
        }

        [Test]
        public void BranchWithoutAnIfConditionUsesItsOtherConditions()
        {
            var project = Import(@"{
                ""name"": ""No If Test"",
                ""startingElement"": ""start"",
                ""boards"": { ""main"": { ""name"": ""Main"", ""elements"": [""start"", ""end""], ""branches"": [""branch""] } },
                ""elements"": {
                    ""start"": { ""x"": 0, ""y"": 0, ""title"": ""Start"", ""outputs"": [""to-branch""] },
                    ""end"": { ""x"": 200, ""y"": 0, ""title"": ""End"" }
                },
                ""branches"": { ""branch"": { ""x"": 100, ""y"": 0, ""conditions"": { ""ifCondition"": null, ""elseCondition"": ""else"" } } },
                ""conditions"": { ""else"": { ""output"": ""else-to-end"" } },
                ""connections"": {
                    ""to-branch"": { ""sourceid"": ""start"", ""sourceType"": ""elements"", ""targetid"": ""branch"", ""targetType"": ""branches"" },
                    ""else-to-end"": { ""sourceid"": ""else"", ""sourceType"": ""conditions"", ""targetid"": ""end"", ""targetType"": ""elements"" }
                }
            }");

            var board = project.Boards.Single();
            Assert.That(board.NodeWithID<Branch>("branch").Conditions.Single().Id, Is.EqualTo("else"));
            Assert.That(warnings, Has.Some.Contains("branch 'branch' has no if condition"));

            project.Initialize();
            Assert.That(board.NodeWithID<Element>("start").GetOptions().Paths.Single().TargetElement, Is.SameAs(board.NodeWithID<Element>("end")));
        }

        [TestCase(@"{""foo"": 1}", TestName = "UnrelatedJsonObjectIsRejected")]
        [TestCase(@"{""project"": null}", TestName = "NullProjectEnvelopeIsRejected")]
        [TestCase(@"{""name"": ""No Boards""}", TestName = "MissingBoardsObjectIsRejected")]
        public void InvalidProjectJsonThrowsInsteadOfImportingEmptyProject(string json)
        {
            Assert.Throws<InvalidDataException>(() => Import(json));
        }

        [UnityTest]
        public IEnumerator FailedImportWithInvalidJsonKeepsPreviousProject()
        {
            var asset = ScriptableObject.CreateInstance<ArcweaveProjectAsset>();
            TextAsset validJson = null;
            TextAsset invalidJson = null;
            try
            {
                asset.importSource = ArcweaveProjectAsset.ImportSource.FromJson;
                validJson = new TextAsset(@"{
                    ""name"": ""Valid Project"",
                    ""startingElement"": ""start"",
                    ""boards"": { ""main"": { ""name"": ""Main"", ""elements"": [""start""] } },
                    ""elements"": { ""start"": { ""x"": 0, ""y"": 0, ""title"": ""Start"" } }
                }");
                asset.projectJsonFile = validJson;
                var firstImport = asset.ImportProjectAsync();
                yield return WaitUntil(() => firstImport.IsCompleted);
                firstImport.GetAwaiter().GetResult();
                var previousProject = asset.Project;

                invalidJson = new TextAsset(@"{""project"": null}");
                asset.projectJsonFile = invalidJson;
                var failedImport = asset.ImportProjectAsync();
                yield return WaitUntil(() => failedImport.IsCompleted);

                Assert.That(failedImport.IsFaulted, Is.True);
                Assert.That(asset.Project, Is.SameAs(previousProject));
            }
            finally
            {
                if (validJson != null)
                {
                    Object.DestroyImmediate(validJson);
                }
                if (invalidJson != null)
                {
                    Object.DestroyImmediate(invalidJson);
                }
                Object.DestroyImmediate(asset);
            }
        }

        [Test]
        public void NullNumericAndBooleanAttributesKeepScopedVariables()
        {
            var project = Import(@"{
                ""name"": ""Null Attribute Variables Test"",
                ""startingElement"": ""start"",
                ""boards"": { ""main"": { ""name"": ""Main"", ""customId"": ""main"", ""elements"": [""start""], ""attributes"": [""b-int"", ""b-bool""] } },
                ""elements"": { ""start"": { ""x"": 0, ""y"": 0, ""title"": ""Start"" } },
                ""components"": { ""hero"": { ""name"": ""Hero"", ""customId"": ""hero"", ""attributes"": [""c-float""] } },
                ""attributes"": {
                    ""b-int"": { ""name"": ""Score"", ""customId"": ""score"", ""cType"": ""boards"", ""cId"": ""main"", ""value"": { ""type"": ""integer"", ""data"": null } },
                    ""b-bool"": { ""name"": ""Alive"", ""customId"": ""alive"", ""cType"": ""boards"", ""cId"": ""main"", ""value"": { ""type"": ""boolean"", ""data"": null } },
                    ""c-float"": { ""name"": ""Health"", ""customId"": ""hp"", ""cType"": ""components"", ""cId"": ""hero"", ""value"": { ""type"": ""float"", ""data"": null } }
                }
            }");

            project.Initialize();
            Assert.That(project.GetVariable("score", "main").Value, Is.EqualTo(0));
            Assert.That(project.GetVariable("alive", "main").Value, Is.EqualTo(false));
            Assert.That(project.GetVariable("hp", "hero").Value, Is.EqualTo(0d));
        }

        [Test]
        public void CrossTypeNodeReferenceAndWrongScalarTypesDoNotThrow()
        {
            var project = Import(@"{
                ""name"": ""Wrong Types Test"",
                ""startingElement"": ""start"",
                ""boards"": { ""main"": { ""name"": ""Main"", ""elements"": [""start""], ""branches"": [""branch""], ""jumpers"": [""jumper""] } },
                ""elements"": {
                    ""start"": { ""x"": ""120"", ""y"": ""bad"", ""title"": 5, ""outputs"": [""to-bad-branch""],
                        ""assets"": {
                            ""cover"": { ""id"": ""missing-cover"", ""url"": ""https://youtu.be/example"" },
                            ""audio"": [null, { ""id"": ""a1"", ""mode"": ""once"", ""asset"": ""missing-audio"", ""delay"": 0 }]
                        }
                    }
                },
                ""branches"": { ""branch"": { ""x"": 100, ""y"": 0, ""conditions"": { ""ifCondition"": ""cond"" } } },
                ""conditions"": { ""cond"": { ""output"": null, ""script"": ""true"" } },
                ""jumpers"": { ""jumper"": { ""x"": 50, ""y"": 50, ""elementId"": ""branch"" } },
                ""connections"": {
                    ""to-bad-branch"": { ""sourceid"": ""start"", ""sourceType"": ""elements"", ""targetid"": ""start"", ""targetType"": ""branches"" }
                },
                ""components"": { ""hero"": { ""name"": ""Hero"", ""customId"": ""hero"" } },
                ""variables"": {
                    ""int-float"": { ""name"": ""num"", ""type"": ""integer"", ""value"": 5.0 },
                    ""int-frac"": { ""name"": ""frac"", ""type"": ""integer"", ""value"": 2.7 },
                    ""int-big"": { ""name"": ""big"", ""type"": ""integer"", ""value"": 2147483648 },
                    ""valid-comp-var"": { ""name"": ""stamina"", ""type"": ""integer"", ""value"": 10, ""cType"": ""components"", ""cId"": ""hero"" },
                    ""comp-var"": { ""name"": ""orphan"", ""type"": ""integer"", ""value"": 1, ""cType"": ""components"", ""cId"": ""missing-comp"" }
                }
            }");

            var board = project.Boards.Single();
            var start = board.NodeWithID<Element>("start");
            var hero = project.Components.Single(component => component.Id == "hero");
            Assert.That(start.Pos, Is.EqualTo(new Vector2Int(120, 0)));
            // Falls back to cover url when cover id is missing from assets.
            Assert.That(start.cover, Is.Not.Null);
            Assert.That(start.cover.type, Is.EqualTo(Cover.Type.Youtube));
            // Null audio entry is dropped; missing audio asset logs a warning.
            Assert.That(start.AudioAssets.Length, Is.EqualTo(1));
            Assert.That(warnings, Has.Some.Contains("asset 'missing-audio'"));
            // Cross-type references do not throw InvalidCastException.
            Assert.That(board.NodeWithID<Jumper>("jumper").Target, Is.Null);
            Assert.That(start.Outputs.Single().Target, Is.Null);
            Assert.That(project.GetVariable("num").Value, Is.EqualTo(5));
            // Fractional and out-of-range numbers fall back to 0 with a warning.
            Assert.That(project.GetVariable("frac").Value, Is.EqualTo(0));
            Assert.That(project.GetVariable("big").Value, Is.EqualTo(0));
            Assert.That(warnings, Has.Some.Contains("value of variable 'frac'"));
            Assert.That(warnings, Has.Some.Contains("value of variable 'big'"));
            // Valid component scope attaches to the component and does not become global.
            var stamina = project.GetVariable("stamina", "hero");
            Assert.That(stamina, Is.Not.Null);
            Assert.That(stamina.Value, Is.EqualTo(10));
            Assert.That(stamina.Parent, Is.SameAs(hero));
            Assert.That(project.GetVariable("stamina"), Is.Null);
            // Missing component scope does not turn into a global variable.
            Assert.That(project.GetVariable("orphan"), Is.Null);
        }

        [Test]
        public void RuntimeNullGuardsHandleLegacyNullEntriesAndSourcelessConnections()
        {
            var end = new Element();
            end.Set("end", Vector2Int.zero, new List<Connection>(), "End", "", new List<Project.Component>(), new List<Project.Attribute>(), null, "default", null);

            var sourceless = new Connection("c-label");
            sourceless.Set("<p>Go</p>", null, end);

            var branch = new Branch();
            var trueCondition = new Condition();
            trueCondition.Set("c-else", sourceless, null);
            branch.Set("branch", Vector2Int.zero, new List<Condition> { null, trueCondition }, "default");

            var toBranch = new Connection("c-to-branch");
            var start = new Element();
            toBranch.Set(null, start, branch);
            start.Set("start", Vector2Int.zero, new List<Connection> { null, toBranch }, "Start", "", new List<Project.Component>(), new List<Project.Attribute>(), null, "default", null);

            var board = new Board("main", "Main", null, new List<INode> { null, start, end, branch, trueCondition }, new List<Note>());
            var project = new Project.Project("Legacy Nulls", start, new List<Board> { board }, new List<Project.Component>(), new List<Variable>());

            Assert.DoesNotThrow(project.Initialize);
            Assert.That(sourceless.Project, Is.SameAs(project));

            var options = start.GetOptions();
            Assert.That(options.Paths.Single().TargetElement, Is.SameAs(end));
            Assert.That(options.Paths.Single().label, Is.EqualTo("Go"));
        }

        [Test]
        public void ProjectViewerHelpersTolerateDetachedTargetsAndMissingThemes()
        {
            var rects = new Dictionary<string, Rect>
            {
                { "end", new Rect(10, 20, 100, 50) },
            };

            var detached = new Connection("c1");
            detached.Set(null, null, null);
            Assert.That(ProjectViewerWindow.TryGetConnectionTargetRect(null, rects, out _), Is.False);
            Assert.That(ProjectViewerWindow.TryGetConnectionTargetRect(detached, rects, out _), Is.False);

            var offBoardTarget = new Element();
            offBoardTarget.Set("other-board", Vector2Int.zero, new List<Connection>(), "Other", "", new List<Project.Component>(), new List<Project.Attribute>(), null, null, null);
            var offBoard = new Connection("c2");
            offBoard.Set(null, null, offBoardTarget);
            Assert.That(ProjectViewerWindow.TryGetConnectionTargetRect(offBoard, rects, out _), Is.False);

            var onBoardTarget = new Element();
            onBoardTarget.Set("end", Vector2Int.zero, new List<Connection>(), "End", "", new List<Project.Component>(), new List<Project.Attribute>(), null, "default", null);
            var valid = new Connection("c3");
            valid.Set(null, null, onBoardTarget);
            Assert.That(ProjectViewerWindow.TryGetConnectionTargetRect(valid, rects, out var foundRect), Is.True);
            Assert.That(foundRect, Is.EqualTo(rects["end"]));

            Assert.DoesNotThrow(() => ProjectViewerWindow.GetThemeColor(null));
            Assert.DoesNotThrow(() => ProjectViewerWindow.GetThemeColor("unknown-theme"));
        }

        [UnityTest]
        public IEnumerator IncompleteWebReimportPreservesPreviouslyDownloadedMedia()
        {
            var folderName = "ArcweaveIncompleteMediaTest_" + Guid.NewGuid().ToString("N");
            var temporaryFolder = "Assets/" + folderName;
            AssetDatabase.CreateFolder("Assets", folderName);

            using (var userSettings = new TemporaryUserSettings())
            using (var server = new StubApiServer())
            {
                try
                {
                    ArcweaveUserSettings.ApiKey = "test-key";
                    var texture = new Texture2D(2, 2);
                    var png = texture.EncodeToPNG();
                    Object.DestroyImmediate(texture);
                    server.SetFile("cover-asset", png);

                    var asset = ScriptableObject.CreateInstance<StubbedWebProjectAsset>();
                    asset.importSource = ArcweaveProjectAsset.ImportSource.FromWeb;
                    asset.projectHash = "test-hash";
                    asset.downloadMedia = true;
                    asset.apiUrl = server.ApiUrl;
                    asset.server = server;
                    asset.projectJson = @"{
                        ""name"": ""Media Preservation Test"",
                        ""startingElement"": ""start"",
                        ""boards"": { ""main"": { ""name"": ""Main"", ""elements"": [""start""] } },
                        ""elements"": {
                            ""start"": { ""x"": 0, ""y"": 0, ""title"": ""Start"", ""assets"": { ""cover"": { ""id"": ""cover-asset"" } } }
                        },
                        ""assets"": { ""cover-asset"": { ""name"": ""Cover.png"", ""type"": ""image"" } }
                    }";
                    AssetDatabase.CreateAsset(asset, temporaryFolder + "/Project.asset");

                    var firstImport = asset.ImportProjectAsync();
                    yield return WaitUntil(() => firstImport.IsCompleted);
                    firstImport.GetAwaiter().GetResult();

                    var downloadedImage = asset.Project.StartingElement.cover.downloadedImage;
                    Assert.That(downloadedImage, Is.Not.Null);
                    var mediaPath = AssetDatabase.GetAssetPath(downloadedImage);
                    var mediaGuid = AssetDatabase.AssetPathToGUID(mediaPath);

                    // Reimport with the same cover reference, but with 'assets' omitted from the export.
                    asset.projectJson = @"{
                        ""name"": ""Media Preservation Test"",
                        ""startingElement"": ""start"",
                        ""boards"": { ""main"": { ""name"": ""Main"", ""elements"": [""start""] } },
                        ""elements"": {
                            ""start"": { ""x"": 0, ""y"": 0, ""title"": ""Start"", ""assets"": { ""cover"": { ""id"": ""cover-asset"" } } }
                        }
                    }";
                    var secondImport = asset.ImportProjectAsync();
                    yield return WaitUntil(() => secondImport.IsCompleted);
                    secondImport.GetAwaiter().GetResult();

                    Assert.That(File.Exists(mediaPath), Is.True, "Incomplete export must not delete previously downloaded media.");
                    Assert.That(AssetDatabase.AssetPathToGUID(mediaPath), Is.EqualTo(mediaGuid));

                    // Reimport where 'elements' itself is omitted while the board still references 'start'.
                    asset.projectJson = @"{
                        ""name"": ""Media Preservation Test"",
                        ""startingElement"": ""start"",
                        ""boards"": { ""main"": { ""name"": ""Main"", ""elements"": [""start""] } },
                        ""assets"": { ""cover-asset"": { ""name"": ""Cover.png"", ""type"": ""image"" } }
                    }";
                    var thirdImport = asset.ImportProjectAsync();
                    yield return WaitUntil(() => thirdImport.IsCompleted);
                    thirdImport.GetAwaiter().GetResult();

                    Assert.That(File.Exists(mediaPath), Is.True, "Export omitting referenced elements must not delete previously downloaded media.");
                    Assert.That(AssetDatabase.AssetPathToGUID(mediaPath), Is.EqualTo(mediaGuid));
                }
                finally
                {
                    AssetDatabase.DeleteAsset(temporaryFolder);
                }
            }
        }

        private static IEnumerator WaitUntil(Func<bool> condition)
        {
            var deadline = EditorApplication.timeSinceStartup + 30;
            while (!condition())
            {
                if (EditorApplication.timeSinceStartup > deadline)
                {
                    Assert.Fail("Timed out waiting for the import.");
                }
                yield return null;
            }
        }

        private static Arcweave.Project.Project Import(string json) => new ProjectMaker(json, null).MakeProject();
    }
}
