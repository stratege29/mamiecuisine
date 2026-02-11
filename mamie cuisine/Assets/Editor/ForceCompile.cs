using UnityEditor;
using UnityEngine;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Simple test script to verify Editor compilation works.
    /// If you can see "Test Menu", compilation is working.
    /// </summary>
    public static class ForceCompile
    {
        [MenuItem("Test Menu/Compilation Check")]
        public static void CompilationCheck()
        {
            Debug.Log("✅ Unity Editor compilation is working!");
            EditorUtility.DisplayDialog("Success", "Unity can compile Editor scripts correctly!", "OK");
        }
    }
}
