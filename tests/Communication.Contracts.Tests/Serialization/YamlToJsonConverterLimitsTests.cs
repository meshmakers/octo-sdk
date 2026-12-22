using System.Diagnostics;
using System.Text;
using System.Text.Json.Nodes;
using Meshmakers.Octo.Communication.Contracts.Serialization;

namespace Communication.Contracts.Tests.Serialization;

/// <summary>
///     The converter reads caller-supplied documents, so a small document must not be able to exhaust the memory or
///     the stack of the converting process: aliases that expand exponentially, documents nested deep enough to
///     overflow the recursive YAML loader, and recursive or forward aliases are refused before anything is loaded or
///     expanded.
/// </summary>
public class YamlToJsonConverterLimitsTests
{
    private static readonly TimeSpan Generous = TimeSpan.FromSeconds(10);

    /// <summary>
    ///     The "billion laughs" shape: each level is a sequence of ten aliases to the level below, so ten levels
    ///     expand to 10^10 scalars from a document of about a kilobyte.
    /// </summary>
    private static string BillionLaughs(int levels = 10)
    {
        var yaml = new StringBuilder("l0: &l0 lol\n");
        for (var level = 1; level <= levels; level++)
        {
            yaml.Append($"l{level}: &l{level} [");
            yaml.Append(string.Join(", ", Enumerable.Repeat($"*l{level - 1}", 10)));
            yaml.Append("]\n");
        }

        return yaml.ToString();
    }

    private static string NestedFlowSequences(int depth) => new string('[', depth) + new string(']', depth);

    private static string NestedBlockMappings(int depth)
    {
        var yaml = new StringBuilder();
        for (var level = 0; level < depth; level++)
        {
            yaml.Append(' ', level * 2).Append("a:\n");
        }

        yaml.Append(' ', depth * 2).Append("b: 1\n");
        return yaml.ToString();
    }

    private static YamlDocumentLimitExceededException AssertRefused(Func<object?> convert, YamlDocumentLimit limit)
    {
        var stopwatch = Stopwatch.StartNew();
        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

        var ex = Assert.Throws<YamlDocumentLimitExceededException>(convert);

        var allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
        Assert.Equal(limit, ex.Limit);
        Assert.True(stopwatch.Elapsed < Generous, $"refusal took {stopwatch.Elapsed}");
        Assert.True(allocated < 256L * 1024 * 1024, $"refusal allocated {allocated / (1024 * 1024)} MB");
        return ex;
    }

    // ===== alias expansion =======================================================

    [Fact]
    public void BillionLaughs_IsRefusedBeforeExpansion()
    {
        var ex = AssertRefused(() => YamlToJsonConverter.ToJsonNode(BillionLaughs()), YamlDocumentLimit.Nodes);

        Assert.Equal(YamlToJsonConverterOptions.DefaultMaxNodes, ex.LimitValue);
        Assert.Contains("aliases are resolved", ex.Message);
    }

    [Fact]
    public void BillionLaughs_InAFlowMapping_IsRefusedThroughAutoDetect()
    {
        // `{` opens a YAML flow mapping too: the JSON attempt fails and the YAML path must still be bounded.
        var yaml = new StringBuilder("{ l0: &l0 [ lol ]");
        for (var level = 1; level <= 10; level++)
        {
            yaml.Append($" , l{level}: &l{level} [ ");
            yaml.Append(string.Join(" , ", Enumerable.Repeat($"*l{level - 1}", 10)));
            yaml.Append(" ]");
        }

        yaml.Append(" }");

        AssertRefused(() => YamlToJsonConverter.ToJsonNodeAutoDetect(yaml.ToString()), YamlDocumentLimit.Nodes);
    }

    [Fact]
    public void AliasesWithinTheBudget_AreStillExpanded()
    {
        // Three levels of ten: 1,000 scalars, far below the default budget.
        var node = YamlToJsonConverter.ToJsonNode(BillionLaughs(levels: 3));

        Assert.Equal(10, node!["l3"]!.AsArray().Count);
        Assert.Equal("lol", node["l3"]![9]![9]![9]!.GetValue<string>());
    }

    [Fact]
    public void RecursiveAlias_IsRefused()
    {
        AssertRefused(() => YamlToJsonConverter.ToJsonNode("a: &x [ 1, *x ]\n"), YamlDocumentLimit.Alias);
    }

