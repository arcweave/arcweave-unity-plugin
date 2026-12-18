using System.Collections.Generic;
using System.Linq;
using Arcweave.Project;
using NUnit.Framework;
using AWProject = Arcweave.Project.Project;
using AWComponent = Arcweave.Project.Component;

namespace Arcweave.Tests
{
    ///<summary>Arcscript does not keep the declared types of variables, so values are converted to them when stored.</summary>
    public class VariableTypeTests
    {
        [TestCase("d-id", 5, 5.0, TestName = "IntegerForAFloatVariableBecomesADouble")]
        [TestCase("n-id", 3.0, 3, TestName = "WholeDoubleForAnIntegerVariableBecomesAnInt")]
        [TestCase("n-id", 2.5, 2.5, TestName = "FractionalDoubleForAnIntegerVariableIsKept")]
        [TestCase("s-id", 5, "5", TestName = "IntegerForAStringVariableBecomesAString")]
        [TestCase("b-id", "true", true, TestName = "TextForABooleanVariableBecomesABool")]
        public void SetVariableByIdConvertsToTheDeclaredType(string id, object value, object expected)
        {
            var project = MakeProject();

            Assert.That(project.SetVariableById(id, value), Is.True);

            var stored = project.GetAllVariables().Single(variable => variable.Id == id).Value;
            Assert.That(stored, Is.TypeOf(expected.GetType()));
            Assert.That(stored, Is.EqualTo(expected));
        }

        [Test]
        public void SetVariableConvertsToTheDeclaredType()
        {
            var project = MakeProject();

            Assert.That(project.SetVariable("d", 5), Is.True);

            Assert.That(project.GetVariable("d").Value, Is.TypeOf<double>());
        }

        [Test]
        public void IntegerAssignedToAFloatVariableCanBeRoundedInTheNextElement()
        {
            var project = MakeStory("<pre><code>d = 5</code></pre>", "<pre><code>x = round(d)</code></pre>");

            PlayFromAToB(project);

            Assert.That(project.GetVariable("d").Value, Is.TypeOf<double>());
            Assert.That(project.GetVariable("x").Value, Is.EqualTo(5));
        }

        [Test]
        public void DivisionAssignedToAnIntegerVariableCanBeRolledInTheNextElement()
        {
            // Division always gives a double, 2.0 here.
            var project = MakeStory("<pre><code>n = n / 2</code></pre>", "<pre><code>x = roll(n)</code></pre>");

            PlayFromAToB(project);

            Assert.That(project.GetVariable("n").Value, Is.EqualTo(2).And.TypeOf<int>());
            Assert.That(project.GetVariable("x").Value, Is.InRange(1, 2));
        }

        [Test]
        public void DivisionInAConnectionLabelCanBeRoundedInTheNextElement()
        {
            var project = MakeStory("", "<pre><code>x = round(n)</code></pre>", "<pre><code>n = n / 2</code></pre>");

            PlayFromAToB(project);

            Assert.That(project.GetVariable("n").Value, Is.EqualTo(2).And.TypeOf<int>());
            Assert.That(project.GetVariable("x").Value, Is.EqualTo(2));
        }

        // Setting Variable.Value directly does not convert the value to the declared type.
        [TestCase("d", 5, "round(d)", 5, TestName = "RoundAcceptsAnInt")]
        [TestCase("d", 5.0, "round(d)", 5, TestName = "RoundAcceptsAWholeDouble")]
        [TestCase("d", 4.6, "round(d)", 5, TestName = "RoundAcceptsAFractionalDouble")]
        [TestCase("n", 1, "roll(n)", 1, TestName = "RollAcceptsAnInt")]
        [TestCase("n", 1.0, "roll(n)", 1, TestName = "RollAcceptsAWholeDouble")]
        [TestCase("n", 3, "roll(1, n)", 3, TestName = "RollAcceptsAnIntNumberOfRolls")]
        [TestCase("n", 3.0, "roll(1, n)", 3, TestName = "RollAcceptsAWholeDoubleNumberOfRolls")]
        public void RoundAndRollAcceptValuesSetDirectly(string name, object value, string call, int expected)
        {
            var project = MakeStory("", $"<pre><code>x = {call}</code></pre>");
            project.GetVariable(name).Value = value;

            project.Boards.Single().ElementWithID("b").RunContentScript();

            Assert.That(project.GetVariable("x").Value, Is.EqualTo(expected).And.TypeOf<int>());
        }

        [Test]
        public void RollRejectsAFractionalDouble()
        {
            var project = MakeStory("", "<pre><code>x = roll(n)</code></pre>");
            project.GetVariable("n").Value = 2.5;

            var exception = Assert.Catch(() => project.Boards.Single().ElementWithID("b").RunContentScript());

            Assert.That(exception.InnerException, Is.TypeOf<System.InvalidOperationException>());
        }

