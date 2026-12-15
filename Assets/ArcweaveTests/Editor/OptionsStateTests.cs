using System.Linq;
using Arcweave.Interpreter;
using Arcweave.Project;
using NUnit.Framework;
using AWProject = Arcweave.Project.Project;

namespace Arcweave.Tests
{
    ///<summary>GetOptions() is a dry run: listing the options of an element must leave variables and visits as they were.</summary>
    public class OptionsStateTests
    {
        private const double StartingDouble = 0.1 + 0.2;
        private const string ChangeVariables = "<pre><code>n = 5</code></pre><pre><code>d = 1.5</code></pre>";

        [Test]
        public void ConnectionScriptThatAssignsVariablesLeavesThemUnchanged()
        {
            var project = MakeProject(ChangeVariables + "<p>Left</p>", "<p>Right</p>", "n == 1");

            var options = StartOf(project).GetOptions();

            AssertStartingVariables(project);
            // The second output must be resolved from the starting state, where n is still 1.
            Assert.That(options.Paths.Select(path => path.TargetElement.Id), Is.EqualTo(new[] { "left", "right" }));
        }

        [Test]
        public void ConnectionScriptThatResetsVisitsLeavesThemUnchanged()
        {
            var project = MakeProject("<pre><code>resetVisits()</code></pre><p>Left</p>", "<p>Right</p>", "n == 1");
            SetVisits(project);

            StartOf(project).GetOptions();

            AssertStartingVisits(project);
        }

        [Test]
        public void ConnectionScriptThatThrowsLeavesVariablesAndVisitsUnchanged()
        {
            // The connection to the branch changes the state, then the branch condition fails to run.
            var branchLabel = ChangeVariables + "<pre><code>resetVisits()</code></pre><p>Right</p>";
            var project = MakeProject("<p>Left</p>", branchLabel, "missing > 0");
            SetVisits(project);

            Assert.Catch<ParseException>(() => StartOf(project).GetOptions());

            AssertStartingVariables(project);
            AssertStartingVisits(project);
        }

        [Test]
        public void ElementWithoutOutputsHasNoPathsBeforeTheProjectIsInitialized()
        {
            // Element.Project is only set by Project.Initialize().
            var project = new ProjectMaker(ProjectJson("<p>Left</p>", "<p>Right</p>", "n == 1"), null).MakeProject();

            var options = project.Boards.Single().ElementWithID("left").GetOptions();

            Assert.That(options.hasPaths, Is.False);
        }

        private static Element StartOf(AWProject project) => project.Boards.Single().ElementWithID("start");

        private static void SetVisits(AWProject project)
        {
            var board = project.Boards.Single();
            board.ElementWithID("start").Visits = 2;
            board.ElementWithID("left").Visits = 3;
        }

        private static void AssertStartingVariables(AWProject project)
        {
            Assert.That(project.GetVariable("n").Value, Is.EqualTo(1));
            Assert.That((double)project.GetVariable("d").Value, Is.EqualTo(StartingDouble));
        }

        private static void AssertStartingVisits(AWProject project)
        {
            var board = project.Boards.Single();
            Assert.That(board.ElementWithID("start").Visits, Is.EqualTo(2));
            Assert.That(board.ElementWithID("left").Visits, Is.EqualTo(3));
            Assert.That(board.ElementWithID("right").Visits, Is.EqualTo(0));
        }

        ///<summary>start has two outputs: one to left, and one through a branch to right.</summary>
        private static AWProject MakeProject(string leftLabel, string branchLabel, string condition)
        {
            var project = new ProjectMaker(ProjectJson(leftLabel, branchLabel, condition), null).MakeProject();
            project.Initialize();
            // Set after Initialize, which resets variables to their defaults. 0.1 + 0.2 has 17 significant digits.
            project.SetVariable("d", StartingDouble);
            return project;
        }

        private static string ProjectJson(string leftLabel, string branchLabel, string condition)
        {
            return $@"{{
                ""name"": ""Options State Test"",
                ""startingElement"": ""start"",
                ""boards"": {{ ""main"": {{ ""name"": ""Main"", ""elements"": [""start"", ""left"", ""right""], ""branches"": [""branch""] }} }},
                ""elements"": {{
                    ""start"": {{ ""x"": 0, ""y"": 0, ""title"": ""Start"", ""content"": """", ""theme"": ""default"", ""outputs"": [""to-left"", ""to-branch""] }},
                    ""left"": {{ ""x"": 200, ""y"": 0, ""title"": ""Left"", ""content"": """", ""theme"": ""default"" }},
                    ""right"": {{ ""x"": 200, ""y"": 200, ""title"": ""Right"", ""content"": """", ""theme"": ""default"" }}
                }},
                ""branches"": {{ ""branch"": {{ ""x"": 100, ""y"": 200, ""theme"": ""default"", ""conditions"": {{ ""ifCondition"": ""if"" }} }} }},
                ""jumpers"": {{}},
                ""conditions"": {{ ""if"": {{ ""output"": ""to-right"", ""script"": ""{condition}"" }} }},
                ""connections"": {{
                    ""to-left"": {{ ""sourceid"": ""start"", ""sourceType"": ""elements"", ""targetid"": ""left"", ""targetType"": ""elements"", ""label"": ""{leftLabel}"" }},
                    ""to-branch"": {{ ""sourceid"": ""start"", ""sourceType"": ""elements"", ""targetid"": ""branch"", ""targetType"": ""branches"", ""label"": ""{branchLabel}"" }},
                    ""to-right"": {{ ""sourceid"": ""if"", ""sourceType"": ""conditions"", ""targetid"": ""right"", ""targetType"": ""elements"" }}
                }},
                ""components"": {{}},
                ""attributes"": {{}},
                ""variables"": {{
                    ""n"": {{ ""name"": ""n"", ""type"": ""integer"", ""cType"": ""global"", ""value"": 1 }},
                    ""d"": {{ ""name"": ""d"", ""type"": ""float"", ""cType"": ""global"", ""value"": 0.5 }}
                }},
                ""notes"": {{}},
                ""assets"": {{}}
            }}";
        }
    }
}