    [Fact]
    public void ForwardAlias_IsRefused()
    {
        AssertRefused(() => YamlToJsonConverter.ToJsonNode("a: *x\nb: &x [ 1 ]\n"), YamlDocumentLimit.Alias);
    }

    [Fact]
    public void AliasToARedefinedAnchorThatIsStillOpen_IsRefused()
    {
        // The second `&x` names the new, still open sequence: the alias inside it is recursive although an
        // earlier node carried the same anchor.
        AssertRefused(() => YamlToJsonConverter.ToJsonNode("a: &x [ 1 ]\nb: &x [ *x ]\n"), YamlDocumentLimit.Alias);
    }

    // ===== nesting depth =========================================================

    [Fact]
    public void DeepFlowNesting_IsRefusedWithoutOverflowingTheStack()
    {
        // Deep enough to overflow the recursive YAML loader, which would crash the process uncatchably.
        AssertRefused(() => YamlToJsonConverter.ToJsonNode(NestedFlowSequences(200_000)), YamlDocumentLimit.Depth);
    }

    [Fact]
    public void DeepBlockNesting_IsRefused()
    {
        var ex = AssertRefused(() => YamlToJsonConverter.ToJsonNode(NestedBlockMappings(300)), YamlDocumentLimit.Depth);

        Assert.Equal(YamlToJsonConverterOptions.DefaultMaxDepth, ex.LimitValue);
    }

    /// <summary>
    ///     A chain of anchors, each nesting <paramref name="levelsPerLink" /> sequences around an alias to the previous
    ///     one, used as a mapping key: no part of the text nests deep and the node count stays small, but the key
    ///     expands to <paramref name="links" /> x <paramref name="levelsPerLink" /> levels, and the loader compares
    ///     mapping keys by content, recursively.
    /// </summary>
    private static string AliasChainAsKey(int links, int levelsPerLink)
    {
        var yaml = new StringBuilder("a0: &a0 [ x ]\n");
        for (var link = 1; link <= links; link++)
        {
            yaml.Append($"a{link}: &a{link} ").Append('[', levelsPerLink).Append($" *a{link - 1} ")
                .Append(']', levelsPerLink).Append('\n');
        }

        yaml.Append($"? *a{links}\n: 1\n");
        return yaml.ToString();
    }

    [Fact]
    public void DepthAddedByAnAliasChain_IsRefusedBeforeTheLoad()
    {
        var ex = AssertRefused(() => YamlToJsonConverter.ToJsonNode(AliasChainAsKey(links: 38, levelsPerLink: 250)),
            YamlDocumentLimit.Depth);

        Assert.Contains("aliases expanded", ex.Message);
    }

