# Contributing to PetRoam

Contributions are welcome. PetRoam is MIT licensed, and contributions are
accepted under the same license. Submit only code and artwork you have the
right to share. Private reference photos and videos do not belong in a PR.

## Propose and submit a change

1. Open an issue to discuss a substantial feature, new species, dependency or
   behavior change before implementing it. Small bug fixes can go straight to
   a pull request.
2. Fork this repository and create a focused branch in your fork.
3. Make the change and update the relevant documentation. Describe the user
   problem and the resulting behavior, not just which files changed.
4. Run the applicable checks below and open a PR against `main`. Include what
   you tested and any remaining limitations. Attach a short recording or
   before/after images when changing visible animation or movement.
5. Respond to review feedback. The project owner decides whether to merge;
   opening a PR does not automatically change the published application.

AI-assisted contributions are welcome. The submitter remains responsible for
understanding the code, testing it, and checking the right to share it. Mention
material limitations or untested assumptions. Do not submit credentials,
personal data, unrelated rewrites or generated code you cannot explain.

## Checks

Windows:

```powershell
./build.ps1
Remove-Item -LiteralPath .\test-result.txt -ErrorAction SilentlyContinue
$test = Start-Process -FilePath .\PetRoam.exe -ArgumentList '--self-test' -Wait -PassThru
if ($test.ExitCode -ne 0) { throw 'Self-test failed' }
Get-Content ./test-result.txt
```

The result must start with `PASS:`. The app renders test poses briefly, then
exits. Keep `assets/` beside the executable. Close a running instance first.

Linux (Debian/Ubuntu dependencies):

```sh
sudo apt install python3-pyqt5 python3-pil libx11-6 libxss1 xvfb
python3 tests/check_artwork.py
python3 tests/check_behavior.py
python3 tests/check_release_version.py
xvfb-run -a python3 linux/petroam.py --smoke-test
python3 packaging/build_deb.py
```

For user-facing desktop behavior, also test in a real X11 session with a tray
host. Virtual-screen smoke tests do not replace observing animation, cursor
behavior, multiple monitors or window-manager integration.

Both ports should retain equivalent behavior where supported. State Linux
Wayland limitations honestly. Do not change the system cursor permanently,
interrupt typing/focus, intercept clicks through pets, or introduce network
access, telemetry, paid requirements or automatic startup without discussing
the product change first.

## Artwork and pet behavior

Arch packaging checks run in an Arch container in CI. To build locally on Arch,
run `python packaging/build_arch.py`, enter `dist/arch-build`, and run
`makepkg -si` as a regular user. The PKGBUILD declares runtime and check
dependencies and verifies the source checksum. Do not run makepkg as root.

Keep complete ears, bodies, paws and tails inside each frame. Preserve anchors,
scale, coat identity and transparency. After changing an atlas, regenerate
`assets/size.csv` with `measure-size.ps1` on Windows and run the artwork checks.
Do not synchronize individual pets or wake sleeping pets for social actions.
Species-specific animations and personality profiles are described in
[the future profile design](docs/PET-PROFILES.md); other species are not yet
implemented.

## Review and releases

GitHub Actions checks PRs and builds packages; publishing is limited to release
tags on this repository. Fork contributors do not receive write access merely
by opening a PR. Maintainers review correctness, user impact, dependencies,
license compatibility and test evidence before merging. Failed checks should
be resolved first. Release creation and merge decisions remain with the owner;
there is no automatic merge policy.

Branch protection is a repository setting separate from this document. A
written review policy alone does not technically prevent a direct push. The
owner can enable required passing checks and PR review in GitHub settings.

### Anders: independent AI reviewer

The owner or their coding agent can ask the Anders agent to review a PR number
and its exact latest commit. Anders reads the patch and test evidence, assesses
user impact and risk, and gives findings and a recommendation privately to the
owner. New commits require an updated assessment. The owner still decides
whether to merge and publish; an AI recommendation is not an automatic merge.
This review is on demand. There is no continuous PR watcher or automatic
GitHub review bot configured. See AGENTS.md for the persistent hand-off rule.
