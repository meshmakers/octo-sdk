### Security

- AB#11700: YamlDotNet is raised to 18.1.2 (GHSA-r5w3-c3gf-w53h). Its loader refuses more than 100 nested nodes, the
  value inside the innermost collection included, so `YamlToJsonConverter` now accepts 99 levels of nested sequences and
  mappings instead of 256 (`YamlToJsonConverterOptions.DefaultMaxDepth` is 99). A deeper document is refused with
  `YamlDocumentLimitExceededException` (`Limit` = `Depth`, `LimitValue` = 99) before it is loaded. A `MaxDepth` above 99
  has the effect of 99 instead of raising the limit; `ArgumentOutOfRangeException` is thrown only for a value that is not
  positive (before: also above 256). `DefaultMaxDepth` is a constant, so rebuild code that reads it.
