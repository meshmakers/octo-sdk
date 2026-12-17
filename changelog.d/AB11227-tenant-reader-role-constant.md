### Added

- AB#11227: `CommonConstants.TenantReaderRole` ("TenantReader"), the well-known read-only tenant role (seeded by
  `System.Identity.Bootstrap`, AB#11224). It is part of the engine's default reader set (AB#10501) and of the
  communication controller's reader roles (AB#11222), which now use this constant instead of their own.
