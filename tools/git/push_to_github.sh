#!/usr/bin/env bash
# One-shot: create the GitHub repo and push this project.
# Needs either the GitHub CLI (gh) logged in, or a repo you already made on github.com.
set -euo pipefail

REPO="${1:-chhalawa-part1}"
VISIBILITY="${2:-private}"
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
cd "$ROOT"

git init -q 2>/dev/null || true
git config user.name  >/dev/null 2>&1 || git config user.name  "Toxic Devil"
git config user.email >/dev/null 2>&1 || git config user.email "lovertoxicdevil@gmail.com"

git add -A
git commit -q -m "Phase 5: Unity 6.3 foundation, Replay Test, art kit, foley, VO" || echo "nothing new to commit"

git lfs install --local >/dev/null 2>&1 || echo "warning: git-lfs missing, binary assets will bloat the repo"

if command -v gh >/dev/null 2>&1; then
  gh repo create "$REPO" --"$VISIBILITY" --source=. --remote=origin --push
else
  echo "gh not installed. Create the repo on github.com, then run:"
  echo "  git remote add origin git@github.com:<your-user>/$REPO.git"
  echo "  git branch -M main && git push -u origin main"
fi
