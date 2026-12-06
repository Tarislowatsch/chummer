# Chummer

Chummer is a character generator for *Shadowrun, Fourth Edition* (SR4) — not
SR5. It builds and manages characters (attributes, skills, gear, cyberware,
magic, vehicles, …), tracks career advancement, and prints character sheets.

Chummer is unofficial and not endorsed by The Topps Company, Inc. or Catalyst
Game Labs, who own Shadowrun. See [`Chummer/data/NOTICE.txt`](Chummer/data/NOTICE.txt)
for the game-data disclaimer and [`Chummer/icons/NOTICE.txt`](Chummer/icons/NOTICE.txt)
for the icon set attribution.

## Origin

Chummer was written by Keith Rudolph and published as open source on Google
Code. This repository continues his SR4 application from build 490 (July 2013).

## Download

Download `Chummer-<version>.zip` from the
[releases page](https://github.com/Tarislowatsch/chummer-shadowrun4/releases), unpack it
into a folder of its own and start `Chummer.exe`. Chummer needs Windows with the
.NET Framework 4.8.

- Use a folder you can write to, not `Program Files`: Chummer keeps its
  settings and crash logs next to `Chummer.exe`.
- `Chummer.exe` is not signed, so Windows SmartScreen may warn on the first
  start. Choose **More info**, then **Run anyway**.
- To update, unpack the new version into a fresh folder. Copy over anything you
  added yourself, such as content packs in `data/` or files in `settings/`.

What changed in each version is listed on the releases page and in
`changelog.txt`, which Chummer also shows under **Help → Revision History**.

## Maintained with AI assistance

Much of the work in this repository is done with an AI coding agent:
analysis, tests, fixes and tooling. A human maintainer sets the priorities,
settles rule questions against the SR4 rulebooks and reviews every change
before it is merged. The checks below are meant to catch errors; like any
checks, they will not catch all of them.

Every change goes through these steps:

- **Pull request only.** Changes reach `main` through pull requests. The
  maintainer reviews each one, often over several rounds, and merges it.
- **CI on every pull request.** Debug and Release are built and both test
  suites run. A red build blocks the merge.
- **Golden master.** All example and test characters are loaded and
  printed, and each print is compared byte for byte with a checked-in
  baseline. Any change in what Chummer computes shows up as a diff the
  reviewer has to accept. Each character is also opened in its editor
  window and printed again, because opening can change the character.
- **Data tests.** Game data and translations are checked for well-formed XML,
  schema, references between files, required fields and complete
  translations. Every character sheet must compile.
- **Pin before fix.** A bug fix starts with a test that records the current
  behaviour of the unchanged code. The fix then changes that test, so the
  review sees exactly what the fix changes.
- **Coverage and mutations.** Changed application code must be covered by
  tests (95 % of changed lines, 80 % of branches, measured per pull request,
  not yet enforced by CI). Deliberately broken variants of a fix must turn a
  test red.
- **Hand tests where no test reaches.** UI changes are tried in the running
  application. A fix inside the UI forms waits until a test can cover it.
- **Releases ship what was tested.** A release publishes the exact package
  that was built and tested in its pull request. Only the manual fallback
  builds anew.

## Optional content packs

The `data` folder next to `Chummer.exe` holds six optional packs in
`data/custom content/`. Chummer only loads data files that sit directly in that
`data` folder, so a pack is inactive until you copy it there:

1. Close Chummer.
2. Copy the files from the pack's folder into the `data` folder next to
   `Chummer.exe`, beside `books.xml`. In a source checkout, copy into the build
   output, not into `Chummer/data/`: the build never deletes a file it copied,
   and the tests would read the pack twice.
3. Start Chummer and open **Tools → Options**. On the **General** tab, tick the
   pack's book under **Additional Sourcebooks to Use**. The main selection
   lists, such as metatypes and traditions, show only items from ticked books.

Five packs add content and each brings its own book. *Audio and Vision
Enhancement Options* is different: it replaces existing gear and has no book.
Its three files are alternatives (audio, vision or both), so copy only one of
them. To remove a pack, delete its files from `data/` again.

## Linux and macOS (experimental)

Chummer is a Windows application, but it also starts under
[Mono](https://www.mono-project.com/) on Linux and on macOS (through XQuartz).
The release ZIP has a start script for each next to `Chummer.exe`. In a source
checkout, copy it from `tools/mono/` next to the build output. Run it:

- Linux: `start-linux.sh`, needs the distribution's `mono-complete` package.
- macOS: `start-macos.sh`, needs Homebrew, XQuartz and the Xcode command line
  tools. The first start builds a library and takes a few minutes.

Each script names the missing packages with the command to install them. The
karma and nuyen charts are missing there, and printing goes through the web
browser. Details and known gaps: [`docs/LINUX-MACOS.md`](docs/LINUX-MACOS.md).

## Building

See [`docs/BUILDING.md`](docs/BUILDING.md) for toolchain requirements, the
target framework, platform choice, and how CI builds the project.

## State of the rehabilitation

This codebase had not been built successfully in years: an obsolete target
framework, no declared build output, and no CI. It is being rehabilitated in
phases — repo made buildable first, then a regression safety net, then
incremental internal cleanup — without changing the `.chum` save format, the
game-data schema, or the WinForms UI. The phase plan lives in a local,
untracked working document (not part of this repository) and is not
reproduced here; what matters for a contributor is that the application
builds and runs today, per `docs/BUILDING.md`.

## License

The application code is licensed under the GNU General Public License v3.0 —
see [`LICENSE`](LICENSE). This does not cover the transcribed Shadowrun rules
data or the bundled icon set; see the notice files linked above for those.

No `LICENSE` or `COPYING` file was ever committed to this repository; the
license choice above follows the original project's Google Code page,
[archived by the Wayback Machine on 2016-03-14](https://web.archive.org/web/20160314235832/https://code.google.com/p/chummer/),
which lists "Code license: GNU GPL v3".
