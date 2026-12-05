using System.Collections.Generic;
using Arcweave.Project;
using NUnit.Framework;
using AWProject = Arcweave.Project.Project;
using AWComponent = Arcweave.Project.Component;

namespace Arcweave.Tests
{
    ///<summary>Double variables must survive SaveVariables / LoadVariables exactly, since Arcscript compares numbers exactly.</summary>
    public class DoubleRoundTripTests
    {
        private static AWProject MakeProject(double value)
        {
            var globals = new List<Variable> { new Variable("d-id", "d", value) };
            return new AWProject("Doubles", new Element(), new List<Board>(), new List<AWComponent>(), globals);
        }

        [TestCase(0.1 + 0.2, TestName = "SumOfTenthsRoundTrips")]
        [TestCase(1.0 / 3.0, TestName = "OneThirdRoundTrips")]
        [TestCase(double.Epsilon, TestName = "EpsilonRoundTrips")]
        [TestCase(double.MaxValue, TestName = "MaxValueRoundTrips")]
        [TestCase(-123456.789012345678, TestName = "NegativeRoundTrips")]
        public void SaveAndLoadPreservesDoubleExactly(double value)
        {
            var project = MakeProject(value);
            var save = project.SaveVariables();

            project.SetVariable("d", 0.0);
            project.LoadVariables(save);

            Assert.That((double)project.GetVariable("d").Value, Is.EqualTo(value));
        }

        [Test]
        public void SnapshotSaveKeepsCapturedDoubleExactly()
        {
            var project = MakeProject(0.1 + 0.2);
            var snapshot = new StateSnapshot();
            project.CaptureState(snapshot);

            // The save must use the captured value, not the live one.
            project.SetVariable("d", 0.0);
            var save = project.SaveVariables(snapshot);
            project.LoadVariables(save);

            Assert.That((double)project.GetVariable("d").Value, Is.EqualTo(0.1 + 0.2));
        }

        [Test]
        public void VariableSerializationKeepsDoubleExactly()
        {
            var variable = new Variable("d-id", "d", 0.1 + 0.2);
            variable.OnBeforeSerialize();

            variable.Value = 0.0;
            variable.DefaultValue = 0.0;
            variable.OnAfterDeserialize();

            Assert.That((double)variable.Value, Is.EqualTo(0.1 + 0.2));
            Assert.That((double)variable.DefaultValue, Is.EqualTo(0.1 + 0.2));
        }

        [Test]
        public void SaveWritesSeventeenSignificantDigits()
        {
            var save = MakeProject(0.1 + 0.2).SaveVariables();
            StringAssert.Contains("0.30000000000000004", save);
        }
    }
}