        [Test]
        public void FractionalDivisionAssignedToAnIntegerVariableSurvivesSaveAndLoad()
        {
            var project = MakeStory("<pre><code>n = 5 / 2</code></pre>", "");
            project.Boards.Single().ElementWithID("a").RunContentScript();
            var snapshot = new StateSnapshot();
            project.CaptureState(snapshot);

            // The player saves from a snapshot, other code may save the live values.
            foreach (var save in new[] { project.SaveVariables(), project.SaveVariables(snapshot) })
            {
                project.ResetVariablesToDefaultValues();
                project.LoadVariables(save);

                Assert.That(project.GetVariable("n").Value, Is.EqualTo(2.5).And.TypeOf<double>());
            }
        }

        [TestCase("n-id", 2.5f, 2.5, TestName = "FractionalFloatInAnIntegerVariableLoadsAsADouble")]
        [TestCase("n-id", 3.0, 3, TestName = "WholeDoubleInAnIntegerVariableLoadsAsAnInt")]
        [TestCase("n-id", "text", "text", TestName = "TextInAnIntegerVariableLoadsAsText")]
        [TestCase("d-id", 5, 5.0, TestName = "IntInAFloatVariableLoadsAsADouble")]
        [TestCase("d-id", 1.5f, 1.5, TestName = "FloatInAFloatVariableLoadsAsADouble")]
        [TestCase("s-id", 5, "5", TestName = "IntInAStringVariableLoadsAsText")]
        public void ValuesOfAnotherTypeSurviveSaveAndLoad(string id, object value, object expected)
        {
            var project = MakeProject();
            var variable = project.GetAllVariables().Single(candidate => candidate.Id == id);
            variable.Value = value;

            var save = project.SaveVariables();
            project.ResetVariablesToDefaultValues();
            project.LoadVariables(save);

            Assert.That(variable.Value, Is.TypeOf(expected.GetType()));
            Assert.That(variable.Value, Is.EqualTo(expected));
        }

        ///<summary>Runs a's content, lists its options and follows the path to b like the player does, then runs b's content.</summary>
        private static void PlayFromAToB(AWProject project)
        {
            var board = project.Boards.Single();
            board.ElementWithID("a").RunContentScript();
            var options = board.ElementWithID("a").GetOptions();
            options.Paths.Single().ExecuteAppendedConnectionLabels();
            Assert.DoesNotThrow(board.ElementWithID("b").RunContentScript);
        }

        private static AWProject MakeProject()
        {
            var globals = new List<Variable>
            {
                new Variable("d-id", "d", 0.5),
                new Variable("n-id", "n", 1),
                new Variable("s-id", "s", "text"),
                new Variable("b-id", "b", false),
            };
            return new AWProject("Types", new Element(), new List<Board>(), new List<AWComponent>(), globals);
        }

        ///<summary>Element a, with an output to element b. Float d is 0.5, integers n and x are 4 and 0.</summary>
        private static AWProject MakeStory(string aContent, string bContent, string label = "")
        {
            var json = $@"{{
                ""name"": ""Variable Types Test"",
                ""startingElement"": ""a"",
                ""boards"": {{ ""main"": {{ ""name"": ""Main"", ""elements"": [""a"", ""b""] }} }},
                ""elements"": {{
                    ""a"": {{ ""x"": 0, ""y"": 0, ""title"": ""A"", ""content"": ""{aContent}"", ""theme"": ""default"", ""outputs"": [""a-to-b""] }},
                    ""b"": {{ ""x"": 200, ""y"": 0, ""title"": ""B"", ""content"": ""{bContent}"", ""theme"": ""default"" }}
                }},
                ""branches"": {{}},
                ""jumpers"": {{}},
                ""conditions"": {{}},
                ""connections"": {{
                    ""a-to-b"": {{ ""sourceid"": ""a"", ""sourceType"": ""elements"", ""targetid"": ""b"", ""targetType"": ""elements"", ""label"": ""{label}"" }}
                }},
                ""components"": {{}},
                ""attributes"": {{}},
                ""variables"": {{
                    ""d"": {{ ""name"": ""d"", ""type"": ""float"", ""cType"": ""global"", ""value"": 0.5 }},
                    ""n"": {{ ""name"": ""n"", ""type"": ""integer"", ""cType"": ""global"", ""value"": 4 }},
                    ""x"": {{ ""name"": ""x"", ""type"": ""integer"", ""cType"": ""global"", ""value"": 0 }}
                }},
                ""notes"": {{}},
                ""assets"": {{}}
            }}";
            var project = new ProjectMaker(json, null).MakeProject();
            project.Initialize();
            return project;
        }
    }
}
