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
///     The outcome of loading a configuration: the settings, or the errors that prevent them.
/// </summary>
/// <remarks>
///     Exactly one of the two is present: when <see cref="Diagnostics"/> has entries, <see cref="Settings"/>
///     is <see langword="null"/>, because a configuration with an error is never partly applied. The
///     diagnostics list every error that was found, not only the first. The result is immutable and safe for
///     concurrent use.
/// </remarks>
public sealed class SettingsLoadResult
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="SettingsLoadResult"/> class.
    /// </summary>
    /// <remarks>
    ///     Internal because only the loader produces results. When there are diagnostics the settings are
    ///     discarded, so a caller cannot use a half-valid configuration by mistake.
    /// </remarks>
    /// <param name="settings">The settings. Must not be <see langword="null"/> when there are no diagnostics.</param>
    /// <param name="diagnostics">The errors found. Must not be <see langword="null"/>.</param>
    internal SettingsLoadResult(YamlLintSettings? settings, IReadOnlyList<SettingsDiagnostic> diagnostics)
    {
        Diagnostics = [.. diagnostics];
        Settings = Diagnostics.Count == 0 ? settings : null;
    }

    /// <summary>
    ///     Gets the loaded settings, or <see langword="null"/> when the configuration has errors.
    /// </summary>
    public YamlLintSettings? Settings { get; }

    /// <summary>
    ///     Gets the errors that were found; empty when the configuration loaded.
    /// </summary>
    /// <remarks>
    ///     Errors of the configuration itself come first, ordered by line and column; errors found in the files
    ///     it extends follow.
    /// </remarks>
    public IReadOnlyList<SettingsDiagnostic> Diagnostics { get; }

    /// <summary>
    ///     Gets a value indicating whether the configuration loaded without errors.
    /// </summary>
    public bool Succeeded => Settings is not null;
}
