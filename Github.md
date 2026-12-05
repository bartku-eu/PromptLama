# Github.md — Repository, Commit and Publication Rules

## 1. Repository ownership and visibility

- Every application has its own GitHub repository.
- The repository must remain **private** unless the owner explicitly instructs otherwise.
- Never make a repository public, change visibility, transfer ownership or alter access permissions without explicit approval.
- If the project has no remote repository, first complete project analysis and the staged plan. Then tell the owner that no repository exists and ask whether the agent should create a new private repository.
- Do not create a repository, change remotes or publish source code without that approval.

## 2. Repository presentation by release phase

All application repositories should use a consistent presentation.

### Initial repository setup

The repository landing page should use the application's supplied logo and name at the top, followed by a short, factual description of what the application does. Do not invent branding, links or claims.

### Pre-Alpha, Alpha and Beta

Keep the GitHub presentation to the bare minimum:

- logo and application name;
- concise purpose/description;
- essential development or test notes only when useful.

Do not spend time creating extensive marketing copy or polished end-user documentation while the product is still changing substantially.

### RC

The application should now have a mostly settled identity and layout. Improve the README and repository presentation to reflect the actual product, add concise usage/prerequisite information and prepare the final documentation structure. Do not describe unfinished features as complete.

### RTM

Prepare the final repository presentation, subject to owner approval:

- polished README/home page with logo, name, purpose, actual features and screenshots where useful;
- user documentation and technical documentation appropriate to the product;
- source code and build instructions;
- accurate prerequisites and supported-platform information;
- release notes and known issues;
- downloadable release assets for the approved RTM packages.

Do not select an application licence or publish legal/marketing material without asking the owner.

## 3. Private repository and downloads

The repository remains private by default. GitHub Releases and their assets belong to that private repository and therefore are available only to people with the necessary repository access. Do not describe private-repository downloads as publicly accessible.

If the owner wants downloads available to everyone, explain that this requires an explicitly approved publication/access decision. Never make the repository public as a workaround.

## 4. Branching and local work

- Inspect the current branch, remotes and `git status` before making changes.
- Preserve existing branches and remote work.
- Use the repository's established branch strategy if one exists.
- If none exists, use a simple, predictable strategy suitable for the project and document it in the plan.
- Keep incremental work local while a stage is in progress.
- Do not push every small fix, experiment or incomplete intermediate change.
- Do not force-push, rewrite shared history, delete remote branches or overwrite remote work without explicit approval.

## 5. Stage acceptance, commit and push

The required sequence is:

1. Implement the approved stage locally.
2. Build and test it; inspect relevant UI screenshots.
3. Prepare the local package when required by `Release.md`.
4. Present the completed stage and wait for the owner's explicit acceptance.
5. After acceptance, inspect `git status` and review the complete diff.
6. Ensure secrets, local user data, generated build files and unintended release output are excluded.
7. Create a coherent commit for the accepted stage.
8. Push the commit to the project's private GitHub repository.
9. Verify the push result and report the commit identifier and remote branch.
10. Only after successful push verification may the agent begin the next stage.

If the owner requests changes after reviewing the stage, make those changes, rerun affected checks and present the revised result. Do not commit/push the stage as accepted until the owner accepts it.

If commit or push fails, report the exact issue and leave the work intact. Do not claim publication succeeded.

## 6. Commit quality

- Use meaningful commit messages describing the completed stage or coherent change.
- Keep commits focused and reviewable.
- Do not include secrets, local configuration, temporary screenshots or build output.
- Do not amend or rewrite already-pushed commits unless the owner explicitly authorises it.
- Do not use a commit to hide unrelated changes.

## 7. Tags and GitHub Releases

- Do not create GitHub Releases or upload release binaries automatically at every stage.
- Local stage packages are governed by `Release.md`; they are not GitHub Releases.
- Version tags may be used to identify accepted milestones when the project's plan defines them. Keep tags consistent with the version in the application and release folder.
- Do not invent a tag that conflicts with the application's actual version.
- Create and publish the final RTM GitHub Release only after the owner explicitly approves publication.
- Attach the approved deployment packages and release notes as specified in `Release.md`.
- Verify the release page and assets after publication.

## 8. README and assets

Use the same general README structure across applications, adapting the content to the actual product:

1. Logo and application name.
2. One- or two-sentence purpose.
3. Current phase/status and version when useful.
4. Brief feature overview appropriate to the phase.
5. Screenshots or usage information at RC/RTM where available.
6. Installation/prerequisites and downloads at RTM.
7. Documentation and support/creator links only when real destinations are supplied.

Use supplied logo assets. Do not generate or substitute a new logo without a project requirement or owner approval.

## 9. Safety checklist before every push

- [ ] Owner accepted the stage.
- [ ] `git status` inspected.
- [ ] Diff reviewed.
- [ ] Correct branch and remote confirmed.
- [ ] No secrets or credentials included.
- [ ] No unintended `bin`, `obj`, cache, user data or release output included.
- [ ] Relevant build/tests completed and reported.
- [ ] Commit message accurately describes the stage.
- [ ] Push result verified.

## 10. Safety checklist before RTM publication

- [ ] Owner explicitly approved RTM publication.
- [ ] Repository is still private unless owner explicitly directed otherwise.
- [ ] Final README and documentation describe the actual application.
- [ ] Version and release notes are correct.
- [ ] All intended packages were tested to the extent reported.
- [ ] Release assets match the four approved RTM deployment variants, where supported.
- [ ] No secrets, private data or unintended files are attached.
- [ ] GitHub Release and downloadable assets were verified after publication.
