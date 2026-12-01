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

namespace DemaConsulting.YamlLint.Configuration;

/// <summary>
///     The outcome of <see cref="SettingsResolver.ResolveAsync"/>: the settings that apply, the directory that
///     their ignore patterns are relative to, and the errors that prevent the settings.
/// </summary>
/// <remarks>
///     <para>
///         As with <see cref="SettingsLoadResult"/>, exactly one of <see cref="Settings"/> and a non-empty
///         <see cref="Diagnostics"/> is present: a configuration with an error is never partly applied.
///         <see cref="SettingsRoot"/> is always set, so a caller can pass it straight to
///         <c>LintFilesRequest.SettingsRoot</c> together with <see cref="Settings"/>.
///     </para>
///     <para>
///         The result is immutable and safe for concurrent use.
///     </para>
/// </remarks>
public sealed class SettingsResolveResult
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="SettingsResolveResult"/> class.
    /// </summary>
    /// <remarks>
    ///     Internal because only the resolver produces results.
    /// </remarks>
    /// <param name="load">The outcome of loading the configuration. Must not be <see langword="null"/>.</param>
    /// <param name="settingsRoot">The full path of the directory that the ignore patterns are relative to.</param>
    /// <param name="configFile">The path of the configuration file that was loaded, or <see langword="null"/> when none was.</param>
    internal SettingsResolveResult(SettingsLoadResult load, string settingsRoot, string? configFile)
    {
        Settings = load.Settings;
        Diagnostics = load.Diagnostics;
        SettingsRoot = settingsRoot;
        ConfigFile = configFile;
    }

    /// <summary>
    ///     Gets the settings that apply, or <see langword="null"/> when the configuration has errors.
    /// </summary>
    public YamlLintSettings? Settings { get; }

    /// <summary>
    ///     Gets the errors that were found, in the order of <see cref="SettingsLoadResult.Diagnostics"/>; empty when
    ///     the settings resolved.
    /// </summary>
    public IReadOnlyList<SettingsDiagnostic> Diagnostics { get; }

    /// <summary>
    ///     Gets the full path of the directory that the ignore patterns of the settings are relative to: the
    ///     directory of the configuration file when a file was used, otherwise the full path of the working
    ///     directory. Pass it as <c>LintFilesRequest.SettingsRoot</c>.
    /// </summary>
    public string SettingsRoot { get; }

    /// <summary>
    ///     Gets the path of the configuration file that was loaded: the explicit path as it was given, or the full
    ///     path of the file that the search found. <see langword="null"/> when the settings came from inline data or
    ///     from the defaults.
    /// </summary>
    public string? ConfigFile { get; }

    /// <summary>
    ///     Gets a value indicating whether the settings resolved without errors.
    /// </summary>
    public bool Succeeded => Settings is not null;
}
