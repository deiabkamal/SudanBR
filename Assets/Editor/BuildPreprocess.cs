using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

// Safety net: if the scene was not generated on load, generate it right before the build starts.
public class BuildPreprocess : IPreprocessBuildWithReport
{
    public int callbackOrder => 0;

    public void OnPreprocessBuild(BuildReport report)
    {
        if (!System.IO.File.Exists("Assets/Generated/Khartoum_Prototype.unity"))
            BuildSetup.PreExport();
    }
}
