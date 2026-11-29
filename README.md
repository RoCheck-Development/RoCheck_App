# RoCheck

PC forensics tool for Roblox Football League compliance checks.

## What it does

RoCheck scans Windows artifacts to show program activity, file downloads, and system usage. It's designed for league PC checks where players need to prove their system is clean.

## Source-Available

This repo contains the full source code for review and security audits. It's not buildable as-is - build files, project files, and dependencies are excluded.

### What's included
- Complete C# source code (UI, core engine, tests)
- Documentation and methodology
- Compiled DLL for reference

### What's excluded
- `.csproj`, `.sln`, `.wxs` files
- NuGet dependencies
- Build scripts and CI/CD
- Python runtime (bundled in releases only)

## Why source-available

- Users can audit code for malicious behavior
- Security researchers can review implementation
- Developers can learn from the architecture
- Without build files, code can't be compiled into working software

## Verification

RoCheck makes zero network calls. No telemetry, no analytics, no data uploads. All processing happens locally on the user's PC.

See docs/TRUST.md for detailed verification steps.

## Releases

Releases are distributed directly to leagues. Contact us for access.

## Documentation

- docs/TRUST.md - Trust model and verification
- docs/METHODOLOGY.md - How scanning works
- docs/PRIVACY.md - Data handling
- docs/USER_GUIDE.md - How to use RoCheck

## Building

This repository is for review only. It cannot be built because project files and dependencies are excluded. For actual use, download the pre-built releases.

## License

All rights reserved. See LICENSE file for full terms.

This repository exists for security review and transparency only. The source code may be viewed but not used, copied, modified, or distributed.

## Contact

- Discord: https://discord.gg/eYBq7tyEmF
- Email: eliaslennig@gmail.com
