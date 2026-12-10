---
name: new-feature
description: Make a change to my_api the standard way - branch from the latest main, implement, build and test, commit, push, open a pull request and watch CI until it passes. Use when the user asks to add, fix, change or update something in my_api, or types /new-feature.
argument-hint: <what to change>
---

# New feature (branch → pull request → CI)

`main` is protected: every change goes through a pull request, and the
**Build and test** and **Lint SAM template** checks must pass before it can merge.
Merging to `main` deploys to **dev** automatically and then asks for approval for **prod**.

## Steps

1. **Start clean**
   - Run `git status --short`. If there are uncommitted changes, stop and ask the user what to do with them.
   - `git switch main` then `git pull`.

2. **Create a branch** named `<type>/<short-kebab-description>`, where type is one of
   `feat`, `fix`, `chore`, `docs`, `ci`, `infra`. Example: `feat/todo-endpoint`.

3. **Make the change**
   - New or changed endpoint: follow the `add-endpoint` skill.
   - Keep the change focused on what was asked.

4. **Verify locally** (both must pass before committing):
   ```powershell
   dotnet build my_api.slnx --configuration Release
   dotnet test my_api.slnx
   ```
   If `src/my_api/serverless.template` or `infra/*.yaml` changed, also validate it:
   ```powershell
   aws cloudformation validate-template --template-body file://<path>
   ```
   (cfn-lint runs in CI; Python is not installed locally.)

5. **Infra changes need a laptop deploy first.** If `infra/github-oidc.yaml` changed,
   the pipeline cannot apply it (GitHub's roles are defined there). Ask the user before running:
   ```powershell
   aws cloudformation deploy --template-file infra/github-oidc.yaml --stack-name my-api-github-oidc `
     --capabilities CAPABILITY_NAMED_IAM --tags app=my-api purpose=github-oidc
   ```

6. **Commit** with an imperative subject (max ~72 characters) and a short body explaining why.

7. **Push and open a pull request**
   ```powershell
   git push -u origin <branch>
   gh pr create --base main --title "<subject>" --body "<What / Why / How it was tested>"
   ```

8. **Watch CI**: `gh pr checks --watch`.
   If a check fails, read `gh run view <run-id> --log-failed`, fix the cause, commit and push again.

9. **Stop and report**: the pull request URL, the check results, and a one-line summary.

## Do not

- Do not merge the pull request or approve the prod deployment unless the user explicitly asks.
  Remind the user that merging deploys to dev and then waits for their prod approval.
- Do not push directly to `main` or use `--force`.
- Do not commit secrets, AWS keys or personal data. The repository is public.
