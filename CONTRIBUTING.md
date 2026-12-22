# Contributing

Compatibility reports, bug reports, suggestions and reviewed improvements are welcome.

## Reporting a monitor issue

Please include:

- SAVITAR Display Control version
- Windows version
- Monitor model and connection type (HDMI, DP, USB-C, dock, etc.)
- The feature you attempted and what happened
- The app's Copy diagnostics output, if useful

Do not include serial numbers, usernames, unrelated system logs, credentials or private settings. A DDC/CI error for one input or feature may be a firmware limitation rather than an application bug.

## Development

1. Build from source using the instructions in docs/BUILD.md.
2. Run the automated tests.
3. Describe how you validated monitor read and write behavior, if applicable.
4. Keep user changes explicit and hardware writes limited to the intended monitor.
5. Do not include build output, personal preferences, credentials or private diagnostic files in commits.
