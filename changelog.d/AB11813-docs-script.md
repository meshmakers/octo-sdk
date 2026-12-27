### Fixed

- AB#11813: `scripts/createDocumentation.ps1` documented `Sdk.Common.Web` from `src/Sdk.Common.Web`, a project that is not in this repository (it lives in `octo-communication-sdk`, whose CI documents it), so the log showed "Assembly not found". The call is removed. The script now checks every assembly and every `mmxmldoc2md` exit code, collects the failures and fails the step once at the end; before, only the exit code of the last call counted. Pester tests: `scripts/tests/createDocumentation.Tests.ps1`.
