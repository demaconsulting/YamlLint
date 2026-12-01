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

using System.Text.Json;

namespace DemaConsulting.YamlLint.Verify.Python;

/// <summary>
///     Loads YAML texts with PyYAML and returns a canonical form of the loaded data.
/// </summary>
/// <remarks>
///     <para>
///         The Python program is passed with <c>-c</c> and reads <c>{"texts": [...]}</c> from the standard input.
///         It loads every document of a text with a <c>SafeLoader</c> that accepts every tag (a tagged node becomes
///         a tagged value, so CloudFormation <c>!Ref</c> or <c>!!python/name</c> do not stop the check) and writes the
///         data as a canonical JSON text: mappings are sorted by key, values keep their YAML 1.1 type (a string
///         <c>"8"</c> differs from the integer 8), a duplicate key keeps the last value as PyYAML does.
///     </para>
///     <para>
///         Two texts that load to the same canonical text have the same data. Thread-safe.
///     </para>
/// </remarks>
internal sealed class PyYamlLoader : IPyYamlLoader
{
    /// <summary>
    ///     The Python program.
    /// </summary>
    internal const string Script = """
        import sys, json, base64, datetime
        import yaml

        sys.setrecursionlimit(6000)

        class Tagged(object):
            def __init__(self, tag, value):
                self.tag = tag
                self.value = value

        class Loader(yaml.SafeLoader):
            pass

        def any_tag(loader, suffix, node):
            if isinstance(node, yaml.ScalarNode):
                value = loader.construct_scalar(node)
            elif isinstance(node, yaml.SequenceNode):
                value = loader.construct_sequence(node, deep=True)
            else:
                value = loader.construct_mapping(node, deep=True)
            return Tagged(node.tag, value)

        Loader.add_multi_constructor('', any_tag)

        def dump(value):
            return json.dumps(value, sort_keys=True, ensure_ascii=True, separators=(',', ':'))

        def canon(o, stack):
            t = type(o)
            if o is None:
                return ['null']
            if t is bool:
                return ['bool', o]
            if t is int:
                return ['int', str(o)]
            if t is float:
                return ['float', 'nan' if o != o else repr(o)]
            if t is str:
                return ['str', o]
            if t is bytes:
                return ['bytes', base64.b64encode(o).decode('ascii')]
            if t is datetime.datetime:
                return ['datetime', o.isoformat()]
            if t is datetime.date:
                return ['date', o.isoformat()]
            identity = id(o)
            if identity in stack:
                return ['cycle']
            stack.add(identity)
            try:
                if t is Tagged:
                    return ['tagged', o.tag, canon(o.value, stack)]
                if t is list:
                    return ['seq', [canon(x, stack) for x in o]]
                if t is dict:
                    pairs = [[dump(canon(k, stack)), canon(v, stack)] for k, v in o.items()]
                    pairs.sort(key=lambda pair: pair[0])
                    return ['map', pairs]
                if t is set:
                    return ['set', sorted(dump(canon(x, stack)) for x in o)]
                return ['other', t.__name__, repr(o)]
            finally:
                stack.discard(identity)

        request = json.loads(sys.stdin.read())
        answers = []
        for text in request['texts']:
            try:
                documents = [canon(d, set()) for d in yaml.load_all(text, Loader=Loader)]
                answers.append({'ok': True, 'data': dump(documents)})
            except Exception as e:
                answers.append({'ok': False, 'error': type(e).__name__ + ': ' + str(e).replace('\n', ' ')[:300]})
        sys.stdout.write(json.dumps(answers))
        """;

    /// <summary>
    ///     The Python interpreter.
    /// </summary>
    private readonly string _python;

    /// <summary>
    ///     Initializes a new instance of the <see cref="PyYamlLoader"/> class.
    /// </summary>
    /// <param name="python">The Python interpreter. Must not be null.</param>
    public PyYamlLoader(string python)
    {
        ArgumentNullException.ThrowIfNull(python);
        _python = python;
    }

    /// <inheritdoc />
    public async Task<(bool Available, string Description)> PreflightAsync()
    {
        var result = await ProcessRunner.RunAsync(_python, ["-c", "import yaml; print('PyYAML ' + yaml.__version__)"], null, null, TimeSpan.FromSeconds(60));
        if (!result.Started)
        {
            return (false, $"Python '{_python}' cannot be started: {result.StdErr}");
        }

        return result.TimedOut || result.ExitCode != 0
            ? (false, $"PyYAML is not available for '{_python}': {result.StdErr.Trim()}")
            : (true, result.StdOut.Trim());
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PyYamlLoad>> LoadAsync(IReadOnlyList<string> texts, TimeSpan timeout)
    {
        ArgumentNullException.ThrowIfNull(texts);
        var request = JsonSerializer.Serialize(new { texts });
        var run = await ProcessRunner.RunAsync(_python, ["-c", Script], request, null, timeout);
        if (run.TimedOut)
        {
            throw new TimeoutException("PyYAML exceeded the time limit.");
        }

        if (!run.Started || run.ExitCode != 0)
        {
            throw new InvalidOperationException($"PyYAML failed ({run.ExitCode}): {run.StdErr.Trim()}");
        }

        return Parse(run.StdOut, texts.Count);
    }

    /// <summary>
    ///     Reads the answer of the Python program.
    /// </summary>
    /// <param name="output">The standard output of the program. Must not be null.</param>
    /// <param name="expected">The number of answers that must be there.</param>
    /// <returns>One result per text.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the answer is not what the program writes.</exception>
    internal static IReadOnlyList<PyYamlLoad> Parse(string output, int expected)
    {
        ArgumentNullException.ThrowIfNull(output);
        try
        {
            using var document = JsonDocument.Parse(output);
            var loads = new List<PyYamlLoad>();
            foreach (var answer in document.RootElement.EnumerateArray())
            {
                loads.Add(answer.GetProperty("ok").GetBoolean()
                    ? new PyYamlLoad(true, answer.GetProperty("data").GetString(), null)
                    : new PyYamlLoad(false, null, answer.GetProperty("error").GetString()));
            }

            return loads.Count == expected
                ? loads
                : throw new InvalidOperationException($"PyYAML answered {loads.Count} texts of {expected}.");
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or InvalidCastException)
        {
            throw new InvalidOperationException($"PyYAML gave an answer that cannot be read: {ex.Message}", ex);
        }
    }
}
