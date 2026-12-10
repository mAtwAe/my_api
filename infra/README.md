# infra

One-time AWS setup that lets GitHub Actions deploy `my_api` **without storing any AWS keys**.

## What `github-oidc.yaml` creates

| Resource | Purpose |
|---|---|
| `GitHubOidcProvider` | AWS trusts GitHub's login service (`token.actions.githubusercontent.com`) |
| `my-api-github-deploy-dev` | Role GitHub uses in the **dev** environment: upload packages to the deploy bucket, deploy only the `my-api-dev` stack |
| `my-api-github-deploy-prod` | Role GitHub uses in the **prod** environment: deploy only the `my-api-prod` stack |
| `my-api-cfn-execution` | Role CloudFormation uses to create the app's resources (Lambda, HTTP API, IAM roles, logs, CodeDeploy, SNS topics, CloudWatch alarms), limited to names starting with `my-api-` |

Each GitHub role can only be used by workflow jobs in `mAtwAe/my_api` that run in the matching GitHub environment (`dev` or `prod`).

## Deploy / update (needs admin credentials, run from a laptop)

```powershell
aws cloudformation deploy `
  --template-file infra/github-oidc.yaml `
  --stack-name my-api-github-oidc `
  --capabilities CAPABILITY_NAMED_IAM `
  --tags app=my-api purpose=github-oidc

aws cloudformation describe-stacks --stack-name my-api-github-oidc --query "Stacks[0].Outputs"
```

## GitHub settings that go with it

```powershell
# Environments: prod needs approval; both only accept deploys from protected branches (main)
'{"deployment_branch_policy":{"protected_branches":true,"custom_branch_policies":false}}' |
  gh api -X PUT repos/mAtwAe/my_api/environments/dev --input -
'{"prevent_self_review":false,"reviewers":[{"type":"User","id":21086620}],"deployment_branch_policy":{"protected_branches":true,"custom_branch_policies":false}}' |
  gh api -X PUT repos/mAtwAe/my_api/environments/prod --input -

# Variables (not secrets: role ARNs grant nothing on their own)
gh variable set AWS_REGION --body ap-southeast-1
gh variable set DEPLOY_BUCKET --body my-api-deploy-623576874537-apse1
gh variable set CFN_EXECUTION_ROLE_ARN --body arn:aws:iam::623576874537:role/my-api-cfn-execution
gh variable set AWS_ROLE_ARN --env dev  --body arn:aws:iam::623576874537:role/my-api-github-deploy-dev
gh variable set AWS_ROLE_ARN --env prod --body arn:aws:iam::623576874537:role/my-api-github-deploy-prod
```

## Remove

Delete the app stacks first (`my-api-prod`, `my-api-dev`), then:

```powershell
aws cloudformation delete-stack --stack-name my-api-github-oidc
```
