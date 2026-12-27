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

using SharpYaml;
using SharpYaml.Events;
using SharpYaml.Model;

namespace DemaConsulting.TextLint.Configuration;

/// <summary>
///     The part of <see cref="SettingsLoader"/> that loads the YAML text into SharpYaml's node tree.
/// </summary>
/// <remarks>
///     <para>
///         Kept in its own file so that everything that depends on how SharpYaml loads text is in one place: the
///         fixed limits, the checks that the node tree does not make for itself, and the conversion of a failure
///         into the reason and position that a diagnostic reports. The rest of the loader only reads the tree.
///     </para>
///     <para>
///         The tree is built only with <c>YamlSerializer.Deserialize&lt;YamlElement&gt;</c> and explicit options: a
///         nesting limit of <see cref="MaxNestingDepth"/> levels (a deeper document would overflow the stack, which
///         ends the process and cannot be caught) and an alias expansion limit of <see cref="MaxAliasExpansion"/>
///         nodes (an alias bomb). The unbounded model loader of SharpYaml (<c>YamlStream.Load</c>) has no alias
///         expansion limit and is never used. The text is always parsed as a string, never as a stream, because the
///         stream overloads decode strictly and throw for an undecodable byte, whereas the file has been decoded
///         before it gets here.
///     </para>
///     <para>
///         The deserializer reads only the first document and accepts a repeated key, so the whole text is first
///         read as parsing events (no tree is built): that finds a syntax error anywhere, an alias of an anchor that
///         its document did not define earlier, a repeated key in any mapping, and a second document, which are
///         reported as <see cref="YamlException"/> with the position of the problem, as the loader has always
///         reported them. The class is stateless and thread-safe.
///     </para>
/// </remarks>
public static partial class SettingsLoader
{
    /// <summary>
    ///     The fixed nesting limit, in levels of mappings and sequences.
    /// </summary>
    private const int MaxNestingDepth = 64;

    /// <summary>
    ///     The fixed limit on the number of nodes that the aliases of a document may expand to.
    /// </summary>
    private const int MaxAliasExpansion = 100_000;

    /// <summary>
    ///     The reason given for a key that a mapping holds twice.
    /// </summary>
    private const string DuplicateKeyReason = "Duplicate key";

    /// <summary>
    ///     The reason given for a stream of more than one document.
    /// </summary>
    private const string MultipleDocumentsReason = "Multiple YAML documents are not supported; use a single document.";

    /// <summary>
    ///     Loads the single document of the text.
    /// </summary>
    /// <remarks>
    ///     A syntax error anywhere in the text takes precedence over the other failures, because the whole text is
    ///     read before a second document is refused. Stateless and thread-safe.
    /// </remarks>
    /// <param name="yaml">The YAML text. Must not be null.</param>
    /// <returns>
    ///     The root node of the document, or null for an empty or comment-only text. A document that holds only a
    ///     marker (<c>---</c>) is an empty scalar.
    /// </returns>
    /// <exception cref="YamlException">
    ///     Thrown when the text is not valid YAML, is nested beyond <see cref="MaxNestingDepth"/> levels, expands
    ///     aliases beyond <see cref="MaxAliasExpansion"/> nodes, repeats a key within one mapping, or holds more than
    ///     one document; the exception carries the position of the problem.
    /// </exception>
    private static YamlElement? LoadDocument(string yaml)
    {
        // Read the whole text as events first: this finds what the tree does not check and refuses a second document
        CheckEvents(yaml);

        // Build the tree of the document with the bounded deserializer
        var options = new YamlSerializerOptions
        {
            MaxDepth = MaxNestingDepth,
            MaxAliasExpansion = MaxAliasExpansion,
            Schema = YamlSchemaKind.Core,
        };

        return YamlSerializer.Deserialize<YamlElement>(yaml, options);
    }

