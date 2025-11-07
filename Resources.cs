// Copyright (c) Microsoft. All rights reserved.

namespace WorkflowWithBranchingLogic;

/// <summary>
/// Resource helper to load resources.
/// </summary>
internal static class Resources
{
    private const string ResourceFolder = "Resources";

    public static string Read(string fileName)
    {
        // Get the project root directory
        var baseDir = AppContext.BaseDirectory;
        // Go up to the project root (assuming bin/Debug/net9.0)
        var projectRoot = Path.GetFullPath(Path.Combine(baseDir, "..", "..", ".."));
        var resourcePath = Path.Combine(projectRoot, ResourceFolder, fileName);
        return File.ReadAllText(resourcePath);
    }
}