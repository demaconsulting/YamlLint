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

using System.Text.RegularExpressions;
using DemaConsulting.YamlLint.FileSelection;
using DemaConsulting.YamlLint.Rules;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace DemaConsulting.YamlLint.Configuration;

/// <summary>
///     Loads yamllint-format configuration into <see cref="YamlLintSettings"/>, reporting every error with
///     its file, line, and column.
/// </summary>
/// <remarks>
///     <para>
///         A configuration is a YAML mapping with the keys <c>extends</c>, <c>rules</c>, <c>ignore</c> or
///         <c>ignore-from-file</c>, <c>yaml-files</c>, and <c>locale</c>. <c>extends</c> names a preset
///         (<c>default</c> or <c>relaxed</c>) or another configuration file, relative to the file that extends
///         it; a file that is already being loaded is reported as a cycle. A configuration that does not extend
///         anything starts with no rule enabled, as in yamllint. An empty file is a valid configuration that
///         enables nothing. Any other top-level key, an unknown rule name, and an invalid option of an
///         implemented rule are errors; the options of a rule that this version does not implement are accepted
///         without validation. All errors of a configuration are collected and returned together.
///     </para>
///     <para>
///         The loader never throws for a problem with the configuration: errors are returned as
///         <see cref="SettingsDiagnostic"/> values. All methods are stateless and safe for concurrent use.
///         <see cref="Parse"/> and <see cref="ParseConfigData"/> are synchronous and not cancelable; they read
///         files only when the configuration uses <c>extends</c> with a file or <c>ignore-from-file</c>.
///         <see cref="LoadFileAsync"/> observes its cancellation token before it reads the file.
///     </para>
/// </remarks>
public static partial class SettingsLoader
{
    /// <summary>
    ///     The top-level key that names the configuration to extend.
    /// </summary>
    private const string ExtendsKey = "extends";

    /// <summary>
    ///     The top-level key that holds the rule settings.
    /// </summary>
    private const string RulesKey = "rules";

    /// <summary>
    ///     The key that lists ignored paths, at the top level and in a rule.
    /// </summary>
    private const string IgnoreKey = "ignore";

    /// <summary>
    ///     The key that names files with ignored paths, at the top level and in a rule.
    /// </summary>
    private const string IgnoreFromFileKey = "ignore-from-file";

    /// <summary>
    ///     The top-level key that lists the YAML file patterns.
    /// </summary>
    private const string YamlFilesKey = "yaml-files";

    /// <summary>
    ///     The top-level key that sets the locale.
    /// </summary>
    private const string LocaleKey = "locale";

    /// <summary>
    ///     The source name that diagnostics use for configuration data given as text.
    /// </summary>
    private const string ConfigDataName = "<config-data>";

    /// <summary>
    ///     The character that a decoder leaves at the start of text when a byte order mark was not consumed.
    /// </summary>
    private const char ByteOrderMark = (char)0xFEFF;

    /// <summary>
    ///     The keys that a configuration may have, for the message about an unknown key.
    /// </summary>
    private static readonly string KnownKeys =
        $"{ExtendsKey}, {RulesKey}, {IgnoreKey}, {IgnoreFromFileKey}, {YamlFilesKey}, {LocaleKey}";

    /// <summary>
    ///     Maps the text of a configuration to settings, or to the errors that prevent them.
    /// </summary>
    /// <remarks>
    ///     Reads files only for <c>extends</c> with a file path and for <c>ignore-from-file</c>. Synchronous
    ///     and not cancelable. Thread-safe.
    /// </remarks>
    /// <param name="yaml">The text of the configuration. Must not be <see langword="null"/>.</param>
    /// <param name="sourceName">The name that diagnostics report, normally the file path; <see langword="null"/> for none.</param>
    /// <param name="baseDirectory">
    ///     The directory against which the paths in <c>extends</c> and <c>ignore-from-file</c> are resolved;
    ///     the current directory when <see langword="null"/>.
    /// </param>
    /// <returns>The settings, or the diagnostics; never <see langword="null"/>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="yaml"/> is <see langword="null"/>.</exception>
    public static SettingsLoadResult Parse(string yaml, string? sourceName = null, string? baseDirectory = null)
    {
        ArgumentNullException.ThrowIfNull(yaml);
        return Run(yaml, new LoadContext(sourceName, ResolveDirectory(baseDirectory), []));
    }