    /// <summary>
    ///     Reads the whole text as parsing events and checks everything that the tree would not.
    /// </summary>
    /// <remarks>
    ///     The checks are made document by document in the order of the text, so the first problem found is the one
    ///     reported. A second document is refused only when the rest of the text has been read without a failure,
    ///     at the position where its root node starts. Anchors belong to one document, so an alias is checked
    ///     against the anchors of its own document only. Stateless and thread-safe.
    /// </remarks>
    /// <param name="yaml">The YAML text. Must not be null.</param>
    /// <exception cref="YamlException">Thrown for the first problem found.</exception>
    private static void CheckEvents(string yaml)
    {
        using var reader = new StringReader(yaml);
        var parser = Parser.CreateParser(reader, MaxNestingDepth);
        var anchors = new Dictionary<string, string?>(StringComparer.Ordinal);

        // One entry per open collection: the key set of a mapping, or null for a sequence
        var open = new Stack<MappingKeys?>();
        var documents = 0;
        var awaitingSecondRoot = false;
        Mark? secondRoot = null;

        while (parser.MoveNext())
        {
            var current = parser.Current;

            // A document starts afresh, and the root node of the second one is where a second document is reported
            if (current is DocumentStart)
            {
                anchors.Clear();
                awaitingSecondRoot = ++documents == 2;
                continue;
            }

            // The end of a collection closes its key set
            if (current is MappingEnd or SequenceEnd)
            {
                open.Pop();
                continue;
            }

            // Every other event of interest is a node: an alias, a scalar, or the start of a collection
            if (current is not (NodeEvent or AnchorAlias))
            {
                continue;
            }

            if (awaitingSecondRoot)
            {
                secondRoot = current.Start;
                awaitingSecondRoot = false;
            }

            // An alias must name an anchor that the document defined earlier
            string? aliasedText = null;
            if (current is AnchorAlias alias && !anchors.TryGetValue(alias.Value, out aliasedText))
            {
                throw new YamlException(alias.Start, alias.End, $"Found an alias '*{alias.Value}' referencing an unknown anchor.");
            }

            // A node inside a mapping is alternately a key and a value; a key is the text of a scalar, or of the
            // scalar that an alias stands for
            if (open.Count > 0 && open.Peek() is { } keys && keys.NextIsKey())
            {
                var keyText = current is Scalar scalarKey ? scalarKey.Value : aliasedText;
                if (keyText is not null && !keys.Add(keyText))
                {
                    throw new YamlException(current.Start, current.End, DuplicateKeyReason);
                }
            }

            // An anchor stands for the text of a scalar, and for no text when it is on a collection
            if (current is NodeEvent { Anchor: { Length: > 0 } anchor })
            {
                anchors[anchor] = (current as Scalar)?.Value;
            }
            // A collection holds the nodes that follow it until its end
            if (current is MappingStart)
            {
                open.Push(new MappingKeys());
            }
            else if (current is SequenceStart)
            {
                open.Push(null);
            }
        }

        // The text is valid; a second document is still not a settings file
        if (secondRoot is { } second)
        {
            throw new YamlException(second, second, MultipleDocumentsReason);
        }
    }

    /// <summary>
    ///     Describes a YAML failure for a message shown to the user.
    /// </summary>
    /// <remarks>
    ///     The <see cref="Exception.Message"/> of a SharpYaml failure starts with its own zero-based position, which
    ///     the diagnostic reports as a one-based line and column of its own, so the message is the
    ///     <see cref="YamlException.Reason"/>. An exception that has no reason is described by its message alone.
    ///     Stateless and thread-safe.
    /// </remarks>
    /// <param name="exception">The failure. Must not be null.</param>
    /// <returns>The reason for the failure.</returns>
    private static string Describe(YamlException exception) =>
        string.IsNullOrEmpty(exception.Reason) ? exception.Message : exception.Reason;

    /// <summary>
    ///     Gets the keys and values of a mapping, in document order.
    /// </summary>
    /// <remarks>
    ///     SharpYaml's annotations allow a mapping to hold a null value, but loading the text never produces one: a
    ///     key with no value has an empty scalar as its value. The annotation is resolved here, once, so that the
    ///     readers can rely on every value being a node. Stateless and thread-safe.
    /// </remarks>
    /// <param name="mapping">The mapping. Must not be null.</param>
    /// <returns>The key and value of each entry, in document order.</returns>
    private static IEnumerable<(YamlElement Key, YamlElement Value)> EntriesOf(YamlMapping mapping) =>
        mapping.Select(entry => (entry.Key, entry.Value!));

    /// <summary>
    ///     Gets the position where a node starts, as SharpYaml counts it (from zero).
    /// </summary>
    /// <remarks>
    ///     A node that an alias produced keeps the position of the anchor it copies. Stateless and thread-safe.
    /// </remarks>
    /// <param name="node">The node. Must not be null.</param>
    /// <returns>The start mark; the default mark for a node of an unknown kind.</returns>
    private static Mark StartOf(YamlElement node) =>
        node switch
        {
            YamlValue value => value.Scalar.Start,
            YamlMapping mapping => mapping.MappingStart.Start,
            YamlSequence sequence => sequence.SequenceStart.Start,
            _ => default,
        };

    /// <summary>
    ///     The keys seen so far in one mapping, and whether the next node of the mapping is a key.
    /// </summary>
    /// <remarks>
    ///     Keys are compared by their text with an ordinal comparison, whether they are plain or quoted, so
    ///     <c>a</c> and <c>'a'</c> repeat each other, and an alias of a scalar key repeats that scalar. A key that is
    ///     not a scalar is never compared. Not thread-safe;
    ///     one instance serves one mapping of one read.
    /// </remarks>
    private sealed class MappingKeys
    {
        /// <summary>
        ///     The keys seen so far.
        /// </summary>
        private readonly HashSet<string> _keys = new(StringComparer.Ordinal);

        /// <summary>
        ///     Whether the next node of the mapping is a key.
        /// </summary>
        private bool _nextIsKey = true;

        /// <summary>
        ///     Takes the next node of the mapping and tells whether it is a key.
        /// </summary>
        /// <returns><see langword="true"/> when the node is a key; <see langword="false"/> when it is a value.</returns>
        public bool NextIsKey()
        {
            var isKey = _nextIsKey;
            _nextIsKey = !_nextIsKey;
            return isKey;
        }

        /// <summary>
        ///     Records a key.
        /// </summary>
        /// <param name="key">The text of the key.</param>
        /// <returns><see langword="true"/> when the key is new; <see langword="false"/> when the mapping has it already.</returns>
        public bool Add(string key) => _keys.Add(key);
    }
}
