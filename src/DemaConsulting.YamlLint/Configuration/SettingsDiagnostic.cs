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
///     One configuration error found while loading a configuration.
/// </summary>
/// <remarks>
///     Configuration problems are returned as data rather than thrown, so that a caller such as the
///     command-line tool can print every problem in one uniform format. Every diagnostic describes an error:
///     a configuration with any diagnostic produces no settings. Positions are 1-based. Instances are
///     immutable and safe for concurrent use.
/// </remarks>
public sealed class SettingsDiagnostic
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="SettingsDiagnostic"/> class.
    /// </summary>
    /// <remarks>
    ///     Internal because only the loader produces diagnostics; consumers only read them.
    /// </remarks>
    /// <param name="message">The description of the problem. Must not be <see langword="null"/>.</param>
    /// <param name="filePath">The path or source name of the configuration the problem was found in, or <see langword="null"/>.</param>
    /// <param name="line">The 1-based line of the problem, or <see langword="null"/> when it has no position.</param>
    /// <param name="column">The 1-based column of the problem, or <see langword="null"/> when it has no position.</param>
    internal SettingsDiagnostic(string message, string? filePath, int? line, int? column)
    {
        Message = message;
        FilePath = filePath;
        Line = line;
        Column = column;
    }

    /// <summary>
    ///     Gets the description of the problem, which names the offending key, value, or rule where relevant.
    /// </summary>
    public string Message { get; }

    /// <summary>
    ///     Gets the path or source name of the configuration the problem was found in, or <see langword="null"/>
    ///     when no name was supplied.
    /// </summary>
    /// <remarks>
    ///     The name is exactly the one that was passed in, not a full path: the <c>path</c> given to
    ///     <c>SettingsLoader.LoadFileAsync</c> (so a relative path stays relative), the <c>sourceName</c> given to
    ///     <c>SettingsLoader.Parse</c>, <c>&lt;config-data&gt;</c> for <c>SettingsLoader.ParseConfigData</c>, and, with
    ///     <c>SettingsResolver</c>, the explicit <c>configFile</c> as given or the full path of the file that the
    ///     search found. A problem in a file that the configuration extends names that file by its full path.
    /// </remarks>
    public string? FilePath { get; }

    /// <summary>
    ///     Gets the 1-based line of the problem, or <see langword="null"/> when it has no position (for
    ///     example, when a file cannot be read).
    /// </summary>
    public int? Line { get; }

    /// <summary>
    ///     Gets the 1-based column of the problem, or <see langword="null"/> when it has no position.
    /// </summary>
    public int? Column { get; }

    /// <summary>
    ///     Formats the diagnostic in the compiler style <c>file(line,column): error: message</c>.
    /// </summary>
    /// <remarks>
    ///     Editors, build servers, and CI log parsers understand this style, so a configuration error becomes
    ///     clickable without any tool-specific integration. Parts that are unknown are left out: without a
    ///     position the location is the file alone, without a file it is the position alone, and with neither
    ///     the message stands after <c>error:</c>.
    /// </remarks>
    /// <returns>The formatted diagnostic.</returns>
    public override string ToString()
    {
        // Build the location from whichever parts are known
        var location = FilePath ?? string.Empty;
        if (Line is not null && Column is not null)
        {
            location += $"({Line},{Column})";
        }

        return location.Length == 0 ? $"error: {Message}" : $"{location}: error: {Message}";
    }
}
