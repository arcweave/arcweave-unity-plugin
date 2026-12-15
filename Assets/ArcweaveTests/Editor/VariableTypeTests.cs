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

        ///<summary>Runs a's content, lists its options like the player does, then runs b's content.</summary>
        private static void PlayFromAToB(AWProject project)
        {
            var board = project.Boards.Single();
            board.ElementWithID("a").RunContentScript();
            board.ElementWithID("a").GetOptions();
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
        private static AWProject MakeStory(string aContent, string bContent)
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
                    ""a-to-b"": {{ ""sourceid"": ""a"", ""sourceType"": ""elements"", ""targetid"": ""b"", ""targetType"": ""elements"" }}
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
