---
name: pipeline-status
description: Read-only status report for my_api - recent CI/CD runs on main, deployments waiting for approval, open pull requests and their checks, and the health of the dev and prod stacks on AWS. Use when the user asks "is dev/prod ok?", "what's the pipeline doing?", "is anything waiting for me?", or types /pipeline-status.
---

# Pipeline status (read-only)

Repository: `mAtwAe/my_api`. AWS region: `ap-southeast-1`. Stacks: `my-api-dev`, `my-api-prod`.

On Windows, if `aws` is not found, use `"C:\Program Files\Amazon\AWSCLIV2\aws.exe"` or add that folder to PATH for the command.

## Gather

1. **Recent runs on main**
   ```bash
   gh run list --branch main --limit 5 --json databaseId,displayTitle,status,conclusion,createdAt
   ```

2. **Waiting for approval**: for each run whose status is `waiting`:
   ```bash
   gh api repos/mAtwAe/my_api/actions/runs/<run-id>/pending_deployments --jq '.[].environment.name'
   ```

3. **Open pull requests and their checks**
   ```bash
   gh pr list --json number,title,headRefName,mergeStateStatus
   gh pr checks <number>
   ```

4. **Stacks** (a missing stack is normal for prod before its first approved deploy):
   ```bash
   aws cloudformation describe-stacks --stack-name my-api-dev \
     --query "Stacks[0].[StackStatus,LastUpdatedTime,Outputs[?OutputKey=='ApiURL'].OutputValue|[0]]" --output text
   aws cloudformation describe-stacks --stack-name my-api-prod \
     --query "Stacks[0].[StackStatus,LastUpdatedTime,Outputs[?OutputKey=='ApiURL'].OutputValue|[0]]" --output text
   ```

5. **Health**: call `<ApiURL>api/health` for each stack that exists and check that `stage` matches (`dev` / `prod`).

## Report

Keep it short:

| Area | Status |
|---|---|
| Latest run on main | title, result, link |
| Waiting for you | e.g. "prod approval on run 123 - <link>" or "nothing" |
| Open pull requests | number, title, checks passing/failing |
| dev | stack status, last updated, health result, URL |
| prod | same, or "not deployed yet" |

End with the one action the user most likely needs to take, if any (approve prod, fix a failing check, merge a ready PR).

## Do not

This skill only reads. Do not approve deployments, re-run jobs, merge, or deploy unless the user explicitly asks.