    /// <summary>
    ///     Maps configuration data, as the <c>--config-data</c> option of yamllint gives it, to settings.
    /// </summary>
    /// <remarks>
    ///     The data is either the name of a preset (<c>default</c> or <c>relaxed</c>, ignoring surrounding
    ///     white space) or YAML text such as <c>{extends: relaxed, rules: {line-length: {max: 120}}}</c>.
    ///     Diagnostics name the source <c>&lt;config-data&gt;</c>. Thread-safe.
    /// </remarks>
    /// <param name="data">The preset name or the YAML text. Must not be <see langword="null"/>.</param>
    /// <param name="baseDirectory">The directory for relative paths; the current directory when <see langword="null"/>.</param>
    /// <returns>The settings, or the diagnostics; never <see langword="null"/>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="data"/> is <see langword="null"/>.</exception>
    public static SettingsLoadResult ParseConfigData(string data, string? baseDirectory = null)
    {
        ArgumentNullException.ThrowIfNull(data);

        // A bare preset name is the common case and needs no parsing
        var preset = Presets.Find(data.Trim());
        return preset is not null
            ? new SettingsLoadResult(preset, [])
            : Parse(data, ConfigDataName, baseDirectory);
    }

    /// <summary>
    ///     Reads a configuration file and maps it to settings, or to the errors that prevent them.
    /// </summary>
    /// <remarks>
    ///     A missing or unreadable file is reported as a diagnostic that names the file and has no position,
    ///     so that callers handle every configuration failure the same way. Only a null or empty path and
    ///     cancellation are thrown. Paths in the file are resolved against the directory of the file.
    ///     Reads the file and any files that it extends; writes nothing. Thread-safe.
    /// </remarks>
    /// <param name="path">The path of the configuration file. Must not be <see langword="null"/> or empty.</param>
    /// <param name="cancellationToken">A token that cancels the read of the file.</param>
    /// <returns>The settings, or the diagnostics; never <see langword="null"/>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="path"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="path"/> is empty.</exception>
    /// <exception cref="OperationCanceledException">Thrown when <paramref name="cancellationToken"/> is canceled.</exception>
    public static async Task<SettingsLoadResult> LoadFileAsync(string path, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);

