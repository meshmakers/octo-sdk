### Added

- AB#5373: `IAssetServicesClient.GetIndexStatesAsync(tenantId, modelName?, ckTypeId?, states?)` reads which indexes the CK types of a tenant declare and whether the database holds them (`CkIndexStatesResponseDto`; applied, failed, missing or, as `null`, not known). An asset repository without the endpoint throws `CkIndexStatesUnsupportedException`. `CkModelLibraryStatusItemDto` carries `FailedIndexCount` and `MissingIndexCount`; `null` means not known, also against an older asset repository, never 0. A class of its own that implements `IAssetServicesClient` must add the method.
