# Security

## Report a vulnerability

Report it in private: [open a report](https://github.com/smithme-me/TTS.ServerManager/security/advisories/new). Do not open a public issue for it.

Say which version you use, what an attacker can do, and how to repeat the problem. Remove your API keys and other secrets first.

## Supported versions

Only the [latest release](https://github.com/smithme-me/TTS.ServerManager/releases/latest) gets security fixes.

## Verify a download

The release workflow signs a record of where each file comes from. Releases from before this file have no record. With the
[GitHub CLI](https://cli.github.com):

```
gh attestation verify tts-server-manager-<version>-win-x64.zip --repo smithme-me/TTS.ServerManager
```
