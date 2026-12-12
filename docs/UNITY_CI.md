# Getting CI to build (Unity Personal)

Unity Personal is free. There is no serial key to buy and no invoice.

## What changed

The old manual activation flow — upload a `.alf`, download a `.ulf` — **no longer works for Unity
Personal**. Unity's own manual sends Personal users to Unity Hub instead. Everything below follows
the Hub route.

## Step 1 — activate on your own machine

1. Install Unity Hub, sign in with the account CI will use.
2. **Preferences → Licenses → Add → Get a free personal license** and finish the steps.
3. The file appears at:

| OS | Path |
|---|---|
| Windows | `C:\ProgramData\Unity\Unity_lic.ulf` |
| macOS | `/Library/Application Support/Unity/Unity_lic.ulf` |
| Linux | `~/.local/share/unity3d/Unity/Unity_lic.ulf` |

The file is not tied to an operating system: activate on Windows, build on Ubuntu.

## Step 2 — put it in the repo

Either run the script:

```bash
bash tools/ci/set_unity_secrets.sh kartiksharma-TheX/CHALAWA-BY-SARVAM-
```

or add three secrets by hand at **Settings → Secrets and variables → Actions**:

| Secret | Value |
|---|---|
| `UNITY_LICENSE` | the full text of `Unity_lic.ulf` |
| `UNITY_EMAIL` | your Unity account email |
| `UNITY_PASSWORD` | your Unity password |

Use a password of letters and digits only. Special characters are a known cause of activation
failures in CI.

## Step 3 — sign out of Unity Hub

Unity Hub 3.7 and later has no "return license" button for Personal. Signing out is how the seat
goes back, and a held seat blocks the CI job.

## The catch nobody mentions

A Personal `.ulf` is bound to the machine that created it. On a GitHub runner the file usually does
not match, and the action logs:

```
The license file's machine binding doesn't match this machine - falling back to activating
with the Unity account (UNITY_EMAIL/UNITY_PASSWORD) instead.
```

So in practice **email and password do the work** and `UNITY_LICENSE` is a fallback. Both are set
above, which covers either path.

If your account has 2FA enabled, account activation from CI will fail. Turn 2FA off for this
account, use a dedicated CI account, or build locally instead.

## If CI still will not activate

Do not spend days on it. Build locally:

```bash
"C:\Program Files\Unity\Hub\Editor\6000.3.30f1\Editor\Unity.exe" -quit -batchmode -nographics ^
  -projectPath . -executeMethod Chhalawa.EditorTools.BuildValidation.RunAllCI -logFile build.log
```

CI is a convenience. The game ships from a local build either way.
