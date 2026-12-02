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

using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace DemaConsulting.YamlLint.Verify.Python;

/// <summary>
///     The outcome of running an external process.
/// </summary>
/// <param name="ExitCode">The exit code, or -1 when the process could not be started or was stopped.</param>
/// <param name="StdOut">The standard output.</param>
/// <param name="StdErr">The standard error, or the reason the process could not be started.</param>
/// <param name="TimedOut">Whether the time limit stopped the process.</param>
/// <param name="Started">Whether the process could be started at all.</param>
internal sealed record ProcessResult(int ExitCode, string StdOut, string StdErr, bool TimedOut, bool Started = true);

/// <summary>
///     Runs the Python interpreter (or any program) with a time limit and returns what it wrote.
/// </summary>
/// <remarks>
///     Python is run with UTF-8 input and output regardless of the console code page. Stateless and thread-safe.
/// </remarks>
internal static class ProcessRunner
{
    /// <summary>
    ///     Runs a program and waits for it.
    /// </summary>
    /// <param name="program">The program or interpreter. Must not be null.</param>
    /// <param name="arguments">The arguments. Must not be null.</param>
    /// <param name="standardInput">The text written to the standard input (as UTF-8), or <see langword="null"/> for none.</param>
    /// <param name="workingDirectory">The working directory, or <see langword="null"/> for the current one.</param>
    /// <param name="timeout">The time limit; the process tree is killed when it is exceeded.</param>
    /// <param name="cancellation">Cancels the wait and kills the process.</param>
    /// <returns>The result; a program that cannot be started gives <see cref="ProcessResult.Started"/> false.</returns>
    public static async Task<ProcessResult> RunAsync(
        string program,
        IReadOnlyList<string> arguments,
        string? standardInput,
        string? workingDirectory,
        TimeSpan timeout,
        CancellationToken cancellation = default)
    {
        ArgumentNullException.ThrowIfNull(program);
        ArgumentNullException.ThrowIfNull(arguments);
        var info = new ProcessStartInfo(program)
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = new UTF8Encoding(false),
            StandardErrorEncoding = new UTF8Encoding(false),
            StandardInputEncoding = new UTF8Encoding(false)
        };
        foreach (var argument in arguments)
        {
            info.ArgumentList.Add(argument);
        }

        if (workingDirectory is not null)
        {
            info.WorkingDirectory = workingDirectory;
        }

        info.Environment["PYTHONUTF8"] = "1";
        info.Environment["PYTHONIOENCODING"] = "utf-8";

        using var process = new Process { StartInfo = info };
        try
        {
            process.Start();
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or IOException)
        {
            return new ProcessResult(-1, string.Empty, ex.Message, false, Started: false);
        }

        // Both streams are read while the input is written, so a full pipe cannot block the process
        var output = process.StandardOutput.ReadToEndAsync(CancellationToken.None);
        var error = process.StandardError.ReadToEndAsync(CancellationToken.None);
        try
        {
            if (standardInput is not null)
            {
                await process.StandardInput.WriteAsync(standardInput.AsMemory(), cancellation);
            }

            process.StandardInput.Close();
        }
        catch (IOException)
        {
            // The process ended before it read everything; its exit code tells what happened
        }

        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        limit.CancelAfter(timeout);
        try
        {
            await process.WaitForExitAsync(limit.Token);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync(CancellationToken.None);
            cancellation.ThrowIfCancellationRequested();
            return new ProcessResult(-1, await output, await error, TimedOut: true);
        }

        return new ProcessResult(process.ExitCode, await output, await error, TimedOut: false);
    }
}
