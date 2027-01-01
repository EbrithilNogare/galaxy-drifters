# Dependencies: what we depend on, and why

Every direct dependency has one line here: what it does and why we need it. `tools/check/dependencies.js` fails on an unlisted one (npm, Unity packages, GitHub Actions).
Code is a liability: before adding one, look for a way without it.

## Rules
- **One version.** Each thing exists in one version in the whole repository (Unity project, dotnet side, server).
- **Pinned.** Exact versions in lock files (`game/Packages/packages-lock.json`, `package-lock.json`); GitHub Actions by full commit hash with the tag as a comment
  (`docs/security.md`); Unity by `game/ProjectSettings/ProjectVersion.txt`.
- **To add one, ask the user** (CLAUDE.md, "Grill the user"): say what it is for, what it costs (size in the web build, licence, upkeep) and what the alternative is.
  Then pin it, add its line here, and log the choice in `docs/decisions.md`.
- Licences of art and fonts we use: `docs/credits.md`.

## Engine and game
| Dependency | Pin | Why |
|---|---|---|
| Unity Editor | 6.7 LTS, `6000.7.0f1` | The engine. Newest LTS; GameCI has images for web, Android and iOS. Free Personal licence |
| Universal Render Pipeline (`com.unity.render-pipelines.universal`) | 17.7.0 | Light, mobile-friendly rendering; one "Mobile" quality level for web and phones |
| glTFast (`com.unity.cloud.gltfast`) | 6.21.0 | Loads the `.glb` models the Blender kit makes |
| Input System (`com.unity.inputsystem`) | 6.7.0 | Touch and mouse input; actions in `.inputactions` JSON |
| uGUI (`com.unity.ugui`) | 2.7.0 | The GUI (Canvas, TextMesh Pro). TextMesh Pro's mobile distance-field shader (`TMP_SDF-Mobile.shader`, `TMPro_Properties.cginc`) is copied from its Essential Resources package into `UI/TextMeshPro` (the rest of that package is not used) |
| Chakra Petch SemiBold (font file, not a package) | google/fonts `ofl/chakrapetch` | The GUI's only typeface, `game/Assets/_Game/UI/Fonts/ChakraPetch-SemiBold.ttf`, made into a TextMesh Pro distance-field font asset by `Editor/UiKitSetup`. Source: github.com/google/fonts; licence: `docs/credits.md` |
| Test Framework (`com.unity.test-framework`) | 1.9.0 | Unity's tests (NUnit 3.5) |
| Built-in modules (`com.unity.modules.*`) named in the manifest: `audio`, `imageconversion`, `unitywebrequesttexture`, `androidjni` | 1.0.0 | `audio` plays the sounds; glTFast loads `.glb` models with pictures through them, `Snapshot` saves a PNG (`EncodeToPNG`), the Android player needs `androidjni`. Cost in the web build: almost nothing, Unity strips what the code does not call |
| Modules that stay only because a package needs them (not in the manifest; the lock file lists them) | 1.0.0 | `ui`, `imgui` (uGUI); `uielements` with `physics`, `animation`, `accessibility`, `hierarchycore` (Input System); `jsonserialize`, `unitywebrequest` (glTFast) |
| Removed in task `build-fast` | | `com.unity.ide.visualstudio` (template, only makes the IDE's C# projects: add it back locally in Package Manager if Visual Studio is wanted) and the modules `adaptiveperformance`, `assetbundle`, `director`, `particlesystem`, `screencapture`, `tetgen`, `timelinefoundation`, `unitywebrequestassetbundle`, `unitywebrequestaudio`, `unitywebrequestwww`. Effect on size and time: `docs/operations.md` → Build speed and size |
| Removed in task `json-reader` | | Newtonsoft JSON (Unity package `com.unity.nuget.newtonsoft-json` and NuGet): it added +2.2 MB gzip (+23%) to the web build, and no setting, link file or use of only its JSON tree gave any of it back (measured, `docs/operations.md`). Our own `GD.Data.Json` reads and writes JSON instead (`docs/architecture.md` → Data) |
| .NET SDK | 10.0.x, `global.json` (any 10.0 feature band) | `dotnet build` and `dotnet test` of the Sim (`tools/dotnet.js`) on the PC, in cloud sessions and on GitHub; builds netstandard2.1 and C# 9, like Unity |
| NuGet `NUnit`, `NUnit3TestAdapter`, `Microsoft.NET.Test.Sdk` | 4.6.1, 6.4.0, 18.13.0 (exact, in `tools/dotnet.js`) | The Sim's tests under `dotnet test` (NUnit 4; Unity's own tests keep its NUnit 3.5) |

## Tools and pipelines
| Dependency | Pin | Why |
|---|---|---|
| node | 22 | Every tool is a node script, so it runs on Windows and Linux alike |
| Playwright (`playwright`) | 1.65.2 (root `package.json`) | Plays the web build in headless Chromium (`tools/play.js`) |
| GameCI `game-ci/unity-test-runner`, `game-ci/unity-builder` | v4.3.2, v5.0.1, by hash. Builder: `containerRegistryImageVersion: 4`. Test runner: `customImage: unityci/editor:ubuntu-6000.7.0f1-base-4` | Unity on GitHub's machines (`docs/operations.md`). Version 4 is the only one with `6000.7.0f1` images; the default il2cpp test image makes Unity add Linux toolchain packages to the manifest, so the base image is used |
| `actions/checkout`, `actions/setup-node`, `actions/setup-dotnet`, `actions/cache`, `actions/upload-artifact`, `actions/download-artifact`, `actions/upload-pages-artifact`, `actions/deploy-pages` | by hash, tags in the workflows | Check out, node, the .NET SDK (from `global.json`), cache `game/Library`, pass build files, publish to GitHub Pages |
| `jlumbroso/free-disk-space` | v1.3.1, by hash | Frees disk on the runner before the Android build (the Android image is the largest) |
| GitHub CLI (`gh`) | pre-installed in cloud sessions | Starts and watches runs, downloads artifacts |
| Dependabot alerts | on, security only | Warns of known holes; no update pull requests |

## Server (`server/package.json`)
| Dependency | Pin | Why |
|---|---|---|
| `wrangler` | `^4.171.0` | Runs and deploys the Cloudflare Worker, D1 migrations |
| `ws` (inside `wrangler`, not ours) | `8.23.4`, `overrides` in the root `package.json` | `wrangler` pins 8.23.1, which has two known holes (Dependabot). Take the override out once `wrangler` itself brings 8.23.4 or newer |
| `@cloudflare/workers-types` | `^5.20261203.1` | Types of the Worker runtime |
| `typescript` | `^7.0.2` | Type-check (`npm run typecheck`) |
| Cloudflare Workers + D1 | free plan | The server and its database (`docs/architecture.md`) |
| New Relic | free plan | One place for logs and errors (`docs/operations.md`) |
| Server tests: `node:test` (built into node 22) + `createTestHarness` of `wrangler` | no package added | Runs the real Worker and a local D1 in the Workers runtime (`server/test/`). Chosen over Vitest + `@cloudflare/vitest-pool-workers`: that pool pins its own `wrangler` and `miniflare` (a second version of each, against the one-version rule) and needs Vitest 4 on top |
| `node:sqlite` (built into node 22) | no package | `tools/db.js` builds `schema.sql` and `types.ts` from the migrations |
| Cloudflare Rate Limiting binding (`ratelimits` in `wrangler.jsonc`) | free plan, no package | Limits for `PUT /save`; counts per location, approximate (`docs/security.md`) |
| `bcryptjs` | `3.0.3` exact | Password hashing that runs in a Worker |
