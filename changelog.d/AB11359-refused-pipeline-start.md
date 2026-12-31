### Added

- AB#11359: `ExecutePipelineResponse` has the optional members `ErrorCode` and `ActiveExecutionId`, so a refused start of a pipeline can say why in a machine-readable form and name the execution that was active. Both are null in answers of older adapters, and older readers ignore them.
