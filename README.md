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

## Deploy to AWS Lambda (manual, until CI/CD is set up)

One-time setup:

```powershell
winget install -e --id Amazon.AWSCLI      # then restart the terminal
aws login                                 # or: aws configure
dotnet tool install -g Amazon.Lambda.Tools
aws s3 mb s3://<unique-bucket-name> --region ap-southeast-1
```

Deploy (creates/updates the CloudFormation stack `my-api`):

```powershell
cd src/my_api
dotnet lambda deploy-serverless --s3-bucket <unique-bucket-name>
```

The output prints `ApiURL`. Test it: `<ApiURL>api/health`

Remove everything: `dotnet lambda delete-serverless my-api`
