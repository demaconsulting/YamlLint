// Copyright (c) DEMA Consulting
// 
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
// 
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
// 
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.

using DemaConsulting.YamlLint.Configuration;
using DemaConsulting.YamlLint.Verify.Cli;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace DemaConsulting.YamlLint.Verify.Python;

/// <summary>
///     One configuration that both linters run with: the library settings and the matching Python yamllint arguments.
/// </summary>
/// <param name="Name">The name shown in the reports: <c>default</c>, <c>relaxed</c>, <c>repo</c> or the file name.</param>
/// <param name="Settings">The settings of the library. The ignore patterns are removed: every file that is named is verified.</param>
/// <param name="PythonArguments">The arguments that select the same configuration in Python yamllint: <c>-d name</c> for a preset, <c>-d</c> with the text of a configuration file without its ignore patterns.</param>
/// <param name="PythonWorkingDirectory">The directory Python yamllint runs in, so that relative <c>extends</c> paths of a configuration file resolve; <see langword="null"/> for the current directory.</param>
internal sealed record ConfigChoice(string Name, YamlLintSettings Settings, IReadOnlyList<string> PythonArguments, string? PythonWorkingDirectory = null)
{
    /// <summary>
    ///     The name of the configuration that is the preset <c>default</c>.
    /// </summary>
    public const string DefaultName = "default";

    /// <summary>
    ///     The name of the configuration that is the preset <c>relaxed</c>.
    /// </summary>
    public const string RelaxedName = "relaxed";

    /// <summary>
    ///     The name of the configuration that is the <c>.yamllint.yaml</c> of the repository.
    /// </summary>
    public const string RepoName = "repo";

    /// <summary>
    ///     Gets the configurations that are verified when none is named.
    /// </summary>
    public static IReadOnlyList<string> DefaultSelection { get; } = [DefaultName, RelaxedName, RepoName];

    /// <summary>
    ///     Resolves the names that the command line gave.
    /// </summary>
    /// <param name="specs">The names or files; empty selects <see cref="DefaultSelection"/>. Must not be null.</param>
    /// <param name="baseDirectory">The directory that relative files and the repository configuration are resolved against. Must not be null.</param>
    /// <returns>The configurations, in the order given, without duplicates.</returns>
    /// <exception cref="UsageException">Thrown when a configuration file is missing or invalid.</exception>
    public static async Task<IReadOnlyList<ConfigChoice>> ResolveAsync(IReadOnlyList<string> specs, string baseDirectory)
    {
        ArgumentNullException.ThrowIfNull(specs);
        ArgumentNullException.ThrowIfNull(baseDirectory);
        var result = new List<ConfigChoice>();
        foreach (var spec in specs.Count == 0 ? DefaultSelection : specs)
        {
            var choice = await ResolveOneAsync(spec, baseDirectory);
            if (!result.Any(existing => string.Equals(existing.Name, choice.Name, StringComparison.OrdinalIgnoreCase)))
            {
                result.Add(choice);
            }
        }

        return result;
    }

    /// <summary>
    ///     Resolves one name or file.
    /// </summary>
    /// <param name="spec">The name or file.</param>
    /// <param name="baseDirectory">The directory that relative files are resolved against.</param>
    /// <returns>The configuration.</returns>
    /// <exception cref="UsageException">Thrown when the file is missing or invalid.</exception>
    private static async Task<ConfigChoice> ResolveOneAsync(string spec, string baseDirectory)
    {
        switch (spec.ToLowerInvariant())
        {
            case DefaultName:
                return new ConfigChoice(DefaultName, WithoutIgnore(YamlLintSettings.Default), ["-d", "default"]);
            case RelaxedName:
                return new ConfigChoice(RelaxedName, WithoutIgnore(YamlLintSettings.Relaxed), ["-d", "relaxed"]);
            case RepoName:
                return await LoadFileAsync(RepoName, Path.Combine(baseDirectory, ".yamllint.yaml"));
            default:
                var full = Path.GetFullPath(Path.Combine(baseDirectory, spec));
                return await LoadFileAsync(Path.GetFileName(full), full);
        }
    }

    /// <summary>
    ///     Loads a configuration file with the library.
    /// </summary>
    /// <param name="name">The name of the configuration.</param>
    /// <param name="path">The path of the file.</param>
    /// <returns>The configuration.</returns>
    /// <exception cref="UsageException">Thrown when the file is missing or invalid.</exception>
    private static async Task<ConfigChoice> LoadFileAsync(string name, string path)
    {
        var full = Path.GetFullPath(path);
        if (!File.Exists(full))
        {
            throw new UsageException($"The configuration file '{full}' does not exist.");
        }

        var loaded = await SettingsLoader.LoadFileAsync(full);
        if (loaded.Settings is null)
        {
            var reasons = string.Join("; ", loaded.Diagnostics.Select(static d => d.ToString()));
            throw new UsageException($"The configuration file '{full}' is not valid: {reasons}");
        }

        // Python yamllint skips named files that match the ignore patterns of the configuration, which would hide
        // every file of the corpus; the configuration is therefore passed as text without them
        return new ConfigChoice(name, WithoutIgnore(loaded.Settings), ["-d", WithoutIgnoreText(full)], Path.GetDirectoryName(full));
    }

    /// <summary>
    ///     Reads a configuration file and removes its <c>ignore</c> and <c>ignore-from-file</c> settings.
    /// </summary>
    /// <param name="path">The full path of the file.</param>
    /// <returns>The YAML text of the configuration without the ignore settings.</returns>
    /// <exception cref="UsageException">Thrown when the file cannot be read as a YAML mapping.</exception>
    internal static string WithoutIgnoreText(string path)
    {
        try
        {
            var stream = new YamlStream();
            using (var reader = new StreamReader(path))
            {
                stream.Load(reader);
            }

            if (stream.Documents.Count == 0 || stream.Documents[0].RootNode is not YamlMappingNode root)
            {
                return "{}";
            }

            foreach (var key in new[] { "ignore", "ignore-from-file" })
            {
                root.Children.Remove(new YamlScalarNode(key));
            }

            using var writer = new StringWriter();
            new YamlStream(new YamlDocument(root)).Save(writer, assignAnchors: false);
            return writer.ToString();
        }
        catch (Exception ex) when (ex is YamlException or IOException or ArgumentException)
        {
            throw new UsageException($"The configuration file '{path}' cannot be passed to yamllint: {ex.Message}");
        }
    }

    /// <summary>
    ///     Removes the ignore patterns, so that every named file is linted (as Python yamllint does for a named file).
    /// </summary>
    /// <param name="settings">The settings.</param>
    /// <returns>The settings without ignore patterns.</returns>
    private static YamlLintSettings WithoutIgnore(YamlLintSettings settings) => settings with { Ignore = null };
}
