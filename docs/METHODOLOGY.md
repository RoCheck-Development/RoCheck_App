# RoCheck Methodology

## Overview

RoCheck collects Windows forensic artifacts to build a timeline of program activity. This document explains what we collect and why.

## Data sources

### UserAssist (Registry)
Windows tracks GUI app launches. Shows which programs were run interactively.

### ShimCache (Registry)
App compatibility cache stores recently executed programs. Shows execution even if UserAssist is cleared.

### Windows Event Logs
Security event logs (4688 process creation, 4689 termination). Authoritative source but requires audit policy.

### File System Scan
Recursive directory scan for file names, sizes, timestamps. Identifies cheat tools and suspicious executables.

### Browser Download History
Chrome, Edge, Firefox download records. Shows what files were downloaded and when.

### Recycle Bin
Deleted file records. Shows what was deleted and when.

### Recent Files
Jump lists and recent documents. Shows recently accessed files and apps.

### PowerShell History
Command history from ConsoleHost_history.txt. Shows executed commands.

### SRUM (System Resource Usage Monitor)
Windows SRUM database tracks app usage with start/end times. Requires admin rights.

### Process Monitor
Real-time process monitoring while RoCheck runs. Captures processes started during scan.

## Detection logic

### Signature matching
- Known cheat patterns (Xeno, Synapse, HWID Spoofer, etc.)
- Suspicious paths (Temp, AppData, hidden directories)
- File name patterns
- SHA-256 hash matching for known malicious files

### Timeline reconstruction
- Multiple sources cross-referenced for confidence
- Evidence levels: Confirmed, Probable, Possible, Weak
- All timestamps normalized to local timezone

### Filtering
- System processes excluded (svchost.exe, csrss.exe, etc.)
- User-selectable time range (24h, 48h, 7d, 30d)
- Focus on executables, scripts, archives

## What we don't analyze

- File contents (never opens files)
- Memory or process internals
- Network traffic or packets
- Full registry dumps
- Browser history beyond downloads

## Confidence levels

| Level | Meaning | Example |
|-------|---------|---------|
| Confirmed | Multiple sources agree | UserAssist + Prefetch + Event Log |
| Probable | Single reliable source | SRUM with timestamp |
| Possible | Indirect evidence | File exists but no execution record |
| Weak | Circumstantial | File name matches but no other evidence |

## Limitations

### Windows constraints
- No retrospective end times (except SRUM)
- Volatile data (deleted files, cleared logs) is invisible
- Users can clear artifacts manually
- Some sources require admin rights

### Tool limitations
- Signature-based detection only (no zero-days)
- Shows activity, not intent
- No game session correlation
- Requires human interpretation

## For league reviewers

Look for:
- Known cheat signatures
- Suspicious download sources
- Execution timeline vs game sessions
- Multiple corroborating sources

Don't conclude:
- Presence = guilt (having tools doesn't prove use)
- Single source = proof (need corroboration)
- Timestamp = intent (execution time doesn't show purpose)
