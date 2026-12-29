using System.Collections;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Arcweave.Tests
{
    ///<summary>A failed ImportProject logs an error with the exception's type and stack trace, not only its message.</summary>
    public class ImportErrorTests
    {
        private const double TimeoutSeconds = 30;

        [UnityTest]
        public IEnumerator FailedImportLogsTheWholeException()
        {
            var asset = ScriptableObject.CreateInstance<ArcweaveProjectAsset>();
            try
            {
                // The stack trace names the method that threw
                LogAssert.Expect(LogType.Error, new Regex(
                    @"^Arcweave project import failed: System\.InvalidOperationException: Importing from json requires a Project JSON File\.(.|\n)*ImportProjectInternalAsync"));
                asset.importSource = ArcweaveProjectAsset.ImportSource.FromJson;
                var callbacks = 0;
                string error = null;
                asset.ImportProject(() => callbacks++, OnError);

                void OnError(string message)
                {
                    callbacks++;
                    error = message;
                }

                var deadline = EditorApplication.timeSinceStartup + TimeoutSeconds;
                while ( callbacks == 0 )
                {
                    if ( EditorApplication.timeSinceStartup > deadline )
                    {
                        Assert.Fail("Timed out waiting for the import.");
                    }
                    yield return null;
                }

                Assert.That(callbacks, Is.EqualTo(1));
                Assert.That(error, Is.EqualTo("Importing from json requires a Project JSON File."));
            }
            finally
            {
                Object.DestroyImmediate(asset);
            }
        }
    }
}
