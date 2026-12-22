---
name: 'General coding guidelines for C# code'
description: 'Coding conventions for C# files'

---
# Repository instructions
- Before any code changes, enumerate and read applicable repository instruction files under `.github/instructions` relative to repository root, even if the terminal's current directory differs from the repo root.
- Follow any instruction files whose `applyTo` patterns match the paths being changed.

# Copilot Instructions

## General Guidelines
- Before modifying or creating any files, explicitly enumerate and read all repository instruction files under `.github/instructions/` and apply matching `applyTo` rules; do not conclude the directory is empty from a broad file search that returns no results.
- Follow any instruction files whose `applyTo` patterns match the paths being changed.

## Code Style

## Git rules

- NEVER run `git commit`, `git push`, `git merge`, `git rebase`, `git reset`,
  `git tag` or any other command that records or publishes changes to the
  repository unless I have explicitly asked for it in the current conversation.
- Make code changes in the working tree only and leave them uncommitted.
- When the work is done, summarize the changes and ask: "Do you want me to commit this?"
- Permission to commit applies to that one commit only. It does not carry over
  to later changes or later sessions.
- Do not create commits as a side effect of other tasks (for example fixing
  tests, running formatters or releasing).