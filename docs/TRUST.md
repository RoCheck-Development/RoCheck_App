# RoCheck Trust Model

## Overview

RoCheck is a forensic tool for league PC checks. We understand users need to trust it doesn't do anything malicious. This document explains what we do and don't do.

## What we read

RoCheck reads Windows artifacts to build an activity timeline:

- UserAssist registry (program launches)
- ShimCache registry (app compatibility cache)
- Windows Event Logs (process creation/termination)
- File system metadata (names, paths, sizes, timestamps)
- Browser download history (Chrome, Edge, Firefox)
- Recycle bin contents
- Recent files and jump lists
- PowerShell command history
- SRUM database (app usage times, requires admin)

## What we don't do

- No network calls (zero telemetry, analytics, or data uploads)
- No file content reading (names/sizes only, never opens files)
- No browser history beyond downloads
- No password, message, or personal data access
- No background processes or persistence
- No cloud storage or external servers
- No license checks (fully offline)

## How data is handled

All processing happens locally on the user's PC. No data leaves the machine. Scan results are shown in the UI only - the user decides what to share with their league.

## Verification

### For users
- UI source code is public and auditable
- Core DLL can be decompiled for review
- Releases are signed and hash-verified
- No hidden dependencies or telemetry

### For security researchers
- Full source code available for audit (view only, no use permitted)
- Vulnerability disclosure: eliaslennig@gmail.com
- We respond to security reports within 48 hours

## Verification steps

1. Clone the repo and review UI code for network calls
2. Decompile RoCheck.Core.dll with ILSpy/dnSpy
3. Run Wireshark/ProcMon during scan to verify zero network activity
4. Check file access patterns - should only read Windows artifacts

## Limitations

RoCheck shows activity, not intent. It can't prove cheating occurred - only that tools were present or ran. Results require human interpretation.

## Contact

Security reports: eliaslennig@gmail.com
General questions: eliaslennig@gmail.com
