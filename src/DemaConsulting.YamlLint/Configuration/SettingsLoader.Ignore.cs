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

using DemaConsulting.YamlLint.FileSelection;
using YamlDotNet.RepresentationModel;

namespace DemaConsulting.YamlLint.Configuration;

/// <summary>
///     The part of <see cref="SettingsLoader"/> that reads the ignored paths, the YAML file patterns, and the
///     locale.
/// </summary>
public static partial class SettingsLoader
{
    /// <summary>
    ///     Reads the ignored paths of a mapping from its <c>ignore</c> or <c>ignore-from-file</c> key.
    /// </summary>
    /// <remarks>
    ///     Used for the top level of a configuration and for the mapping of a single rule, which both accept
    ///     the two keys, and which accept only one of them at a time.
    /// </remarks>
    /// <param name="mapping">The mapping that may hold the keys.</param>
    /// <param name="context">The source name, directory, and chain of the configuration.</param>
    /// <param name="own">Receives the errors.</param>
    /// <returns>The ignored paths, or <see langword="null"/> when the mapping gives none or they are in error.</returns>
    private static IgnorePatternSet? ReadIgnore(YamlMappingNode mapping, LoadContext context, List<SettingsDiagnostic> own)
    {
        YamlNode? patterns = null;
        YamlNode? files = null;
        YamlNode? patternsKey = null;
        YamlNode? filesKey = null;
        foreach (var (key, value) in mapping.Children)
        {
            switch (key)
            {
                case YamlScalarNode { Value: IgnoreKey }:
                    patterns = value;
                    patternsKey = key;
                    break;
                case YamlScalarNode { Value: IgnoreFromFileKey }:
                    files = value;
                    filesKey = key;
                    break;
            }
        }

        // The two forms are alternatives, as in yamllint; the key that comes second is the one in the way
        if (patterns is not null && files is not null)
        {
            var offending = filesKey!.Start.Index > patternsKey!.Start.Index ? filesKey : patternsKey;
            own.Add(At($"\"{IgnoreKey}\" and \"{IgnoreFromFileKey}\" cannot be used together", offending.Start, context.SourceName));
            return null;
        }

        if (patterns is not null)
        {
            return ReadIgnorePatterns(patterns, context, own);
        }

        return files is null ? null : ReadIgnoreFiles(files, context, own);
    }

    /// <summary>
    ///     Reads the <c>ignore</c> value: a block of patterns or a list of patterns.
    /// </summary>
    /// <param name="value">The value node.</param>
    /// <param name="context">The source name, directory, and chain of the configuration.</param>
    /// <param name="own">Receives the errors.</param>
    /// <returns>The patterns, or <see langword="null"/> when the value is in error.</returns>
    private static IgnorePatternSet? ReadIgnorePatterns(YamlNode value, LoadContext context, List<SettingsDiagnostic> own)
    {
        if (value is YamlScalarNode { Value: { } block } && IsText(value))
        {
            return IgnorePatternSet.Parse(block);
        }

        var items = ReadTextItems(value, context, own, $"\"{IgnoreKey}\" must be a string of patterns, one per line, or a list of patterns", requireList: false);
        return items is null ? null : IgnorePatternSet.Parse(items);
    }

