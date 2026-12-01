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
///     Decides which configuration applies to a lint run, the way the <c>yamllint</c> tool does, and loads it.
/// </summary>
/// <remarks>
///     <para>
///         The order is: an explicit configuration file, else explicit configuration data (a preset name or YAML
///         text), else the nearest <c>.yamllint</c>, <c>.yamllint.yaml</c>, or <c>.yamllint.yml</c> of the working
///         directory or its parents (see <see cref="SettingsLocator"/>), else <see cref="YamlLintSettings.Default"/>.
///         The result also says which directory the ignore patterns are relative to, so that the settings and
///         <see cref="SettingsResolveResult.SettingsRoot"/> can be passed together to
///         <c>LintFilesRequest</c>.
///     </para>
///     <para>
///         Like <see cref="SettingsLoader"/>, the resolver returns configuration problems as
///         <see cref="SettingsDiagnostic"/> values instead of throwing them. Only invalid arguments and
///         cancellation throw. The class is stateless and safe for concurrent use. It reads the configuration
///         file, and the files that it extends, and writes nothing.
///     </para>
/// </remarks>
public static class SettingsResolver
{
    /// <summary>
    ///     Resolves and loads the configuration that applies to a working directory.
    /// </summary>
    /// <param name="workingDirectory">
    ///     The directory where a search for a configuration file starts, that relative paths in inline configuration
    ///     data are resolved against, and that is the settings root when no configuration file is used. A relative
    ///     path is resolved against the current directory. Must not be <see langword="null"/> or empty.
    /// </param>
    /// <param name="configFile">
    ///     The explicit configuration file, or <see langword="null"/> for none. A relative path is resolved against
    ///     the current directory of the process, as with <see cref="SettingsLoader.LoadFileAsync"/>; diagnostics
    ///     name the file as it is given here. When it is not <see langword="null"/> it wins over
    ///     <paramref name="configData"/> and over the search. Must not be empty.
    /// </param>
    /// <param name="configData">
    ///     The explicit configuration data, or <see langword="null"/> for none: a preset name (<c>default</c> or
    ///     <c>relaxed</c>) or YAML text, as <see cref="SettingsLoader.ParseConfigData"/> accepts it. Ignored when
    ///     <paramref name="configFile"/> is given. Diagnostics name the source <c>&lt;config-data&gt;</c>.
    /// </param>
    /// <param name="cancellationToken">A token that cancels the resolution before a file is read.</param>
    /// <returns>
    ///     A task that gives the settings and the settings root, or the diagnostics of the configuration; never
    ///     <see langword="null"/>. A configuration file that cannot be read is a diagnostic, not an exception.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="workingDirectory"/> is <see langword="null"/>. It is thrown by the call, not by the returned task.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="workingDirectory"/> or <paramref name="configFile"/> is empty. It is thrown by the call, not by the returned task.</exception>
    /// <exception cref="OperationCanceledException">Thrown, by the returned task, when <paramref name="cancellationToken"/> is canceled (it may be a <see cref="TaskCanceledException"/>).</exception>
    public static Task<SettingsResolveResult> ResolveAsync(
        string workingDirectory,
        string? configFile = null,
        string? configData = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(workingDirectory);
        if (configFile is not null)
        {
            ArgumentException.ThrowIfNullOrEmpty(configFile);
        }

        return ResolveCoreAsync(workingDirectory, configFile, configData, cancellationToken);
    }

    /// <summary>
    ///     Resolves the configuration after the arguments were validated.
    /// </summary>
    /// <param name="workingDirectory">The working directory.</param>
    /// <param name="configFile">The explicit file, or <see langword="null"/>.</param>
    /// <param name="configData">The explicit data, or <see langword="null"/>.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The result.</returns>
    private static async Task<SettingsResolveResult> ResolveCoreAsync(
        string workingDirectory,
        string? configFile,
        string? configData,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var fullWorkingDirectory = Path.GetFullPath(workingDirectory);

        // An explicit file wins
        if (configFile is not null)
        {
            return await LoadFileAsync(configFile, fullWorkingDirectory, cancellationToken).ConfigureAwait(false);
        }

        // Inline data is relative to the working directory
        if (configData is not null)
        {
            return new SettingsResolveResult(
                SettingsLoader.ParseConfigData(configData, fullWorkingDirectory),
                fullWorkingDirectory,
                null);
        }

        // Otherwise use the nearest configuration file, and fall back to the built-in defaults
        var found = SettingsLocator.Find(fullWorkingDirectory);
        return found is not null
            ? await LoadFileAsync(found, fullWorkingDirectory, cancellationToken).ConfigureAwait(false)
            : new SettingsResolveResult(new SettingsLoadResult(YamlLintSettings.Default, []), fullWorkingDirectory, null);
    }

    /// <summary>
    ///     Loads a configuration file; its directory becomes the settings root.
    /// </summary>
    /// <param name="path">The path of the file, as the diagnostics should name it.</param>
    /// <param name="fallbackRoot">The root to use in the unlikely case that the file has no directory.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The result.</returns>
    private static async Task<SettingsResolveResult> LoadFileAsync(
        string path,
        string fallbackRoot,
        CancellationToken cancellationToken)
    {
        var load = await SettingsLoader.LoadFileAsync(path, cancellationToken).ConfigureAwait(false);
        string root;
        try
        {
            root = Path.GetDirectoryName(Path.GetFullPath(path)) ?? fallbackRoot;
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            // The loader already reported the unusable path as a diagnostic
            root = fallbackRoot;
        }

        return new SettingsResolveResult(load, root, path);
    }
}
