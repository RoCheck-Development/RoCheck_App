# RoCheck Privacy Policy

## Overview

RoCheck is designed for league compliance checks with privacy-first principles. This tool minimizes data collection and maximizes user control.

## Data we collect

### From user's PC (local only)
- Windows registry artifacts (UserAssist, ShimCache)
- Windows Event Logs (process creation/termination)
- File system metadata (names, paths, sizes, timestamps)
- Browser download history (Chrome, Edge, Firefox)
- Recycle bin contents
- Recent files and jump lists
- PowerShell command history
- SRUM database (requires admin)

### From user (optional)
- League identifier (if provided)
- Scan results (if shared)

## Data we don't collect

- No data sent to external servers
- No cloud storage
- No user behavior tracking
- No personally identifiable information (PII)
- No file contents (only metadata)
- No browser history beyond downloads
- No passwords, messages, or personal documents
- No accounts or registration required
- No telemetry or crash reporting

## How data is used

### Scan results
- Displayed only in RoCheck UI
- User decides what to share with league
- No automatic reporting or sharing
- User can export results if desired

### Local processing
- All analysis happens on user's PC
- No data leaves the machine
- Temporary files cleaned up on exit
- Self-delete option removes all traces

## Data retention

### Temporary files
- Scan results cached in memory only
- Temporary files deleted on exit
- No persistent storage of scan data

### User control
- User can delete RoCheck at any time
- Self-delete removes all installed files
- No residual data left behind

## Third-party services

### We don't use
- Analytics services
- Cloud storage
- Authentication services
- Update services
- Crash reporting

### Dependencies
- .NET Runtime (Microsoft, open source)
- Windows APIs (Microsoft, built-in)
- pyesedb (open source library)
- No proprietary third-party SDKs

## Security

### Local-only processing
- All data stays on user's PC
- No network transmission
- No remote access capabilities
- Encrypted at rest (Windows BitLocker if enabled)

### Minimal permissions
- Requests admin only for SRUM (optional)
- Read-only access to Windows artifacts
- No write access except temp files
- No system modification

## User rights

### You can
- Run RoCheck without creating an account
- Use RoCheck without internet connection
- Delete RoCheck and all data at any time
- Export or delete scan results
- Refuse to share results with anyone

### You cannot
- Opt-out of local data collection (required for scanning)
- Request data deletion from us (we don't store it)
- Disable specific scans (all-or-nothing for compliance)

## Contact

Privacy questions: privacy@rocheck.app
General questions: eliaslennig@gmail.com
