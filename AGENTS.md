# PetRoam project instructions

Keep README.md and contributor-facing documentation in English. The current
release includes only Nero and Balder; other pets and species are future work.
Preserve the MIT license and keep private reference photos/videos out of git.

## Independent review of contributions

When reviewing an external contribution PR, request an independent read-only
review from the Anders agent if it is available. Give him the PR number, exact
head commit, affected files and test evidence. He assesses correctness,
security, regressions and product fit, and reports findings and a recommendation
to the project owner. If the PR receives new commits, refresh his assessment.
If the agent is unavailable, report that the independent review is missing;
do not invent a passing review.

Anders is an on-demand agent role, not an always-running GitHub bot or a GitHub
account to put in CODEOWNERS. No automatic future monitoring is configured.
The owner decides merges and releases. Do not merge third-party code or publish
a new release merely because an AI review recommends it. Follow the user's
current authorization and the process in CONTRIBUTING.md.

## Validation

Use the focused Windows self-test and Linux artwork/behavior/smoke tests in
CONTRIBUTING.md. A self-test must produce a fresh result and exit successfully;
never trust a stale PASS file. Version tags must agree with VERSION and the
actual packages. Keep independent pet clocks, soft transitions, complete image
bounds and equal 2D body sizes intact when changing behavior or artwork.
