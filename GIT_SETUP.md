# Push this project to GitHub

## If the agent has GitHub access (next turn)

Say "repo banao" and it creates the repo, pushes `main`, and reports the URL.

## Manually, in two minutes

```bash
# 1. inside the unzipped project folder
git init
git lfs install --local
git config user.name "Toxic Devil"
git config user.email "lovertoxicdevil@gmail.com"

# 2. commit everything
git add -A
git commit -m "Phase 5: Unity 6.3 foundation, Replay Test, art kit, foley, VO"

# 3a. with the GitHub CLI (creates the repo for you)
gh repo create chhalawa-part1 --private --source=. --remote=origin --push

# 3b. or make the repo on github.com, then
git remote add origin git@github.com:<your-user>/chhalawa-part1.git
git branch -M main
git push -u origin main
```

Or just run the bundled script:

```bash
bash tools/git/push_to_github.sh chhalawa-part1 private
```

## What goes in git

| Goes in | Stays out |
|---|---|
| All C#, shaders, .asmdef, tests, docs, CSV scripts | `Library/`, `Temp/`, `Build/`, `*.apk`, `*.aab` |
| Small generated audio and VO clips (via Git LFS) | `voices/` (183 MB of TTS models, re-downloadable) |
| `Packages/manifest.json`, `ProjectSettings/` | `Packages/packages-lock.json` stays in, actually: commit it |

## Why Git LFS matters here

The shipped game is 3.50 GB and the editor project is 8.3 GB. Plain git keeps every version of every
binary forever, so a 200 MB texture touched ten times is 2 GB of history. `.gitattributes` in this
repo already routes `*.wav`, `*.png`, `*.psd`, `*.fbx`, `*.asset` through LFS.

## Branch plan

- `main` — always builds
- `dev` — daily work
- `feature/<name>` — one feature per branch, merged by PR

CI (`.github/workflows/unity-build.yml`) runs on push to `main` and `dev`, and on every PR.
