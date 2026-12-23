using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using Arcweave.Interpreter;
using Arcweave.Project;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Arcweave.Tests
{
    ///<summary>Arcweave rich text is converted to the tags the project's text component supports.
    /// Legacy Text, the default, keeps bold and italic. TextMeshPro also keeps underline and strikethrough.</summary>
    public class RichTextTests
    {
        private const string Code = "<color=#27b7f5>";

        [TestCase("<p>Hello</p>", "Hello", TestName = "LegacyParagraph")]
        [TestCase("<p>One</p><p>Two<br>Three</p>", "One\n\nTwo\nThree", TestName = "LegacyParagraphsAndLineBreaks")]
        [TestCase("<p>One<br/>Two<br />Three</p>", "One\nTwo\nThree", TestName = "LegacySelfClosingLineBreaks")]
        [TestCase("<p><strong>Bold</strong> and <em>italic</em></p>", "<b>Bold</b> and <i>italic</i>", TestName = "LegacyStrongAndEm")]
        [TestCase("<p><b>Bold</b> and <i>italic</i></p>", "<b>Bold</b> and <i>italic</i>", TestName = "LegacyBAndI")]
        [TestCase("<p><b style=\"font-weight:bold\">Bold</b> and <i class=\"x\">italic</i></p>", "<b>Bold</b> and <i>italic</i>", TestName = "LegacyAttributedBAndI")]
        [TestCase("<p><u>Under</u> and <s>strike</s></p>", "Under and strike", TestName = "LegacyUnderlineAndStrikethroughAreRemoved")]
        [TestCase("<p><strong><em><u><s>All</s></u></em></strong></p>", "<b><i>All</i></b>", TestName = "LegacyNestedMarks")]
        [TestCase("<pre><code>x = 1</code></pre><p>After</p>", Code + "x = 1</color>\nAfter", TestName = "LegacyCode")]
        [TestCase("<p>Hi <span class=\"mention\" data-id=\"1\">Hero</span></p>", "Hi Hero", TestName = "LegacyMention")]
        [TestCase("<p>Hi <span data-label=\"x<y\">Hero</span></p>", "Hi Hero", TestName = "LegacyLessThanInAttribute")]
        [TestCase("<p><color=red>Danger</color> <size=40>Big</size> <o:p>Hi</o:p> <my-tag>Ok</my-tag><!-- note --></p>", "Danger Big Hi Ok", TestName = "LegacyUnsupportedTagsAndComments")]
        [TestCase("<p><b/>x<i/>y</p>", "xy", TestName = "LegacySelfClosingFormattingTagsAreIgnored")]
        [TestCase("<p>I <3 you</p>", "I <3 you", TestName = "LegacyRawLessThan")]
        [TestCase("<p>HP < 10 <strong>low</strong> now</p>", "HP < 10 <b>low</b> now", TestName = "LegacyRawLessThanBeforeTag")]
        [TestCase("<p>a &lt; b &amp;&amp; c &gt; d &quot;q&quot; &apos;s&apos;&nbsp;!</p>", "a < b && c > d \"q\" 's' !", TestName = "LegacyEntities")]
        [TestCase("<p>&amp;lt;u&amp;gt;</p>", "&lt;u&gt;", TestName = "LegacyEscapedEntity")]
        [TestCase("<p>Typed &lt;u&gt;tag&lt;/u&gt;</p>", "Typed <u>tag</u>", TestName = "LegacyTypedTagIsDecoded")]
        [TestCase("<p>Text {bold}not bold{/bold}</p>", "Text {bold}not bold{/bold}", TestName = "LegacyBracesAreText")]
        [TestCase("", "", TestName = "LegacyEmpty")]
        [TestCase(null, null, TestName = "LegacyNull")]
        public void LegacyText(string html, string expected)
        {
            Assert.That(Utils.CleanString(html), Is.EqualTo(expected));
            Assert.That(Utils.CleanString(html, RichTextTarget.LegacyText), Is.EqualTo(expected));
        }

        [TestCase("<p>Hello</p>", "Hello", TestName = "TextMeshProParagraph")]
        [TestCase("<p>One<br/>Two<br />Three</p>", "One\nTwo\nThree", TestName = "TextMeshProSelfClosingLineBreaks")]
        [TestCase("<p><strong>Bold</strong> and <em>italic</em></p>", "<b>Bold</b> and <i>italic</i>", TestName = "TextMeshProStrongAndEm")]
        [TestCase("<p><b>Bold</b> and <i>italic</i></p>", "<b>Bold</b> and <i>italic</i>", TestName = "TextMeshProBAndI")]
        [TestCase("<p><b style=\"font-weight:bold\">Bold</b> and <i class=\"x\">italic</i></p>", "<b>Bold</b> and <i>italic</i>", TestName = "TextMeshProAttributedBAndI")]
        [TestCase("<p><u>Under</u> and <s>strike</s></p>", "<u>Under</u> and <s>strike</s>", TestName = "TextMeshProUnderlineAndStrikethrough")]
        [TestCase("<p><u class=\"x\">Under</u> and <s style=\"a\">strike</s></p>", "<u>Under</u> and <s>strike</s>", TestName = "TextMeshProAttributedUnderlineAndStrikethrough")]
        [TestCase("<p><strong><em><u><s>All</s></u></em></strong></p>", "<b><i><u><s>All</s></u></i></b>", TestName = "TextMeshProNestedMarks")]
        [TestCase("<pre><code>x = 1</code></pre><p>After</p>", Code + "x = 1</color>\nAfter", TestName = "TextMeshProCode")]
        [TestCase("<p>Hi <span class=\"mention\" data-id=\"1\">Hero</span></p>", "Hi Hero", TestName = "TextMeshProMention")]
        [TestCase("<p>Hi <span data-label=\"x<y\">Hero</span></p>", "Hi Hero", TestName = "TextMeshProLessThanInAttribute")]
        [TestCase("<p><color=red>Danger</color> <size=40>Big</size> <o:p>Hi</o:p> <my-tag>Ok</my-tag><!-- note --></p>", "Danger Big Hi Ok", TestName = "TextMeshProUnsupportedTagsAndComments")]
        [TestCase("<p><u/>x<s/>y</p>", "xy", TestName = "TextMeshProSelfClosingFormattingTagsAreIgnored")]
        [TestCase("<p>I <3 you</p>", "I <3 you", TestName = "TextMeshProRawLessThan")]
        [TestCase("<p>HP < 10 <strong>low</strong> now</p>", "HP < 10 <b>low</b> now", TestName = "TextMeshProRawLessThanBeforeTag")]
        [TestCase("<p>a &lt; b &gt; c</p>", "a <noparse><</noparse> b > c", TestName = "TextMeshProLessThanIsText")]
        [TestCase("<p>Typed &lt;u&gt;tag&lt;/u&gt;</p>", "Typed <noparse><</noparse>u>tag<noparse><</noparse>/u>", TestName = "TextMeshProTypedTagIsText")]
        [TestCase("<p>&amp;lt;u&amp;gt;</p>", "&lt;u&gt;", TestName = "TextMeshProEscapedEntity")]
        [TestCase(null, null, TestName = "TextMeshProNull")]
        public void TextMeshPro(string html, string expected)
        {
            Assert.That(Utils.CleanString(html, RichTextTarget.TextMeshPro), Is.EqualTo(expected));
        }

        [Test]
        public void ShowWithRawLessThanSurvivesInBothModes()
        {
            var project = new ProjectMaker(@"{ ""project"": {
                ""name"": ""Show Less Than Test"",
                ""startingElement"": ""start"",
                ""boards"": { ""main"": { ""name"": ""Main"", ""elements"": [""start"", ""second""], ""connections"": [] } },
                ""elements"": {
                    ""start"": { ""x"": 0, ""y"": 0, ""title"": ""Start"", ""theme"": ""default"", ""outputs"": [],
                        ""content"": ""<pre><code>show(msg)</code></pre>"" },
                    ""second"": { ""x"": 200, ""y"": 0, ""title"": ""Second"", ""theme"": ""default"", ""outputs"": [],
                        ""content"": ""<pre><code>show(hp)</code></pre><p><strong>low</strong> now</p>"" }
                },
                ""branches"": {}, ""jumpers"": {}, ""conditions"": {}, ""connections"": {},
                ""components"": {}, ""attributes"": {}, ""notes"": {}, ""assets"": {},
                ""variables"": {
                    ""msg-id"": { ""name"": ""msg"", ""type"": ""string"", ""value"": ""I <3 you"" },
                    ""hp-id"": { ""name"": ""hp"", ""type"": ""string"", ""value"": ""HP < 10"" }
                }
            } }", null).MakeProject();
            project.Initialize();

            var start = project.ElementWithId("start");
            var second = project.ElementWithId("second");

            project.RichTextTarget = RichTextTarget.LegacyText;
            start.RunContentScript();
            second.RunContentScript();
            Assert.That(start.RuntimeContent, Is.EqualTo("I <3 you"));
            Assert.That(second.RuntimeContent, Is.EqualTo("HP < 10 <b>low</b> now"));

            project.RichTextTarget = RichTextTarget.TextMeshPro;
            start.RunContentScript();
            second.RunContentScript();
            Assert.That(start.RuntimeContent, Is.EqualTo("I <3 you"));
            Assert.That(second.RuntimeContent, Is.EqualTo("HP < 10 <b>low</b> now"));
        }

        [Test]
        public void ProjectsDefaultToLegacyText()
        {
            var asset = ScriptableObject.CreateInstance<ArcweaveProjectAsset>();
            try
            {
                Assert.That(asset.RichTextTarget, Is.EqualTo(RichTextTarget.LegacyText));
                Assert.That(MakeProject().RichTextTarget, Is.EqualTo(RichTextTarget.LegacyText));
            }
            finally
            {
                Object.DestroyImmediate(asset);
            }
        }

        [Test]
        public void ContentLabelsAndAttributesUseTheProjectTarget()
        {
            var project = MakeProject();
            var start = project.StartingElement;
            var boardAttribute = project.Boards.Single().Attributes.Single();
            var componentAttribute = project.Components.Single().Attributes.Single();

            start.RunContentScript();
            var connection = start.Outputs.Single();
            connection.RunLabelScript();
            Assert.That(start.RuntimeContent, Is.EqualTo("<b>Bold</b> under strike"));
            Assert.That(connection.RuntimeLabel, Is.EqualTo("Go under"));
            Assert.That(start.Attributes.Single().data, Is.EqualTo("Note under"));
            Assert.That(boardAttribute.data, Is.EqualTo("Board strike"));
            Assert.That(componentAttribute.data, Is.EqualTo("Hero under"));
            Assert.That(start.GetOptions().Paths.Single().text, Is.EqualTo("Go under"));

            project.RichTextTarget = RichTextTarget.TextMeshPro;
            start.RunContentScript();
            connection.RunLabelScript();
            Assert.That(start.RuntimeContent, Is.EqualTo("<b>Bold</b> <u>under</u> <s>strike</s>"));
            Assert.That(connection.RuntimeLabel, Is.EqualTo("Go <u>under</u>"));
            Assert.That(start.Attributes.Single().data, Is.EqualTo("Note <u>under</u>"));
            Assert.That(boardAttribute.data, Is.EqualTo("Board <s>strike</s>"));
            Assert.That(componentAttribute.data, Is.EqualTo("Hero <u>under</u>"));

            project.RichTextTarget = RichTextTarget.LegacyText;
            Assert.That(start.Attributes.Single().data, Is.EqualTo("Note under"));
            Assert.That(boardAttribute.data, Is.EqualTo("Board strike"));
            Assert.That(componentAttribute.data, Is.EqualTo("Hero under"));
        }

        [Test]
        public void SwitchingTargetDoesNotRerunAttributeScript()
        {
            var project = new ProjectMaker(@"{ ""project"": {
                ""name"": ""Attribute Side Effect Test"",
                ""startingElement"": ""start"",
                ""boards"": { ""main"": { ""name"": ""Main"", ""elements"": [""start""], ""connections"": [] } },
                ""elements"": {
                    ""start"": { ""x"": 0, ""y"": 0, ""title"": ""Start"", ""theme"": ""default"", ""outputs"": [], ""attributes"": [""note""], ""content"": """" }
                },
                ""branches"": {}, ""jumpers"": {}, ""conditions"": {}, ""connections"": {},
                ""components"": {}, ""variables"": {}, ""notes"": {}, ""assets"": {},
                ""attributes"": {
                    ""note"": { ""name"": ""Note"", ""cType"": ""elements"", ""cId"": ""start"",
                        ""value"": { ""type"": ""string"", ""data"": ""<pre><code>resetVisits()</code></pre><p><u>Note</u></p>"" } }
                }
            } }", null).MakeProject();
            project.Initialize();

            var start = project.StartingElement;
            var attribute = start.Attributes.Single();
            Assert.That(attribute.data, Is.EqualTo("Note"));

            start.Visits = 3;
            project.RichTextTarget = RichTextTarget.TextMeshPro;
            Assert.That(attribute.data, Is.EqualTo("<u>Note</u>"));
            Assert.That(start.Visits, Is.EqualTo(3));

            project.RichTextTarget = RichTextTarget.LegacyText;
            Assert.That(attribute.data, Is.EqualTo("Note"));
            Assert.That(start.Visits, Is.EqualTo(3));
        }

        [Test]
        public void ConditionalAttributeReevaluatesAfterInitiallyEvaluatingToEmpty()
        {
            var project = new ProjectMaker(@"{ ""project"": {
                ""name"": ""Conditional Attribute Test"",
                ""startingElement"": ""start"",
                ""boards"": { ""main"": { ""name"": ""Main"", ""elements"": [""start""], ""connections"": [] } },
                ""elements"": {
                    ""start"": { ""x"": 0, ""y"": 0, ""title"": ""Start"", ""theme"": ""default"", ""outputs"": [], ""attributes"": [""note""], ""content"": """" }
                },
                ""branches"": {}, ""jumpers"": {}, ""conditions"": {}, ""connections"": {},
                ""components"": {}, ""notes"": {}, ""assets"": {},
                ""variables"": { ""has-id"": { ""name"": ""has"", ""type"": ""boolean"", ""value"": false } },
                ""attributes"": {
                    ""note"": { ""name"": ""Note"", ""cType"": ""elements"", ""cId"": ""start"",
                        ""value"": { ""type"": ""string"", ""data"": ""<pre><code>if has</code></pre><p><u>You have it</u></p><pre><code>endif</code></pre>"" } }
                }
            } }", null).MakeProject();
            project.Initialize();

            var attribute = project.StartingElement.Attributes.Single();
            Assert.That(attribute.data, Is.EqualTo(""));

            project.SetVariable("has", true);
            Assert.That(attribute.data, Is.EqualTo("You have it"));

            project.RichTextTarget = RichTextTarget.TextMeshPro;
            Assert.That(attribute.data, Is.EqualTo("<u>You have it</u>"));
        }

        [Test]
        public void PreUpgradeCachedAttributeRegeneratesWithCurrentConverter()
        {
            var project = new ProjectMaker(@"{ ""project"": {
                ""name"": ""Legacy Cache Upgrade Test"",
                ""startingElement"": ""start"",
                ""boards"": { ""main"": { ""name"": ""Main"", ""elements"": [""start""], ""connections"": [] } },
                ""elements"": {
                    ""start"": { ""x"": 0, ""y"": 0, ""title"": ""Start"", ""theme"": ""default"", ""outputs"": [], ""attributes"": [""note""], ""content"": """" }
                },
                ""branches"": {}, ""jumpers"": {}, ""conditions"": {}, ""connections"": {},
                ""components"": {}, ""variables"": {}, ""notes"": {}, ""assets"": {},
                ""attributes"": {
                    ""note"": { ""name"": ""Note"", ""cType"": ""elements"", ""cId"": ""start"",
                        ""value"": { ""type"": ""string"", ""data"": ""<p><b>Bold</b> {bold}text{/bold}</p>"" } }
                }
            } }", null).MakeProject();
            project.Initialize();

            var attribute = project.StartingElement.Attributes.Single();
            // Simulate an asset serialized before this converter existed: cached legacy string with version 0.
            typeof(Project.Attribute)
                .GetField("data_stringRichText", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(attribute, "Bold <b>text</b>");

            Assert.That(attribute.data, Is.EqualTo("<b>Bold</b> {bold}text{/bold}"));
        }

        [Test]
        public void SingleFormattedLabelMatchingTargetTitleKeepsHasOptionsFalse()
        {
            var project = new ProjectMaker(@"{ ""project"": {
                ""name"": ""Options Label Match Test"",
                ""startingElement"": ""start"",
                ""boards"": { ""main"": { ""name"": ""Main"", ""elements"": [""start"", ""end""], ""connections"": [""go""] } },
                ""elements"": {
                    ""start"": { ""x"": 0, ""y"": 0, ""title"": ""Start"", ""theme"": ""default"", ""outputs"": [""go""], ""content"": """" },
                    ""end"": { ""x"": 200, ""y"": 0, ""title"": ""End"", ""theme"": ""default"", ""content"": """" }
                },
                ""branches"": {}, ""jumpers"": {}, ""conditions"": {},
                ""connections"": { ""go"": { ""label"": ""<p><u>End</u></p>"", ""sourceid"": ""start"", ""targetid"": ""end"", ""sourceType"": ""elements"", ""targetType"": ""elements"" } },
                ""components"": {}, ""attributes"": {}, ""variables"": {}, ""notes"": {}, ""assets"": {}
            } }", null).MakeProject();
            project.Initialize();

            project.RichTextTarget = RichTextTarget.LegacyText;
            Assert.That(project.StartingElement.GetOptions().hasOptions, Is.False);

            project.RichTextTarget = RichTextTarget.TextMeshPro;
            Assert.That(project.StartingElement.GetOptions().hasOptions, Is.False);
        }

        [Test]
        public void SingleEscapedTagLabelKeepsHasOptionsTrueInBothModes()
        {
            var project = new ProjectMaker(@"{ ""project"": {
                ""name"": ""Escaped Label Match Test"",
                ""startingElement"": ""start"",
                ""boards"": { ""main"": { ""name"": ""Main"", ""elements"": [""start"", ""end""], ""connections"": [""go""] } },
                ""elements"": {
                    ""start"": { ""x"": 0, ""y"": 0, ""title"": ""Start"", ""theme"": ""default"", ""outputs"": [""go""], ""content"": """" },
                    ""end"": { ""x"": 200, ""y"": 0, ""title"": ""End"", ""theme"": ""default"", ""content"": """" }
                },
                ""branches"": {}, ""jumpers"": {}, ""conditions"": {},
                ""connections"": { ""go"": { ""label"": ""<p>&lt;u&gt;End&lt;/u&gt;</p>"", ""sourceid"": ""start"", ""targetid"": ""end"", ""sourceType"": ""elements"", ""targetType"": ""elements"" } },
                ""components"": {}, ""attributes"": {}, ""variables"": {}, ""notes"": {}, ""assets"": {}
            } }", null).MakeProject();
            project.Initialize();

            project.RichTextTarget = RichTextTarget.LegacyText;
            Assert.That(project.StartingElement.GetOptions().hasOptions, Is.True);

            project.RichTextTarget = RichTextTarget.TextMeshPro;
            Assert.That(project.StartingElement.GetOptions().hasOptions, Is.True);
        }

        [Test]
        public void TitlesOfPathsUseTheProjectTarget()
        {
            var project = MakeProject(label: "");
            project.RichTextTarget = RichTextTarget.TextMeshPro;
            var path = project.StartingElement.GetOptions().Paths.Single();
            Assert.That(path.text, Is.EqualTo("<s>End</s>"));
        }

        [UnityTest]
        public IEnumerator AssetAppliesItsTargetToTheProject()
        {
            var asset = ScriptableObject.CreateInstance<ArcweaveProjectAsset>();
            try
            {
                asset.RichTextTarget = RichTextTarget.TextMeshPro;
                asset.importSource = ArcweaveProjectAsset.ImportSource.FromJson;
                asset.projectJsonFile = new TextAsset(ProjectJson("Go <u>under</u>"));
                var callbacks = 0;
                string error = null;
                asset.ImportProject(
                    () => callbacks++,
                    e =>
                    {
                        callbacks++;
                        error = e;
                    });
                yield return WaitUntil(() => callbacks > 0);

                Assert.That(error, Is.Null);
                Assert.That(asset.Project.RichTextTarget, Is.EqualTo(RichTextTarget.TextMeshPro));

                // Changing the target applies to the imported project without a new import.
                asset.RichTextTarget = RichTextTarget.LegacyText;
                Assert.That(asset.Project.RichTextTarget, Is.EqualTo(RichTextTarget.LegacyText));
            }
            finally
            {
                Object.DestroyImmediate(asset.projectJsonFile);
                Object.DestroyImmediate(asset);
            }
        }

        [UnityTest]
        public IEnumerator AssetTargetSurvivesSerializationAndUndo()
        {
            var folderName = "ArcweaveRichTextTest_" + Guid.NewGuid().ToString("N");
            var temporaryFolder = "Assets/" + folderName;
            AssetDatabase.CreateFolder("Assets", folderName);
            TextAsset jsonAsset = null;
            try
            {
                var asset = ScriptableObject.CreateInstance<ArcweaveProjectAsset>();
                asset.importSource = ArcweaveProjectAsset.ImportSource.FromJson;
                jsonAsset = new TextAsset(ProjectJson("Go <u>under</u>"));
                asset.projectJsonFile = jsonAsset;
                asset.RichTextTarget = RichTextTarget.TextMeshPro;

                var assetPath = temporaryFolder + "/Project.asset";
                AssetDatabase.CreateAsset(asset, assetPath);

                var importTask = asset.ImportProjectAsync();
                yield return WaitUntil(() => importTask.IsCompleted);
                importTask.GetAwaiter().GetResult();

                // Read rich text attribute (with resetVisits) in TextMeshPro mode before saving.
                asset.Project.Initialize();
                Assert.That(asset.Project.StartingElement.Attributes.Single().data, Is.EqualTo("Note <u>under</u>"));

                EditorUtility.SetDirty(asset);
                AssetDatabase.SaveAssetIfDirty(asset);

                // Cloning through Instantiate exercises deserialization and OnEnable().
                var reloaded = Object.Instantiate(asset);
                try
                {
                    Assert.That(reloaded.RichTextTarget, Is.EqualTo(RichTextTarget.TextMeshPro));
                    Assert.That(reloaded.Project.RichTextTarget, Is.EqualTo(RichTextTarget.TextMeshPro));
                    Assert.That(reloaded.Project.StartingElement.Attributes.Single().data, Is.EqualTo("Note <u>under</u>"));

                    // Switching target after deserialization reuses the serialized evaluated output without re-running resetVisits().
                    reloaded.Project.StartingElement.Visits = 4;
                    reloaded.RichTextTarget = RichTextTarget.LegacyText;
                    Assert.That(reloaded.Project.StartingElement.Attributes.Single().data, Is.EqualTo("Note under"));
                    Assert.That(reloaded.Project.StartingElement.Visits, Is.EqualTo(4));

                    // Inspector-style Undo triggers OnValidate(), which reapplies the restored target.
                    Undo.IncrementCurrentGroup();
                    Undo.RecordObject(reloaded, "Change Rich Text Target");
                    reloaded.RichTextTarget = RichTextTarget.TextMeshPro;
                    Undo.FlushUndoRecordObjects();
                    Assert.That(reloaded.Project.RichTextTarget, Is.EqualTo(RichTextTarget.TextMeshPro));

                    Undo.PerformUndo();
                    Assert.That(reloaded.RichTextTarget, Is.EqualTo(RichTextTarget.LegacyText));
                    Assert.That(reloaded.Project.RichTextTarget, Is.EqualTo(RichTextTarget.LegacyText));
                }
                finally
                {
                    Object.DestroyImmediate(reloaded);
                }
            }
            finally
            {
                if (jsonAsset != null)
                {
                    Object.DestroyImmediate(jsonAsset);
                }
                AssetDatabase.DeleteAsset(temporaryFolder);
            }
        }

        [UnityTest]
        public IEnumerator ChangingTargetDuringMediaDownloadAppliesToPublishedProject()
        {
            var folderName = "ArcweaveRichTextMediaTest_" + Guid.NewGuid().ToString("N");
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
                    asset.RichTextTarget = RichTextTarget.LegacyText;
                    asset.apiUrl = server.ApiUrl;
                    asset.server = server;
                    asset.projectJson = @"{ ""project"": {
                        ""name"": ""Rich Text Media Race Test"",
                        ""startingElement"": ""start"",
                        ""boards"": { ""main"": { ""name"": ""Main"", ""elements"": [""start""], ""connections"": [] } },
                        ""elements"": {
                            ""start"": { ""x"": 0, ""y"": 0, ""title"": ""Start"", ""theme"": ""default"", ""outputs"": [],
                                ""content"": ""<p><u>Under</u></p>"",
                                ""assets"": { ""cover"": { ""id"": ""cover-asset"" } } }
                        },
                        ""branches"": {}, ""jumpers"": {}, ""conditions"": {}, ""connections"": {},
                        ""components"": {}, ""attributes"": {}, ""variables"": {}, ""notes"": {},
                        ""assets"": { ""cover-asset"": { ""name"": ""Cover.png"", ""type"": ""image"" } }
                    } }";
                    AssetDatabase.CreateAsset(asset, temporaryFolder + "/Project.asset");

                    server.Hold();
                    var importTask = asset.ImportProjectAsync();
                    yield return WaitUntil(() => server.RequestCount > 0);

                    asset.RichTextTarget = RichTextTarget.TextMeshPro;
                    server.Release();

                    yield return WaitUntil(() => importTask.IsCompleted);
                    importTask.GetAwaiter().GetResult();

                    Assert.That(asset.Project.RichTextTarget, Is.EqualTo(RichTextTarget.TextMeshPro));
                    asset.Project.Initialize();
                    asset.Project.StartingElement.RunContentScript();
                    Assert.That(asset.Project.StartingElement.RuntimeContent, Is.EqualTo("<u>Under</u>"));
                }
                finally
                {
                    AssetDatabase.DeleteAsset(temporaryFolder);
                }
            }
        }

        private static IEnumerator WaitUntil(Func<bool> condition)
        {
            var timeout = DateTime.Now.AddSeconds(30);
            while (!condition())
            {
                Assert.That(DateTime.Now, Is.LessThan(timeout), "Timed out waiting for the import");
                yield return null;
            }
        }

        private static Project.Project MakeProject(string label = "Go <u>under</u>")
        {
            var project = new ProjectMaker(ProjectJson(label), null).MakeProject();
            project.Initialize();
            return project;
        }

        ///<summary>A project whose starting element has rich text content and a rich text attribute, and connects to an ending element.</summary>
        private static string ProjectJson(string label)
        {
            return $@"{{ ""project"": {{
                ""name"": ""Rich Text Test"",
                ""startingElement"": ""start"",
                ""boards"": {{ ""main"": {{ ""name"": ""Main"", ""elements"": [""start"", ""end""], ""connections"": [""go""], ""attributes"": [""board-note""] }} }},
                ""elements"": {{
                    ""start"": {{ ""x"": 0, ""y"": 0, ""title"": ""Start"", ""theme"": ""default"", ""outputs"": [""go""], ""attributes"": [""note""],
                        ""content"": ""<p><strong>Bold</strong> <u>under</u> <s>strike</s></p>"" }},
                    ""end"": {{ ""x"": 200, ""y"": 0, ""title"": ""<p><s>End</s></p>"", ""content"": """", ""theme"": ""default"" }}
                }},
                ""branches"": {{}},
                ""jumpers"": {{}},
                ""conditions"": {{}},
                ""connections"": {{ ""go"": {{ ""label"": ""{(string.IsNullOrEmpty(label) ? "" : "<p>" + label + "</p>")}"", ""sourceid"": ""start"", ""targetid"": ""end"", ""sourceType"": ""elements"", ""targetType"": ""elements"" }} }},
                ""components"": {{ ""hero"": {{ ""name"": ""Hero"", ""attributes"": [""component-note""] }} }},
                ""attributes"": {{
                    ""note"": {{ ""name"": ""Note"", ""cType"": ""elements"", ""cId"": ""start"", ""value"": {{ ""type"": ""string"", ""data"": ""<pre><code>resetVisits()</code></pre><p>Note <u>under</u></p>"" }} }},
                    ""board-note"": {{ ""name"": ""Board Note"", ""cType"": ""boards"", ""cId"": ""main"", ""value"": {{ ""type"": ""string"", ""data"": ""<p>Board <s>strike</s></p>"" }} }},
                    ""component-note"": {{ ""name"": ""Component Note"", ""cType"": ""components"", ""cId"": ""hero"", ""value"": {{ ""type"": ""string"", ""data"": ""<p>Hero <u>under</u></p>"" }} }}
                }},
                ""variables"": {{}},
                ""notes"": {{}},
                ""assets"": {{}}
            }} }}";
        }
    }
}
