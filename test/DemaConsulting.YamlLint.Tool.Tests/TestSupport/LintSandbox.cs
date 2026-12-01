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

using System.Text;
using DemaConsulting.YamlLint.Tool.Cli;

namespace DemaConsulting.YamlLint.Tool.Tests.TestSupport;

/// <summary>
///     A temporary working directory for a lint test: it becomes the current directory, collects what the
///     test writes to the console, and is deleted with everything restored when disposed.
/// </summary>
/// <remarks>
///     A sandbox changes process-wide state (current directory, console), so every test that uses one must be
///     in the <c>Sequential</c> collection. Bad YAML is written from C# strings, never checked in as files.
/// </remarks>
internal sealed class LintSandbox : IDisposable
{
    /// <summary>
    ///     The text of a file with a trailing-spaces problem on line 2 and nothing else wrong; it starts with
    ///     the document start marker that the default preset requires.
    /// </summary>
    public const string TrailingSpacesYaml = "---\nkey: value\u0020\u0020\u0020\nother: value\n";

    /// <summary>
    ///     The text of a file with a line of 92 characters on line 2 and nothing else wrong.
    /// </summary>
    public static readonly string LongLineYaml =
        "---\nkey: " + string.Join(' ', Enumerable.Repeat(new string('a', 10), 8)) + "\n";

    /// <summary>
    ///     The text of a file without a problem.
    /// </summary>
    public const string CleanYaml = "---\nkey: value\nother: value\n";

    /// <summary>
    ///     The current directory before the sandbox was created.
    /// </summary>
    private readonly string _originalDirectory;

    /// <summary>
    ///     The console output before the sandbox was created.
    /// </summary>
    private readonly TextWriter _originalOut;

    /// <summary>
    ///     The console error before the sandbox was created.
    /// </summary>
    private readonly TextWriter _originalError;

    /// <summary>
    ///     The writer that collects the console output.
    /// </summary>
    private readonly StringWriter _out = new();

    /// <summary>
    ///     The writer that collects the console error.
    /// </summary>
    private readonly StringWriter _error = new();

    /// <summary>
    ///     Initializes a new instance of the <see cref="LintSandbox"/> class.
    /// </summary>
    public LintSandbox()
    {
        _originalDirectory = Directory.GetCurrentDirectory();
        _originalOut = Console.Out;
        _originalError = Console.Error;

        Root = Directory.CreateTempSubdirectory("yamllint-tool-tests-").FullName;
        Directory.SetCurrentDirectory(Root);
        Console.SetOut(_out);
        Console.SetError(_error);
    }

    /// <summary>
    ///     Gets the full path of the temporary directory, which is also the current directory.
    /// </summary>
    public string Root { get; }

    /// <summary>
    ///     Gets what has been written to the console output so far.
    /// </summary>
    public string Output => _out.ToString();

    /// <summary>
    ///     Gets what has been written to the console error so far.
    /// </summary>
    public string Error => _error.ToString();

    /// <summary>
    ///     Creates a context for the arguments, runs the program on it, and returns the exit code.
    /// </summary>
    /// <param name="args">The command-line arguments.</param>
    /// <returns>The exit code of the context.</returns>
    public static int Run(params string[] args)
    {
        using var context = Context.Create(args);
        Program.Run(context);
        return context.ExitCode;
    }

    /// <summary>
    ///     Writes a file below the sandbox, creating its folders.
    /// </summary>
    /// <param name="relativePath">The path relative to the sandbox, with <c>/</c> as separator.</param>
    /// <param name="content">The exact text of the file; no line endings are added or changed.</param>
    /// <returns>The full path of the file.</returns>
    public string Write(string relativePath, string content)
    {
        var path = Path.Combine(Root, relativePath.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content, new UTF8Encoding(false));
        return path;
    }

    /// <summary>
    ///     Restores the console and the current directory, and deletes the directory.
    /// </summary>
    public void Dispose()
    {
        Console.SetOut(_originalOut);
        Console.SetError(_originalError);
        Directory.SetCurrentDirectory(_originalDirectory);
        _out.Dispose();
        _error.Dispose();

        try
        {
            Directory.Delete(Root, recursive: true);
        }
        catch (IOException)
        {
            // A locked temporary folder is not a test failure
        }
        catch (UnauthorizedAccessException)
        {
            // A locked temporary folder is not a test failure
        }
    }
}
