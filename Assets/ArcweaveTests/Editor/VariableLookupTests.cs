using System.Collections.Generic;
using System.Linq;
using Arcweave.Interpreter.INodes;
using Arcweave.Project;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using AWProject = Arcweave.Project.Project;
using AWComponent = Arcweave.Project.Component;

namespace Arcweave.Tests
{
    ///<summary>Variables are found by id in the project's current lists, also after some were added, removed, renamed or replaced.</summary>
    public class VariableLookupTests
    {
        private List<Variable> globals;
        private Board board;
        private AWProject project;

        [SetUp]
        public void SetUp()
        {
            globals = new List<Variable> { new Variable("a-id", "a", 1) };
            board = new Board("board-id", "Board", "board", new List<INode>());
            project = new AWProject("Lookup", new Element(), new List<Board> { board }, new List<AWComponent>(), globals);
        }

        [Test]
        public void VariablesAddedAfterTheFirstLookupAreFoundById()
        {
            Assert.That(project.SetVariableById("a-id", 2), Is.True);

            globals.Add(new Variable("b-id", "b", 1));
            board.AddVariable(new Variable("c-id", "c", 1));

            Assert.That(project.SetVariableById("b-id", 3), Is.True);
            Assert.That(project.SetVariableById("c-id", 4), Is.True);
            Assert.That(project.GetAllVariables().Select(variable => variable.Value), Is.EqualTo(new object[] { 2, 3, 4 }));
        }

        [Test]
        public void RemovedVariableIsNotFoundById()
        {
            Assert.That(project.SetVariableById("a-id", 2), Is.True);

            globals.RemoveAt(0);

            LogAssert.Expect(LogType.Error, "Variable with ID 'a-id' not found.");
            Assert.That(project.SetVariableById("a-id", 5), Is.False);
        }

        [Test]
        public void VariableReplacedInItsListIsFound()
        {
            Assert.That(project.SetVariableById("a-id", 2), Is.True);

            var replacement = new Variable("z-id", "z", 1);
            globals[0] = replacement;

            Assert.That(project.GetAllVariables(), Is.EqualTo(new[] { replacement }));
            Assert.That(project.SetVariableById("z-id", 3), Is.True);
            Assert.That(replacement.Value, Is.EqualTo(3));
            LogAssert.Expect(LogType.Error, "Variable with ID 'a-id' not found.");
            Assert.That(project.SetVariableById("a-id", 4), Is.False);
        }

        [Test]
        public void VariableReplacedByOneWithTheSameIdIsUpdated()
        {
            var original = globals[0];
            Assert.That(project.SetVariableById("a-id", 2), Is.True);

            var replacement = new Variable("a-id", "a", 1);
            globals[0] = replacement;

            Assert.That(project.SetVariableById("a-id", 3), Is.True);
            Assert.That(replacement.Value, Is.EqualTo(3));
            Assert.That(original.Value, Is.EqualTo(2));
        }

        [Test]
        public void LoadVariablesUpdatesAVariableReplacedByOneWithTheSameId()
        {
            Assert.That(project.SetVariableById("a-id", 2), Is.True);
            var save = project.SaveVariables();

            var replacement = new Variable("a-id", "a", 1);
            globals[0] = replacement;
            project.LoadVariables(save);

            Assert.That(replacement.Value, Is.EqualTo(2));
        }

        [Test]
        public void LoadVariablesSkipsRemovedVariablesAndLoadsTheOthers()
        {
            var kept = new Variable("b-id", "b", 5);
            globals.Add(kept);
            var save = project.SaveVariables();

            globals.RemoveAt(0);
            kept.Value = 1;
            LogAssert.Expect(LogType.Error, "Variable with ID 'a-id' not found.");
            project.LoadVariables(save);

            Assert.That(kept.Value, Is.EqualTo(5));
        }

        [Test]
        public void RenamedVariableIsFoundByItsNewIdOnly()
        {
            Assert.That(project.SetVariableById("a-id", 2), Is.True);

            globals[0].Id = "renamed-id";

            LogAssert.Expect(LogType.Error, "Variable with ID 'a-id' not found.");
            Assert.That(project.SetVariableById("a-id", 5), Is.False);
            Assert.That(project.SetVariableById("renamed-id", 4), Is.True);
            Assert.That(globals[0].Value, Is.EqualTo(4));
        }

        [Test]
        public void RemovedVariablesAreNoLongerEnumerated()
        {
            globals.Add(new Variable("b-id", "b", 1));
            Assert.That(project.GetAllVariables().Count(), Is.EqualTo(2));

            globals.RemoveAt(0);

            Assert.That(project.GetAllVariables().Select(variable => variable.Id), Is.EqualTo(new[] { "b-id" }));
        }
    }
}