    [Fact]
    public void DepthAddedByAnAliasChain_IsRefusedOnASmallStack()
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                YamlToJsonConverter.ToJsonNode(AliasChainAsKey(links: 38, levelsPerLink: 250));
            }
            catch (Exception e)
            {
                failure = e;
            }
        }, 256 * 1024);
        thread.Start();
        thread.Join();

        var refusal = Assert.IsType<YamlDocumentLimitExceededException>(failure);
        Assert.Equal(YamlDocumentLimit.Depth, refusal.Limit);
    }

    [Fact]
    public void AliasDepth_IsJudgedExactlyLikeTheWrittenOutNode()
    {
        var options = new YamlToJsonConverterOptions { MaxDepth = 4 };

        // The root sequence plus an anchor of three levels: 1 + 3 = 4, at the limit, as when written out.
        Assert.NotNull(YamlToJsonConverter.ToJsonNode("- &a [[[x]]]\n- *a\n", options));
        Assert.NotNull(YamlToJsonConverter.ToJsonNode("- [[[x]]]\n- [[[x]]]\n", options));

        // One level more where the alias stands: 2 + 3 = 5.
        AssertRefused(() => YamlToJsonConverter.ToJsonNode("- &a [[[x]]]\n- [ *a ]\n", options),
            YamlDocumentLimit.Depth);
        AssertRefused(() => YamlToJsonConverter.ToJsonNode("- [[[x]]]\n- [[[[x]]]]\n", options),
            YamlDocumentLimit.Depth);
    }

    [Fact]
    public void JsonInput_IsHeldToTheNodeLimit()
    {
        var options = new YamlToJsonConverterOptions { MaxNodes = 3 };

        // An object, its key and its value: three nodes, as in YAML.
        Assert.NotNull(YamlToJsonConverter.ToJsonNodeAutoDetect("""{"a":1}""", options));

        var ex = Assert.Throws<YamlDocumentLimitExceededException>(
            () => YamlToJsonConverter.ToJsonNodeAutoDetect("""{"a":[1]}""", options));
        Assert.Equal(YamlDocumentLimit.Nodes, ex.Limit);
        Assert.Contains("JSON document", ex.Message);
    }

    [Fact]
    public void AliasNestedWithinTheDepthLimit_IsConverted()
    {
        // Three links of 30 levels, the innermost sequence and the root mapping: 92 levels once expanded.
        var node = YamlToJsonConverter.ToJsonNode(AliasChainAsKey(links: 3, levelsPerLink: 30).Replace("? *a3\n: 1\n",
            "b: *a3\n"));

        Assert.NotNull(node!["b"]);
    }

    /// <summary>
    ///     <paramref name="depth" /> nested collections: <c>map</c>, <c>seq</c> or <c>mixed</c> (alternating, the
    ///     outermost a mapping), in block or flow style, the innermost one empty or holding a scalar.
    /// </summary>
    private static string Nested(int depth, string shape, bool flow, bool withValue)
    {
        bool IsMapping(int level) => shape == "map" || (shape == "mixed" && level % 2 == 0);

        var innermostIsMapping = IsMapping(depth - 1);
        var yaml = new StringBuilder();
        if (flow)
        {
            for (var level = 0; level < depth; level++)
            {
                var last = level == depth - 1;
                yaml.Append(IsMapping(level) ? last && !withValue ? "{" : "{a: " : "[");
            }

            yaml.Append(withValue ? "1" : "");
            for (var level = depth - 1; level >= 0; level--)
            {
                yaml.Append(IsMapping(level) ? '}' : ']');
            }

            return yaml.Append('\n').ToString();
        }

        // Block style has no empty collection, so the innermost empty one is written as `{}` or `[]`.
        var blockLevels = withValue ? depth : depth - 1;
        for (var level = 0; level < blockLevels; level++)
        {
            yaml.Append(' ', level * 2).Append(IsMapping(level) ? "a:\n" : "-\n");
        }

        return yaml.Append(' ', blockLevels * 2).Append(withValue ? "1" : innermostIsMapping ? "{}" : "[]")
            .Append('\n').ToString();
    }

    public static TheoryData<string, bool, bool> NestingForms()
    {
        var forms = new TheoryData<string, bool, bool>();
        foreach (var shape in new[] { "map", "seq", "mixed" })
        {
            foreach (var flow in new[] { false, true })
            {
                forms.Add(shape, flow, false);
                forms.Add(shape, flow, true);
            }
        }

        return forms;
    }

    private static int CollectionLevels(JsonNode? node)
    {
        var levels = 0;
        while (node is JsonObject or JsonArray)
        {
            levels++;
            node = node is JsonObject obj ? obj.FirstOrDefault().Value : node.AsArray().FirstOrDefault();
        }

        return levels;
    }

    [Theory]
    [MemberData(nameof(NestingForms))]
    public void NestingAtTheDepthLimit_IsConverted(string shape, bool flow, bool withValue)
    {
        var node = YamlToJsonConverter.ToJsonNode(Nested(99, shape, flow, withValue));

        Assert.Equal(99, YamlToJsonConverterOptions.DefaultMaxDepth);
        Assert.Equal(99, CollectionLevels(node));
    }

    [Theory]
    [MemberData(nameof(NestingForms))]
    public void NestingOneAboveTheDepthLimit_IsRefusedByTheScan(string shape, bool flow, bool withValue)
    {
        var yaml = Nested(100, shape, flow, withValue);

        var ex = AssertRefused(() => YamlToJsonConverter.ToJsonNode(yaml), YamlDocumentLimit.Depth);

        Assert.Equal(99, ex.LimitValue);
        Assert.Contains("the limit is 99.", ex.Message);
        // No inner exception: the scan refused, not the loader.
        Assert.Null(ex.InnerException);
    }

    [Theory]
    [MemberData(nameof(NestingForms))]
    public void NestingFarAboveTheDepthLimit_IsRefusedByTheScan(string shape, bool flow, bool withValue)
    {
        var yaml = Nested(2_000, shape, flow, withValue);

        var ex = AssertRefused(() => YamlToJsonConverter.ToJsonNodeAutoDetect(yaml), YamlDocumentLimit.Depth);

        Assert.Null(ex.InnerException);
    }

    [Theory]
    [InlineData(100)]
    [InlineData(256)]
    [InlineData(int.MaxValue)]
    public void AConfiguredDepthAboveTheLoadersLimit_StillRefusesWithTheCodedException(int maxDepth)
    {
        var options = new YamlToJsonConverterOptions { MaxDepth = maxDepth };

        Assert.NotNull(YamlToJsonConverter.ToJsonNode(Nested(99, "map", flow: false, withValue: true), options));

        // 100 levels with a value are what the loader itself refuses with a bare InvalidOperationException.
        foreach (var depth in new[] { 100, 101, 2_000 })
        {
            var yaml = Nested(depth, "map", flow: false, withValue: true);
            var ex = AssertRefused(() => YamlToJsonConverter.ToJsonNode(yaml, options), YamlDocumentLimit.Depth);
            Assert.Equal(99, ex.LimitValue);
            Assert.Null(ex.InnerException);
        }
    }

    [Theory]
    [InlineData(100)]
    [InlineData(256)]
    [InlineData(int.MaxValue)]
    public void AConfiguredDepthAboveTheLoadersLimit_StillRefusesDepthAddedByAliases(int maxDepth)
    {
        // The loader counts an alias as one node, whatever it expands to, so the scan is the only protection of its
        // recursive comparison of mapping keys: a configured limit must not lift it.
        var options = new YamlToJsonConverterOptions { MaxDepth = maxDepth };

        // Two links of 48 levels, the innermost sequence, the root mapping: 98 levels as a value. The second document
        // nests every single text part below 99 levels as well and expands to 122.
        var accepted = AliasChainAsKey(links: 2, levelsPerLink: 48).Replace("? *a2\n: 1\n", "b: *a2\n");
        Assert.NotNull(YamlToJsonConverter.ToJsonNode(accepted, options));

        var ex = AssertRefused(() => YamlToJsonConverter.ToJsonNode(AliasChainAsKey(links: 2, levelsPerLink: 60),
            options), YamlDocumentLimit.Depth);
        Assert.Equal(99, ex.LimitValue);
        Assert.Null(ex.InnerException);

        AssertRefused(() => YamlToJsonConverter.ToJsonNode(AliasChainAsKey(links: 200, levelsPerLink: 90), options),
            YamlDocumentLimit.Depth);
    }

    [Fact]
    public void AnAliasToACollection_MeetsTheDepthLimitExactly()
    {
        var anchor = "a: &a " + new string('[', 97) + "x" + new string(']', 97) + "\n";

        // The root mapping, one sequence and the 97 anchored levels: 99.
        Assert.Equal(98, CollectionLevels(YamlToJsonConverter.ToJsonNode(anchor + "b: [ *a ]\n")!["b"]));

        var ex = AssertRefused(() => YamlToJsonConverter.ToJsonNode(anchor + "b: [[ *a ]]\n"), YamlDocumentLimit.Depth);
        Assert.Equal(99, ex.LimitValue);
    }

    [Fact]
    public void AnAliasToAScalarAtTheDepthLimit_IsConverted()
    {
        // The loader counts the alias itself as a node: the root mapping, 98 sequences and the alias are 100.
        var yaml = "v: &v 1\nd: " + new string('[', 98) + " *v " + new string(']', 98) + "\n";

        Assert.Equal(98, CollectionLevels(YamlToJsonConverter.ToJsonNode(yaml)!["d"]));
    }

    [Fact]
    public void TheLoadersOwnDepthRefusal_ReachesTheCallerAsTheCodedException()
    {
        // Past the scan, straight into the loader: the net for a loader that counts differently than the scan.
        var ex = Assert.Throws<YamlDocumentLimitExceededException>(() => YamlToJsonConverter.Load(
            Nested(100, "map", flow: false, withValue: true), YamlToJsonConverterOptions.Default));

        Assert.Equal(YamlDocumentLimit.Depth, ex.Limit);
        Assert.Equal(99, ex.LimitValue);
        Assert.IsType<InvalidOperationException>(ex.InnerException);
    }

    [Theory]
    [InlineData("...\n?")]
    [InlineData(": [\n@")]
    public void MalformedTextTheParserRefusesWithTheSameExceptionType_IsNotReportedAsTooDeep(string yaml)
    {
        // The parser throws InvalidOperationException for some malformed text; the scan meets it first, so only a
        // depth refusal of the loader is translated.
        var ex = Assert.ThrowsAny<Exception>(() => YamlToJsonConverter.ToJsonNode(yaml));

        Assert.IsNotType<YamlDocumentLimitExceededException>(ex);
    }

    [Fact]
    public void NestingAtTheDepthLimit_IsConvertedOnASmallStack()
    {
        // The limit must keep the recursive loader and converter far from the end of a thread-pool sized stack.
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                YamlToJsonConverter.ToJsonNode(NestedBlockMappings(YamlToJsonConverterOptions.DefaultMaxDepth - 1));
            }
            catch (Exception e)
            {
                failure = e;
            }
        }, 256 * 1024);
        thread.Start();
        thread.Join();

        Assert.Null(failure);
    }

    // ===== configured limits =====================================================

    [Fact]
    public void NodeBudget_CountsKeysAndValuesTheSameWayInScanAndConversion()
    {
        // A mapping, its key and its value: three nodes.
        Assert.NotNull(YamlToJsonConverter.ToJsonNode("a: 1\n", new YamlToJsonConverterOptions { MaxNodes = 3 }));

        AssertRefused(() => YamlToJsonConverter.ToJsonNode("a: 1\n", new YamlToJsonConverterOptions { MaxNodes = 2 }),
            YamlDocumentLimit.Nodes);
    }

    [Fact]
    public void ConfiguredDepth_IsEnforced()
    {
        var options = new YamlToJsonConverterOptions { MaxDepth = 2 };

        Assert.NotNull(YamlToJsonConverter.ToJsonNode("a:\n  b: 1\n", options));
        AssertRefused(() => YamlToJsonConverter.ToJsonNode("a:\n  b:\n    c: 1\n", options), YamlDocumentLimit.Depth);
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(-1, 10)]
    [InlineData(10, 0)]
    [InlineData(10, -1)]
    public void InvalidOptions_AreRejected(long maxNodes, int maxDepth)
    {
        var options = new YamlToJsonConverterOptions { MaxNodes = maxNodes, MaxDepth = maxDepth };

        Assert.Throws<ArgumentOutOfRangeException>(() => YamlToJsonConverter.ToJsonNode("a: 1\n", options));
        Assert.Throws<ArgumentOutOfRangeException>(() => YamlToJsonConverter.ToJsonNodeAutoDetect("a: 1\n", options));
    }

    // ===== the refusal ===========================================================

    [Fact]
    public void Refusal_IsANotSupportedExceptionThatDoesNotQuoteTheDocument()
    {
        // Callers that already handle the converter's NotSupportedException keep handling the refusal, and the
        // message can be logged or returned: a refused definition may carry a credential.
        var yaml = "password: do-not-echo\n" + BillionLaughs();

        var ex = Assert.Throws<YamlDocumentLimitExceededException>(() => YamlToJsonConverter.ToJsonNode(yaml));

        Assert.IsAssignableFrom<NotSupportedException>(ex);
        Assert.DoesNotContain("do-not-echo", ex.Message);
        Assert.DoesNotContain("lol", ex.Message);
        Assert.Equal("YAML_DOCUMENT_LIMIT_EXCEEDED", YamlDocumentLimitExceededException.ErrorCode);
    }

    [Fact]
    public void MalformedTextAfterTheScan_StillFailsAsYaml()
    {
        // The scan stops at a syntax error without a refusal; the loader reports it as before.
        Assert.ThrowsAny<YamlDotNet.Core.YamlException>(() => YamlToJsonConverter.ToJsonNode("a: [1, 2\n"));
    }
}
