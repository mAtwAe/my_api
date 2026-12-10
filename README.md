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
| GET | `/api/hello?name=Ali` | `{ message: "Hello, Ali!" }` |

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
