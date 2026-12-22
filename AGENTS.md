# Public repository

Treat OpenCut as public, even while access is restricted. Apply this rule to every commit, tag, release, screenshot, log and example.

- Never include the maintainer's personal email, real name, local username, home directory, private files, credentials or tokens. Use synthetic examples and relative paths. Preserve required third-party attribution.
- Before committing on the maintainer's behalf, check both `git var GIT_AUTHOR_IDENT` and `git var GIT_COMMITTER_IDENT`. Use `OpenCut Contributors <contributors@opencut.invalid>` for both. Check for identity overrides and avoid personal sign-offs or co-author trailers. Keep Git settings local to this repository.
- Review the staged diff, filenames, commit message and any binary metadata for personal information and secrets before committing. Verify the resulting commit before pushing. Stop and resolve any exposure without repeating sensitive values in reports.
