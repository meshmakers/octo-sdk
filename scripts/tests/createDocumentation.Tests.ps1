# Pester tests of scripts/createDocumentation.ps1 (AB#11813): a failing mmxmldoc2md call or a
# missing assembly must fail the script whichever assembly it is. Run: Invoke-Pester scripts/tests
# The tests use a copy of the script in a temp tree and a fake 'mmxmldoc2md' in PATH.

BeforeAll {
    $script:isWin = $IsWindows -or $env:OS -eq 'Windows_NT'
    $script:sep = [IO.Path]::PathSeparator
    $script:assemblies = @(
        @{ Project = "Communication.Contracts"; Assembly = "Meshmakers.Octo.Communication.Contracts.dll" },
        @{ Project = "Sdk.Common"; Assembly = "Meshmakers.Octo.Sdk.Common.dll" },
        @{ Project = "Sdk.ServiceClient"; Assembly = "Meshmakers.Octo.Sdk.ServiceClient.dll" }
    )

    function New-Tree([string[]]$FailFor = @()) {
        $root = Join-Path ([IO.Path]::GetTempPath()) ("createdoc-" + [guid]::NewGuid())
        New-Item -ItemType Directory -Path "$root/scripts", "$root/fakebin" | Out-Null
        Copy-Item (Join-Path $PSScriptRoot "../createDocumentation.ps1") "$root/scripts/"
        foreach ($a in $script:assemblies) {
            $dir = "$root/src/$($a.Project)/bin/Release/net11.0"
            New-Item -ItemType Directory -Path $dir | Out-Null
            Set-Content "$dir/$($a.Assembly)" "x"
        }
        # Fake tool: exits 1 when the first argument contains one of the names in $FailFor.
        $pattern = ($FailFor -join '|')
        if ($script:isWin) {
            Set-Content "$root/fakebin/mmxmldoc2md.cmd" "@echo off`r`necho %1 | findstr /r `"$pattern`" >nul && exit /b 1`r`nexit /b 0"
        } else {
            $cases = ($FailFor | ForEach-Object { "*$_*" }) -join '|'
            if (-not $cases) { $cases = "__none__" }
            Set-Content "$root/fakebin/mmxmldoc2md" "#!/bin/sh`ncase `"`$1`" in $cases) exit 1;; esac`nexit 0"
            chmod +x "$root/fakebin/mmxmldoc2md"
        }
        return $root
    }

    function Invoke-Script([string]$Root) {
        $oldPath = $env:PATH
        $env:PATH = "$Root/fakebin$($script:sep)$oldPath"
        try {
            $out = & pwsh -NoProfile -File "$Root/scripts/createDocumentation.ps1" -SkipToolUpdate 2>&1 | Out-String
            return @{ ExitCode = $LASTEXITCODE; Output = $out }
        } finally { $env:PATH = $oldPath }
    }
}

Describe "createDocumentation.ps1" {
    It "succeeds when every assembly exists and the tool succeeds" {
        $root = New-Tree
        $r = Invoke-Script $root
        $r.ExitCode | Should -Be 0
        $r.Output | Should -Not -Match "Assembly not found"
    }

    It "fails when the FIRST call fails (earlier code returned only the last exit code)" {
        $root = New-Tree -FailFor "Communication.Contracts"
        $r = Invoke-Script $root
        $r.ExitCode | Should -Not -Be 0
        $r.Output | Should -Match "Communication.Contracts"
    }

    It "fails when a MIDDLE call fails" {
        $root = New-Tree -FailFor "Sdk.Common.dll"
        $r = Invoke-Script $root
        $r.ExitCode | Should -Not -Be 0
    }

    It "fails when the last call fails" {
        $root = New-Tree -FailFor "ServiceClient"
        $r = Invoke-Script $root
        $r.ExitCode | Should -Not -Be 0
    }

    It "still tries every assembly and lists all failures" {
        $root = New-Tree -FailFor "Communication.Contracts", "ServiceClient"
        $r = Invoke-Script $root
        $r.ExitCode | Should -Not -Be 0
        $r.Output | Should -Match "2 of 3"
    }

    It "fails with a missing assembly" {
        $root = New-Tree
        Remove-Item "$root/src/Sdk.Common/bin/Release/net11.0/Meshmakers.Octo.Sdk.Common.dll"
        $r = Invoke-Script $root
        $r.ExitCode | Should -Not -Be 0
        $r.Output | Should -Match "Assembly not found"
    }
}
