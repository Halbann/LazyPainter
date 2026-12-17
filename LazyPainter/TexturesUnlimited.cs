namespace LazyPainter;

internal static class TexturesUnlimited
{
    private static bool didCheck = false;

    public static bool loaded = false;
    public static bool correctVersion = false;

    public static void Check()
    {
        if (didCheck)
            return;

        didCheck = true;
        var dependency = new KSPAssemblyDependency("TexturesUnlimited", 1, 6, 4);
        AssemblyLoader.LoadedAssembly tuAssembly = null;

        foreach (var loadedAssembly in AssemblyLoader.loadedAssemblies)
        {
            if (loadedAssembly.name == "TexturesUnlimited")
            {
                tuAssembly = loadedAssembly;
                loaded = true;

                if ((loadedAssembly.versionMajor > dependency.versionMajor) || (loadedAssembly.versionMajor == dependency.versionMajor && (loadedAssembly.versionMinor > dependency.versionMinor || (loadedAssembly.versionMinor == dependency.versionMinor && loadedAssembly.versionRevision >= dependency.versionRevision))))
                {
                    correctVersion = true;
                    return;
                }
            }
        }

        string tuURL = @"https://github.com/KSPModStewards/TexturesUnlimited/releases";

        if (loaded)
        {
            string requiredVersion = $"{dependency.versionMajor}.{dependency.versionMinor}.{dependency.versionRevision}";
            string currentVersion = $"{tuAssembly.versionMajor}.{tuAssembly.versionMinor}.{tuAssembly.versionRevision}";

            UnityEngine.Debug.LogError($"[LazyPainter]: TexturesUnlimited version {requiredVersion} or higher is required, but version {currentVersion} is loaded. Please update TexturesUnlimited to the latest version from {tuURL}.");
        }
        else
            UnityEngine.Debug.LogError($"[LazyPainter]: TexturesUnlimited not found. Please install TexturesUnlimited from {tuURL}.");
    }
}