    /// <summary>
    ///     Reads the <c>ignore-from-file</c> value: the path of a file of patterns or a list of such paths.
    /// </summary>
    /// <param name="value">The value node.</param>
    /// <param name="context">The source name, directory, and chain of the configuration.</param>
    /// <param name="own">Receives the errors.</param>
    /// <returns>The patterns of all the files, or <see langword="null"/> when the value or a file is in error.</returns>
    private static IgnorePatternSet? ReadIgnoreFiles(YamlNode value, LoadContext context, List<SettingsDiagnostic> own)
    {
        List<(string Text, YamlNode Node)>? paths = value is YamlScalarNode scalar && IsText(value)
            ? [(scalar.Value!, scalar)]
            : ReadTextNodes(value, context, own, $"\"{IgnoreFromFileKey}\" must be a file path or a list of file paths");
        if (paths is null)
        {
            return null;
        }

        // Read every file, so that all unreadable ones are reported
        var contents = new List<string>();
        var failed = false;
        foreach (var (path, node) in paths)
        {
            try
            {
                contents.Add(File.ReadAllText(Path.GetFullPath(path, context.BaseDirectory)));
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
            {
                own.Add(At($"cannot read the ignore file \"{path}\": {exception.Message}", node.Start, context.SourceName));
                failed = true;
            }
        }

        return failed ? null : IgnorePatternSet.Parse(contents);
    }

    /// <summary>
    ///     Reads the <c>yaml-files</c> value: a list of file patterns.
    /// </summary>
    /// <param name="value">The value node.</param>
    /// <param name="context">The source name, directory, and chain of the configuration.</param>
    /// <param name="own">Receives the errors.</param>
    /// <returns>The patterns, or <see langword="null"/> when the value is in error.</returns>
    private static IReadOnlyList<string>? ReadYamlFiles(YamlNode value, LoadContext context, List<SettingsDiagnostic> own) =>
        ReadTextItems(value, context, own, $"\"{YamlFilesKey}\" must be a list of file patterns", requireList: true);

    /// <summary>
    ///     Reads the <c>locale</c> value: the name of a locale.
    /// </summary>
    /// <param name="value">The value node.</param>
    /// <param name="context">The source name, directory, and chain of the configuration.</param>
    /// <param name="own">Receives the errors.</param>
    /// <returns>The locale name, or <see langword="null"/> when the value is in error.</returns>
    private static string? ReadLocale(YamlNode value, LoadContext context, List<SettingsDiagnostic> own)
    {
        // An empty quoted string means the system locale in yamllint, so it is accepted; a null, boolean, or number is not text
        if (value is YamlScalarNode { Value: { } text } && IsText(value))
        {
            return text;
        }

        own.Add(At($"\"{LocaleKey}\" must be text, such as en_US.UTF-8", value.Start, context.SourceName));
        return null;
    }

    /// <summary>
    ///     Reads a sequence of text values, or one text value when a list is not required.
    /// </summary>
    /// <param name="value">The value node.</param>
    /// <param name="context">The source name, directory, and chain of the configuration.</param>
    /// <param name="own">Receives the errors.</param>
    /// <param name="message">The message to report when the value has the wrong shape.</param>
    /// <param name="requireList">Whether a single text value is an error.</param>
    /// <returns>The texts, or <see langword="null"/> when the value is in error.</returns>
    private static List<string>? ReadTextItems(
        YamlNode value,
        LoadContext context,
        List<SettingsDiagnostic> own,
        string message,
        bool requireList)
    {
        if (!requireList && value is YamlScalarNode { Value: { } single } && IsText(value))
        {
            return [single];
        }

        var nodes = ReadTextNodes(value, context, own, message);
        return nodes is null ? null : [.. nodes.Select(n => n.Text)];
    }

    /// <summary>
    ///     Reads a sequence whose items must all be text, keeping the node of each item for error positions.
    /// </summary>
    /// <param name="value">The value node.</param>
    /// <param name="context">The source name, directory, and chain of the configuration.</param>
    /// <param name="own">Receives the errors.</param>
    /// <param name="message">The message to report when the value or an item has the wrong shape.</param>
    /// <returns>The items, or <see langword="null"/> when the value or an item is in error.</returns>
    private static List<(string Text, YamlNode Node)>? ReadTextNodes(
        YamlNode value,
        LoadContext context,
        List<SettingsDiagnostic> own,
        string message)
    {
        if (value is not YamlSequenceNode sequence)
        {
            own.Add(At(message, value.Start, context.SourceName));
            return null;
        }

        // Report every bad item, not only the first
        var items = new List<(string, YamlNode)>();
        var failed = false;
        foreach (var item in sequence.Children)
        {
            if (item is YamlScalarNode { Value: { } text } && IsText(item))
            {
                items.Add((text, item));
            }
            else
            {
                own.Add(At(message, item.Start, context.SourceName));
                failed = true;
            }
        }

        return failed ? null : items;
    }
}