        // Read the whole file; byte order marks are honored by the reader
        string yaml;
        string fullPath;
        try
        {
            fullPath = Path.GetFullPath(path);
            yaml = await File.ReadAllTextAsync(fullPath, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
        {
            // An unreadable file has no position, so the diagnostic only names the file
            return new SettingsLoadResult(null, [new SettingsDiagnostic($"cannot read configuration file: {exception.Message}", path, null, null)]);
        }

        return Run(yaml, new LoadContext(path, Path.GetDirectoryName(fullPath)!, [fullPath]));
    }

    /// <summary>
    ///     Loads one configuration text and wraps the outcome.
    /// </summary>
    /// <param name="yaml">The text of the configuration.</param>
    /// <param name="context">The source name, directory, and chain of the configuration.</param>
    /// <returns>The result.</returns>
    private static SettingsLoadResult Run(string yaml, LoadContext context)
    {
        var diagnostics = new List<SettingsDiagnostic>();
        var settings = LoadDocument(yaml, context, diagnostics);
        return new SettingsLoadResult(settings, diagnostics);
    }

    /// <summary>
    ///     Loads one configuration text, appending its errors to a list: its own errors in position order, then
    ///     the errors of the configurations that it extends.
    /// </summary>
    /// <param name="yaml">The text of the configuration.</param>
    /// <param name="context">The source name, directory, and chain of the configuration.</param>
    /// <param name="diagnostics">The list that receives the errors.</param>
    /// <returns>The settings; meaningful only when no errors were added.</returns>
    private static YamlLintSettings LoadDocument(string yaml, LoadContext context, List<SettingsDiagnostic> diagnostics)
    {
        var own = new List<SettingsDiagnostic>();
        var inherited = new List<SettingsDiagnostic>();
        var settings = MapDocument(yaml, context, own, inherited);

        // Sort by position (stable, so errors at one position keep their order); extended files follow
        diagnostics.AddRange(own.OrderBy(d => d.Line ?? 0).ThenBy(d => d.Column ?? 0));
        diagnostics.AddRange(inherited);
        return settings;
    }

    /// <summary>
    ///     Parses the YAML of a configuration and maps its mapping to settings.
    /// </summary>
    /// <param name="yaml">The text of the configuration.</param>
    /// <param name="context">The source name, directory, and chain of the configuration.</param>
    /// <param name="own">Receives the errors of this configuration.</param>
    /// <param name="inherited">Receives the errors of the configurations that this one extends.</param>
    /// <returns>The settings; meaningful only when no errors were added.</returns>
    private static YamlLintSettings MapDocument(
        string yaml,
        LoadContext context,
        List<SettingsDiagnostic> own,
        List<SettingsDiagnostic> inherited)
    {
        // An empty file, or a file with only comments or a null document, enables nothing
        var root = ReadRoot(yaml, context, own);
        if (root is null)
        {
            return new YamlLintSettings();
        }

        // Extends comes first because every other key is applied on top of it
        var baseSettings = new YamlLintSettings();
        foreach (var (key, value) in root.Children)
        {
            if (key is YamlScalarNode { Value: ExtendsKey })
            {
                baseSettings = ResolveExtends(value, context, own, inherited);
            }
        }

        return SettingsOverlay.Apply(baseSettings, MapLayer(root, context, own));
    }

    /// <summary>
    ///     Reads the top-level mapping of a configuration text.
    /// </summary>
    /// <param name="yaml">The text of the configuration.</param>
    /// <param name="context">The source name, directory, and chain of the configuration.</param>
    /// <param name="own">Receives the errors.</param>
    /// <returns>The mapping, or <see langword="null"/> when the text is empty, a null document, or invalid.</returns>
    private static YamlMappingNode? ReadRoot(string yaml, LoadContext context, List<SettingsDiagnostic> own)
    {
        // Drop a byte order mark that survived decoding
        var text = yaml.Length > 0 && yaml[0] == ByteOrderMark ? yaml[1..] : yaml;
        var stream = new YamlStream();
        using var reader = new StringReader(text);
        var parser = new PositionTrackingParser(new Parser(reader));
        try
        {
            stream.Load(parser);
        }
        catch (YamlException exception)
        {
            // The node model rejects duplicate keys and the parser rejects bad syntax, both with a position
            own.Add(At($"invalid YAML: {exception.Message}", exception.Start, context.SourceName));
            return null;
        }
        catch (Exception exception) when (TokenFailure.IsParserFailure(exception))
        {
            // The scanner can fail without a position (or reject a tag with an argument exception); the end of the
            // last event read is the best guess
            own.Add(At($"invalid YAML: {exception.Message}", parser.LastEnd ?? new Mark(0, 1, 1), context.SourceName));
            return null;
        }

        if (stream.Documents.Count == 0)
        {
            return null;
        }

        if (stream.Documents.Count > 1)
        {
            own.Add(At("a configuration must be a single YAML document", stream.Documents[1].RootNode.Start, context.SourceName));
            return null;
        }

        var node = stream.Documents[0].RootNode;
        if (IsNull(node))
        {
            return null;
        }

        if (node is not YamlMappingNode mapping)
        {
            own.Add(At("a configuration must be a mapping of settings", node.Start, context.SourceName));
            return null;
        }

        return mapping;
    }

    /// <summary>
    ///     Maps the keys of a configuration, other than <c>extends</c>, to what the file says.
    /// </summary>
    /// <param name="root">The top-level mapping.</param>
    /// <param name="context">The source name, directory, and chain of the configuration.</param>
    /// <param name="own">Receives the errors.</param>
    /// <returns>What the file says.</returns>
    private static ConfigLayer MapLayer(YamlMappingNode root, LoadContext context, List<SettingsDiagnostic> own)
    {
        IReadOnlyDictionary<string, RuleOverride> rules = new Dictionary<string, RuleOverride>();
        IReadOnlyList<string>? yamlFiles = null;
        string? locale = null;

        // Apply each key in document order, so that the errors are found in source order
        foreach (var (key, value) in root.Children)
        {
            if (key is not YamlScalarNode { Value: { } name })
            {
                own.Add(At("a configuration key must be text", key.Start, context.SourceName));
                continue;
            }

            switch (name)
            {
                case ExtendsKey:
                case IgnoreKey:
                case IgnoreFromFileKey:
                    // Handled elsewhere: extends first, the ignore keys together once all keys are known
                    break;
                case RulesKey:
                    rules = MapRules(value, context, own);
                    break;
                case YamlFilesKey:
                    yamlFiles = ReadYamlFiles(value, context, own);
                    break;
                case LocaleKey:
                    locale = ReadLocale(value, context, own);
                    break;
                default:
                    own.Add(At($"unknown configuration key \"{name}\"; the keys are {KnownKeys}", key.Start, context.SourceName));
                    break;
            }
        }

        var ignore = ReadIgnore(root, context, own);
        return new ConfigLayer(yamlFiles, ignore, locale, rules);
    }

    /// <summary>
    ///     Resolves the <c>extends</c> value to the settings it names.
    /// </summary>
    /// <param name="value">The value node of the <c>extends</c> key.</param>
    /// <param name="context">The source name, directory, and chain of the configuration.</param>
    /// <param name="own">Receives the errors of this configuration.</param>
    /// <param name="inherited">Receives the errors of the extended configuration.</param>
    /// <returns>The extended settings; an empty configuration when the value is in error.</returns>
    private static YamlLintSettings ResolveExtends(
        YamlNode value,
        LoadContext context,
        List<SettingsDiagnostic> own,
        List<SettingsDiagnostic> inherited)
    {
        if (value is not YamlScalarNode { Value: { Length: > 0 } name })
        {
            own.Add(At("\"extends\" must be \"default\", \"relaxed\", or the path of a configuration file", value.Start, context.SourceName));
            return new YamlLintSettings();
        }

        // The presets take precedence over a file of the same name
        var preset = Presets.Find(name);
        if (preset is not null)
        {
            return preset;
        }

        // Anything else is a file, relative to the extending file
        string fullPath;
        try
        {
            fullPath = Path.GetFullPath(name, context.BaseDirectory);
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            own.Add(At($"\"extends\" is not a valid path: {exception.Message}", value.Start, context.SourceName));
            return new YamlLintSettings();
        }

        if (context.Chain.Contains(fullPath, PathComparer))
        {
            var cycle = string.Join(" -> ", context.Chain.Append(fullPath));
            own.Add(At($"\"extends\" makes the configurations extend each other: {cycle}", value.Start, context.SourceName));
            return new YamlLintSettings();
        }

        string text;
        try
        {
            text = File.ReadAllText(fullPath);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            own.Add(At($"cannot read the extended configuration \"{name}\": {exception.Message}", value.Start, context.SourceName));
            return new YamlLintSettings();
        }

        var child = new LoadContext(fullPath, Path.GetDirectoryName(fullPath)!, [.. context.Chain, fullPath]);
        return LoadDocument(text, child, inherited);
    }

    /// <summary>
    ///     Determines the directory for relative paths.
    /// </summary>
    /// <param name="baseDirectory">The given directory, or <see langword="null"/>.</param>
    /// <returns>The full path of the given directory, or of the current directory.</returns>
    private static string ResolveDirectory(string? baseDirectory) =>
        Path.GetFullPath(string.IsNullOrEmpty(baseDirectory) ? Directory.GetCurrentDirectory() : baseDirectory);

    /// <summary>
    ///     Gets the comparer for paths of files: ignoring case where the usual file systems do.
    /// </summary>
    private static StringComparer PathComparer { get; } =
        OperatingSystem.IsWindows() || OperatingSystem.IsMacOS() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    /// <summary>
    ///     Determines whether a node is YAML null.
    /// </summary>
    /// <remarks>
    ///     Only an unquoted scalar can be null, so a quoted <c>"null"</c> is ordinary text.
    /// </remarks>
    /// <param name="node">The node to test.</param>
    /// <returns><see langword="true"/> when the node is an unquoted empty value, <c>~</c>, or <c>null</c>.</returns>
    private static bool IsNull(YamlNode node) =>
        node is YamlScalarNode { Style: ScalarStyle.Plain, Value: null or "" or "~" or "null" or "Null" or "NULL" };

    /// <summary>
    ///     Determines whether a node is a scalar that holds text.
    /// </summary>
    /// <remarks>
    ///     A quoted, literal, or folded scalar is always text. An unquoted scalar is text unless it is YAML
    ///     null, a YAML 1.1 boolean (<c>true</c>, <c>on</c>, <c>no</c>, and the like), or a number, which YAML reads as typed values:
    ///     the settings that are file paths, patterns, or names do not accept those, so a configuration that
    ///     writes <c>yaml-files: [1]</c> or <c>locale: true</c> is reported instead of being read as text.
    /// </remarks>
    /// <param name="node">The node to test.</param>
    /// <returns><see langword="true"/> when the node is a scalar whose value is text.</returns>
    private static bool IsText(YamlNode node)
    {
        if (node is not YamlScalarNode { Value: { } text } scalar)
        {
            return false;
        }

        // Anything that is not plain cannot be resolved to another type
        if (scalar.Style != ScalarStyle.Plain)
        {
            return true;
        }

        return !IsNull(node) && !IsTypedPlainScalar(text);
    }

    /// <summary>
    ///     Determines whether the text of an unquoted scalar is one of the 18 spellings that a YAML 1.1 loader
    ///     (the one yamllint reads its configuration with) reads as a boolean.
    /// </summary>
    /// <param name="text">The text of the scalar.</param>
    /// <returns>
    ///     <see langword="true"/> for <c>true</c>, <c>false</c>, <c>yes</c>, <c>no</c>, <c>on</c>, and <c>off</c> in
    ///     lower case, with a capital first letter, or in upper case.
    /// </returns>
    private static bool IsYaml11Boolean(string text) => TryReadYaml11Boolean(text, out _);

    /// <summary>
    ///     Reads the text of an unquoted scalar as a YAML 1.1 boolean.
    /// </summary>
    /// <param name="text">The text of the scalar.</param>
    /// <param name="value">Receives the boolean value when the text is one of its spellings.</param>
    /// <returns><see langword="true"/> when the text is a YAML 1.1 boolean spelling.</returns>
    private static bool TryReadYaml11Boolean(string text, out bool value)
    {
        value = text is "true" or "True" or "TRUE" or "yes" or "Yes" or "YES" or "on" or "On" or "ON";
        return value || text is "false" or "False" or "FALSE" or "no" or "No" or "NO" or "off" or "Off" or "OFF";
    }

    /// <summary>
    ///     Determines whether the text of an unquoted scalar reads as a boolean or a number.
    /// </summary>
    /// <param name="text">The text of the scalar.</param>
    /// <remarks>
    ///     Only the lexical forms of the YAML 1.1 and YAML 1.2 core schemas count as numbers, so that text that
    ///     a .NET parser would accept, such as <c>NaN</c> or <c>Infinity</c>, remains text.
    /// </remarks>
    /// <returns><see langword="true"/> for a boolean, integer, floating-point number, or <c>.inf</c> and <c>.nan</c> spelling.</returns>
    private static bool IsTypedPlainScalar(string text) =>
        IsYaml11Boolean(text)
        || text is ".inf" or ".Inf" or ".INF" or "+.inf" or "+.Inf" or "+.INF" or "-.inf" or "-.Inf" or "-.INF"
            or ".nan" or ".NaN" or ".NAN"
        || NumberPattern().IsMatch(text);

    /// <summary>
    ///     Matches the spellings of numbers in the YAML 1.1 and YAML 1.2 core schemas: decimal, binary,
    ///     octal, and hexadecimal integers, sexagesimal numbers, and floating-point numbers with a fraction or
    ///     an exponent, and underscores where YAML 1.1 allows them.
    /// </summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex(
        @"^[-+]?(?:0b[01_]+|0o[0-7]+|0x[0-9a-fA-F_]+|[0-9][0-9_]*(?::[0-5]?[0-9])*(?:\.[0-9_]*)?(?:[eE][-+]?[0-9]+)?|\.[0-9][0-9_]*(?:[eE][-+]?[0-9]+)?)$",
        RegexOptions.CultureInvariant,
        matchTimeoutMilliseconds: 1000)]
    private static partial Regex NumberPattern();

    /// <summary>
    ///     Creates a diagnostic positioned at a YAML mark.
    /// </summary>
    /// <remarks>
    ///     YamlDotNet marks are 1-based, as the diagnostic documents. A mark without a position (line 0)
    ///     is reported at line 1, column 1.
    /// </remarks>
    /// <param name="message">The message.</param>
    /// <param name="start">The position of the problem.</param>
    /// <param name="sourceName">The name to report, or <see langword="null"/>.</param>
    /// <returns>The diagnostic.</returns>
    private static SettingsDiagnostic At(string message, Mark start, string? sourceName) =>
        start.Line < 1
            ? new SettingsDiagnostic(message, sourceName, 1, 1)
            : new SettingsDiagnostic(message, sourceName, (int)start.Line, (int)Math.Max(start.Column, 1));

    /// <summary>
    ///     Where a configuration text came from, for the loader's recursion.
    /// </summary>
    /// <param name="SourceName">The name that diagnostics report, or <see langword="null"/>.</param>
    /// <param name="BaseDirectory">The full path of the directory that relative paths resolve against.</param>
    /// <param name="Chain">The full paths of the files being loaded, outermost first, for cycle detection.</param>
    private sealed record LoadContext(string? SourceName, string BaseDirectory, IReadOnlyList<string> Chain);
}
