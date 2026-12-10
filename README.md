# my_api

A minimal ASP.NET Core (.NET 10) API that runs locally with `dotnet run` and on AWS Lambda behind an API Gateway HTTP API.

## Project layout

```
my_api.slnx                     solution (open this in your IDE)
src/my_api/                     the API
  Program.cs                    endpoints + CORS
  appsettings.json              AllowedOrigins (frontends allowed to call the API)
  serverless.template           AWS SAM template: Lambda + HTTP API + log retention
  aws-lambda-tools-defaults.json  deploy settings (region, stack name)
tests/my_api.Tests/             xUnit tests (run the API in memory)
infra/github-oidc.yaml          AWS roles that let GitHub Actions deploy (OIDC, no keys)
.github/workflows/ci.yml        CI/CD pipeline: test -> dev -> approval -> prod
```

## Endpoints

| Method | Path | Returns |
|---|---|---|
| GET | `/` | `my_api is running` |
| GET | `/api/health` | `{ status, environment, timeUtc }` |
| GET | `/api/hello?name=Ali` | `{ message: "<Greeting>, Ali!" }` (Greeting setting, default `Hello`) |

## Run locally

```powershell
dotnet run --project src/my_api --launch-profile http
```

Open http://localhost:5020/api/health

## Test

```powershell
dotnet test my_api.slnx
```

## Workflow

`main` is protected: changes go through a pull request.

```powershell
git switch -c feature/my-change     # new branch
# ...edit code, run dotnet test...
git add .
git commit -m "Describe the change"
git push -u origin feature/my-change
gh pr create --fill                 # open a pull request
gh pr merge --squash --delete-branch  # merge when ready
git switch main; git pull
```

## CORS

Browsers only let the sites listed under `AllowedOrigins` in `src/my_api/appsettings.json` call the API.
In Development, any `http://localhost:<port>` is also allowed, so `flutter run -d edge` works.

## Deployment (CI/CD)

Every merge to `main` runs `.github/workflows/ci.yml`:

```
Build and test + Lint templates
   -> Deploy to dev   (package once, deploy, smoke test /api/health)
   -> waits for approval in GitHub (prod environment)
   -> Deploy to prod  (same package, deploy, smoke test)
```

- Approve a prod deploy: GitHub -> Actions -> the run -> **Review deployments** -> tick `prod` -> **Approve and deploy**,
  or `gh run list` then open the run in the browser with `gh run view <id> --web`.
- GitHub logs in to AWS with OIDC (no stored keys). The AWS side is in [infra/](infra/README.md).
- `/api/health` returns `stage`: `dev`, `prod`, or `local`.

| Stack | URL |
|---|---|
| my-api-dev | https://4qr9el4ek4.execute-api.ap-southeast-1.amazonaws.com/ |
| my-api-prod | shown on the GitHub `prod` environment after the first deploy |

## Manual deploy to dev (from a laptop, admin credentials)

```powershell
cd src/my_api
dotnet lambda deploy-serverless   # uses aws-lambda-tools-defaults.json: stack my-api-dev
```

## Monitoring and alarms

Each stack (`my-api-dev`, `my-api-prod`) has an SNS topic `<stack>-alarms` and these CloudWatch alarms:

| Alarm | Fires when | Rolls back a canary? |
|---|---|---|
| `<stack>-server-errors` | the app logs `SERVER_ERROR` (unhandled exception or 5xx response) | Yes |
| `<stack>-lambda-errors` | the Lambda function crashes or times out | Yes |
| `<stack>-api-5xx` | API Gateway returns 5xx (includes gateway timeouts) | No, email only |
| `<stack>-slow-responses` | 95% of requests take longer than 3 s over 5 minutes | No, email only |

**Email notifications:** set a repository variable, then merge any change (the next deploy subscribes the address):

```powershell
gh variable set ALARM_EMAIL --body "you@example.com"
```

AWS sends a confirmation email; click **Confirm subscription** or nothing is delivered.
(Repository variables are visible to collaborators, not to the public.)

```powershell
aws cloudwatch describe-alarms --alarm-name-prefix my-api-prod --query "MetricAlarms[].[AlarmName,StateValue]" --output table
```

## Gradual deployments (prod)

Prod uses **Canary10Percent5Minutes**: the new version gets 10% of traffic for 5 minutes, then 100%.
If a rollback alarm fires during those 5 minutes, CodeDeploy sends all traffic back to the previous
version automatically and the **Deploy to prod** job fails. Dev deploys all at once.

Watch a deployment: AWS Console → **CodeDeploy** → **Deployments**.

## Settings in Parameter Store

On AWS the app loads parameters under `/my-api/<stage>/` (re-read every 5 minutes). They override `appsettings.json`.

| Parameter | Setting | Example |
|---|---|---|
| `/my-api/dev/Greeting` | `Greeting` | `Hello from dev` (prod uses the default `Hello`) |
| `/my-api/<stage>/AllowedOrigins/0` | `AllowedOrigins:0` | a frontend URL (read at startup) |

```powershell
# Create or change a setting
aws ssm put-parameter --name /my-api/dev/Greeting --type String --value "Hi from dev" --overwrite

# Secrets: use SecureString (encrypted). Never put secrets in appsettings.json or Git.
aws ssm put-parameter --name /my-api/prod/SomeApiKey --type SecureString --value "..." 

# List settings
aws ssm get-parameters-by-path --path /my-api/dev --recursive --query "Parameters[].[Name,Type,Value]" --output table
```

The function can only read parameters for its own stage (`/my-api/dev/*` or `/my-api/prod/*`).
