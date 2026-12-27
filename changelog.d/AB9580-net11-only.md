### Changed

- AB#9580: the SDK packages target `net11.0` only (before: `net10.0`) and reference the 11.0.x Microsoft.Extensions packages. **Breaking** for consumers: a project that still targets `net10.0` can no longer restore these packages (NU1202) and must move to `net11.0` and the .NET 11 SDK first.
